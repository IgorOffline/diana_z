package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.Block;
import luna.Music.Changes;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.Marks;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Score;
import luna.Music.Staff;
import luna.Music.Tempo;
import luna.Music.Time;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads music from the parse tree and checks it, without writing any Rust: notes, rests and
 * settings become Music values, and every error is reported here
 *
 * <p>Octaves are absolute: d is D3, d' is D4 and d, is D2
 *
 * <p><c e g>4 is a chord: its notes start and end together
 *
 * <p>c4( d e) is a slur over three notes. A slur that never ends, or one that starts before the one
 * before it ends, is an error
 *
 * <p>\repeat unfold 12 { ... } writes its events out 12 times
 *
 * <p>\repeat volta 2 { ... } puts repeat signs around its events, which are played twice. All
 * staves of a score have the same ones, and none is inside another
 *
 * <p>\repeat volta 2 { c1 } \alternative { { d1 } { e1 } } ends in d the first time and in e the
 * second one. The endings start with a bar, and a first one may stop before the end of its last bar
 *
 * <p>A bar check | must fall at the start of a bar of the \time that holds there, 4/4 when none is
 * given
 *
 * <p>\tuplet 3/2 { c8 d e } is a triplet: three notes in the time of two. It must fill three equal
 * parts and stay within one bar
 *
 * <p>\partial 4 starts the music with a pickup, a quarter before the first bar. A \time or \partial
 * in one staff holds for every staff of its score
 *
 * <p>\time 3/4 between two notes starts another time there, which must be the start of a bar
 *
 * <p>\tempo 4 = 90 plays what follows it at 90 quarters a minute, in every staff of its score
 *
 * <p>\key g \major between two notes changes the key of its own staff from there on, and \clef
 * treble its clef
 *
 * <p>A missing length repeats the one before it, so the first note or rest of every staff and music
 * block needs one; then its rhythm never depends on the staff or block before it
 *
 * <p>d4. and d4.. are dotted, d2~ d4 is tied (the same pitch must follow), and \relative { ... }
 * puts each note in the octave nearest the note before it
 */
public class MusicReader {

  private static final int OCTAVE_WITHOUT_MARKS = 3;
  private static final int MAX_PASSES = 9999;
  private static final int MAX_BEATS = 64;
  private static final int MAX_DOTS = 2;

  /** The fewest beats a minute that any \tempo may have */
  private static final int MIN_PER_MINUTE = 20;

  /**
   * A short beat needs more of them, so that the music still fits in a MIDI file, which holds no
   * tempo slower than about 3.6 quarters a minute
   */
  private static final int MIN_QUARTERS_PER_MINUTE = 4;

  private static final int MAX_PER_MINUTE = 999;
  private static final String LETTERS = "cdefgab";

  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final int RELATIVE_DEFAULT_START = OCTAVE_WITHOUT_MARKS * 7 + LETTERS.indexOf('f');

  private static final int TICKS_PER_SIXTY_FOURTH = 12;
  private static final int TICKS_PER_QUARTER = 192;
  private static final int TICKS_PER_WHOLE = 768;

  private static final String TRIPLET = "3/2";

  /** Defaults for a staff that does not say otherwise */
  private static final String DEFAULT_CLEF = "Treble";

  private static final Key DEFAULT_KEY = new Key("C", "Natural", "Major");
  private static final Time DEFAULT_TIME = new Time(4, "4");

  /** Where the marks after a note or rest are; null for those it does not have */
  private static class MarkTokens {
    Token tie;
    Token slurStart;
    Token slurEnd;
    Token dynamic;

    /** A \< or \> */
    Token hairpin;

    Token hairpinEnd;
    Token fermata;

    /** Those such as -. and ->, in the order they are written; empty without any */
    final List<Token> articulations = new ArrayList<Token>();
  }

  /**
   * One written-out event, or something between events: a bar check, \tempo, \key, \clef, \time or
   * the start or end of a \repeat volta or of one of its endings
   */
  private static class Item {
    /** Null for anything that is between events */
    final Event event;

    /** Verified once the music is known; null for anything else */
    private Token barCheck;

    /** Null for anything but a \tempo */
    private TempoMark tempo;

    /** Null for anything but a \key */
    private LunaParser.KeySignatureContext key;

    /** Null for anything but a \clef */
    private LunaParser.ClefContext clef;

    /** Null for anything but a \time */
    private LunaParser.TimeSignatureContext time;

    /** The \repeat volta that starts here, or null */
    private LunaParser.RepeatContext repeatStart;

    /** The \repeat volta that ends here, or null */
    private LunaParser.RepeatContext repeatEnd;

    /** The ending that starts here, and the \alternative it is in, or null */
    private Ending endingStart;

    private LunaParser.EndingsContext endings;

    /** An ending ends here */
    private boolean isEndingEnd;

    /** Null for anything that is between events */
    final MarkTokens marks;

    /** The \tuplet that this note or rest is in, or null */
    final Token triplet;

    private Item(Event event, MarkTokens marks, Token triplet) {
      this.event = event;
      this.marks = marks;
      this.triplet = triplet;
    }

    static Item event(Event event, MarkTokens marks) {
      return new Item(event, marks, null);
    }

    static Item barCheck(Token bar) {
      Item item = new Item(null, new MarkTokens(), null);
      item.barCheck = bar;
      return item;
    }

    static Item tempo(TempoMark tempo) {
      Item item = new Item(null, new MarkTokens(), null);
      item.tempo = tempo;
      return item;
    }

    static Item key(LunaParser.KeySignatureContext key) {
      Item item = new Item(null, new MarkTokens(), null);
      item.key = key;
      return item;
    }

    static Item clef(LunaParser.ClefContext clef) {
      Item item = new Item(null, new MarkTokens(), null);
      item.clef = clef;
      return item;
    }

    static Item time(LunaParser.TimeSignatureContext time) {
      Item item = new Item(null, new MarkTokens(), null);
      item.time = time;
      return item;
    }

    static Item repeatStart(LunaParser.RepeatContext repeat) {
      Item item = new Item(null, new MarkTokens(), null);
      item.repeatStart = repeat;
      return item;
    }

    static Item repeatEnd(LunaParser.RepeatContext repeat) {
      Item item = new Item(null, new MarkTokens(), null);
      item.repeatEnd = repeat;
      return item;
    }

    static Item endingStart(LunaParser.EndingsContext endings, Ending ending) {
      Item item = new Item(null, new MarkTokens(), null);
      item.endings = endings;
      item.endingStart = ending;
      return item;
    }

    static Item endingEnd() {
      Item item = new Item(null, new MarkTokens(), null);
      item.isEndingEnd = true;
      return item;
    }

    Item inTriplet(Token tuplet, boolean isLast) {
      return new Item(event.withLength(event.length.inTriplet(isLast)), marks, tuplet);
    }

    int ticks() {
      return event == null ? 0 : event.length.ticks();
    }

    /** One for a note, more for a chord, and none for anything else */
    List<Pitch> pitches() {
      return event instanceof Note ? ((Note) event).pitches : new ArrayList<Pitch>();
    }
  }

  /** A \tempo and where it is written */
  private static class TempoMark {
    final Tempo tempo;
    final Token start;

    TempoMark(Tempo tempo, Token start) {
      this.tempo = tempo;
      this.start = start;
    }
  }

  /** Where a \repeat volta is, in ticks after the start of the music */
  private static class Volta {
    final LunaParser.RepeatContext ctx;
    final int start;
    final int end;

    /** Where each of its endings starts */
    final List<Integer> endings;

    Volta(LunaParser.RepeatContext ctx, int start, int end, List<Integer> endings) {
      this.ctx = ctx;
      this.start = start;
      this.end = end;
      this.endings = endings;
    }

    /** Where the last ending starts, after which nothing is repeated; the end when it has none */
    int lastPart() {
      return endings.isEmpty() ? end : endings.get(endings.size() - 1);
    }

    boolean isSame(Volta other) {
      return start == other.start
          && end == other.end
          && passes(ctx) == passes(other.ctx)
          && endings.equals(other.endings);
    }
  }

  /** What the settings of one staff say; null for what they do not say */
  private static class Settings {
    LunaParser.ClefContext clef;
    LunaParser.KeySignatureContext key;
    LunaParser.TimeSignatureContext time;
    LunaParser.PickupContext pickup;
  }

  /**
   * A note or rest without a length repeats the previous one, dots included; null at the start of a
   * staff or music block, until a length is written
   */
  private String duration = null;

  private int dots = 0;

  /**
   * Inside \relative: the previous note as a diatonic step count (octave * 7 + letter), else null
   */
  private Integer previous = null;

  private boolean isInTriplet = false;
  private boolean isInVolta = false;

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  private final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    List<Item> items = items(ctx.event());
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    addTimes(items, times);
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    addEndings(items, endings);
    List<Event> events = events(items, bars(times, endings, null), new Settings());
    checkTemposBeforeRepeats(items);
    return new Block(ctx.name.getText(), events);
  }

  /**
   * score name << \new Staff { ... } ... >>: every \time and the pickup are looked for in all of
   * the staves first, as they hold for the staves before them too
   */
  public Score score(LunaParser.ScoreContext ctx) {
    List<Settings> settings = new ArrayList<Settings>();
    for (LunaParser.StaffContext staff : ctx.staff()) {
      settings.add(settings(staff));
    }
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    if (sharedTime(settings) != null) {
      times.put(0, sharedTime(settings));
    }
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    List<List<Item>> music = new ArrayList<List<Item>>();
    for (LunaParser.StaffContext staff : ctx.staff()) {
      List<Item> items = items(staff);
      addTimes(items, times);
      addEndings(items, endings);
      music.add(items);
    }
    checkSameRepeats(music);
    checkTimesOfEndings(music, times);
    Length pickup = sharedPickup(settings, firstTime(times));
    Bars bars = bars(times, endings, pickup);
    List<Staff> staves = new ArrayList<Staff>();
    for (int i = 0; i < settings.size(); i++) {
      Settings staff = settings.get(i);
      String clef = staff.clef == null ? DEFAULT_CLEF : clef(staff.clef);
      Key key = staff.key == null ? DEFAULT_KEY : key(staff.key);
      List<Event> events = events(music.get(i), bars, staff);
      staves.add(new Staff(clef, key, firstTime(times), pickup, events));
    }
    for (List<Item> items : music) {
      checkTemposBeforeRepeats(items);
    }
    return new Score(ctx.name.getText(), staves);
  }

  /** \clef bass \key d \major \time 7/4 \partial 4, in any order and each at most once */
  private static Settings settings(LunaParser.StaffContext ctx) {
    Settings settings = new Settings();
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.SettingContext setting : ctx.setting()) {
      String what = setting.start.getText();
      if (given.containsKey(what)) {
        throw CompileError.at(
            setting, what + " given twice in one staff, first on line " + given.get(what));
      }
      given.put(what, setting.start.getLine());
      if (setting.clef() != null) {
        settings.clef = setting.clef();
      } else if (setting.keySignature() != null) {
        settings.key = setting.keySignature();
      } else if (setting.timeSignature() != null) {
        settings.time = setting.timeSignature();
      } else if (setting.pickup() != null) {
        settings.pickup = setting.pickup();
      }
    }
    return settings;
  }

  /** The \time that the staves start with, null when none of them gives one */
  private static LunaParser.TimeSignatureContext sharedTime(List<Settings> settings) {
    LunaParser.TimeSignatureContext shared = null;
    for (Settings staff : settings) {
      if (staff.time == null) {
        continue;
      }
      Time time = time(staff.time);
      if (shared != null && !time.isSame(time(shared))) {
        throw CompileError.at(
            staff.time,
            "\\time "
                + time
                + " after \\time "
                + time(shared)
                + " in another staff: all staves of a score share one");
      }
      shared = staff.time;
    }
    return shared;
  }

  /**
   * Adds every \time between these items to times, by how many ticks after the start of the music
   * it comes: there is only one at a time, and it needs a note or rest after it
   */
  private static void addTimes(
      List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    int position = 0;
    LunaParser.TimeSignatureContext last = null;
    for (Item item : items) {
      position += item.ticks();
      if (item.event != null) {
        last = null;
      }
      if (item.time == null) {
        continue;
      }
      last = item.time;
      LunaParser.TimeSignatureContext other = times.get(position);
      if (other != null && !time(other).isSame(time(last))) {
        throw CompileError.at(
            last,
            "another \\time starts at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      times.put(position, last);
    }
    checkSomethingFollows(last);
  }

  /** The \time at the start of the music, 4/4 when there is none */
  private static Time firstTime(TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    return times.containsKey(0) ? time(times.get(0)) : DEFAULT_TIME;
  }

  /**
   * Every \time after the first one must come at the start of a bar, and so must a first ending;
   * the others start one, even when the ending before them stopped inside a bar
   *
   * @param endings every ending of the score, by how many ticks after the start of the music it is
   */
  private static Bars bars(
      TreeMap<Integer, LunaParser.TimeSignatureContext> times,
      TreeMap<Integer, Item> endings,
      Length pickup) {
    Bars bars = new Bars(firstTime(times), pickup);
    TreeSet<Integer> places = new TreeSet<Integer>(times.keySet());
    places.addAll(endings.keySet());
    for (Integer ticks : places) {
      int position = bars.start + ticks;
      if (endings.containsKey(ticks)) {
        addEnding(bars, position, endings.get(ticks));
      }
      if (ticks > 0 && times.containsKey(ticks)) {
        addTime(bars, position, times.get(ticks));
      }
    }
    return bars;
  }

  private static void addTime(Bars bars, int position, LunaParser.TimeSignatureContext ctx) {
    int intoBar = bars.intoBar(position);
    if (intoBar != 0) {
      Time before = bars.time(position);
      throw CompileError.at(
          ctx,
          "a \\time must come at the start of a bar: this one comes "
              + fraction(intoBar, before)
              + " into a "
              + before
              + " bar");
    }
    bars.change(position, time(ctx));
  }

  private static void addEnding(Bars bars, int position, Item ending) {
    Time time = bars.time(position);
    if (ending.endingStart.first > 1) {
      bars.change(position, time);
    } else if (bars.intoBar(position) != 0) {
      throw CompileError.at(
          ending.endings,
          "\\alternative must come at the start of a bar: this one comes "
              + fraction(bars.intoBar(position), time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** Adds every ending in these items to endings, by how many ticks after the start it is */
  private static void addEndings(List<Item> items, TreeMap<Integer, Item> endings) {
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.endingStart != null) {
        endings.put(position, item);
      }
    }
  }

  /** The \partial of the staves, null when none of them gives one */
  private static Length sharedPickup(List<Settings> settings, Time time) {
    Length shared = null;
    for (Settings staff : settings) {
      if (staff.pickup == null) {
        continue;
      }
      Length pickup = written(staff.pickup.length());
      if (shared != null && pickup.ticks() != shared.ticks()) {
        throw CompileError.at(
            staff.pickup, "another staff has another \\partial: all staves of a score share one");
      }
      if (pickup.ticks() >= time.barTicks()) {
        throw CompileError.at(
            staff.pickup, "a \\partial must be shorter than a bar, which is " + time + " here");
      }
      shared = pickup;
    }
    return shared;
  }

  /** What is in a staff after its settings */
  private List<Item> items(LunaParser.StaffContext ctx) {
    // Each staff starts without a length, even after another staff
    duration = null;
    dots = 0;

    // A \tempo may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.TempoContext tempo : ctx.tempo()) {
      items.add(tempo(tempo));
    }
    items.addAll(items(ctx.event()));
    return items;
  }

  /**
   * The events of these items, once everything about them is checked
   *
   * @param settings the \key and \clef before all of them, if any
   */
  private List<Event> events(List<Item> items, Bars bars, Settings settings) {
    checkBars(items, bars);
    checkTempos(items);
    checkKeysAndClefs(items, settings);
    checkTies(items);
    checkSlurs(items);
    checkHairpins(items);
    List<Event> checked = new ArrayList<Event>();
    Changes changes = new Changes();
    for (Item item : items) {
      if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.key != null) {
        changes.key = key(item.key);
      } else if (item.clef != null) {
        changes.clef = clef(item.clef);
      } else if (item.time != null) {
        changes.time = time(item.time);
      } else if (item.repeatStart != null) {
        changes.startsRepeat = true;
      } else if (item.repeatEnd != null && endings(item.repeatEnd) == null) {
        checked.get(checked.size() - 1).changes.passes = passes(item.repeatEnd);
      } else if (item.endingStart != null) {
        changes.ending = item.endingStart;
      } else if (item.isEndingEnd) {
        checked.get(checked.size() - 1).changes.endsEnding = true;
      } else if (item.event != null) {
        checked.add(item.event.withChanges(changes));
        changes = new Changes();
      }
    }
    return checked;
  }

  /** Every event in the order it is written, with what \repeat unfold repeats written out */
  private List<Item> items(List<LunaParser.EventContext> events) {
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
      if (event.note() != null) {
        items.add(note(event.note()));
      } else if (event.chord() != null) {
        items.add(chord(event.chord()));
      } else if (event.rest() != null) {
        items.add(rest(event.rest()));
      } else if (event.repeat() != null) {
        items.addAll(repeat(event.repeat()));
      } else if (event.endings() != null) {
        // The \repeat it belongs to reads it
        if (repeatOf(event.endings()) == null) {
          throw CompileError.at(
              event,
              "an \\alternative must be right after a \\repeat, or the last thing in its { }");
        }
      } else if (event.relative() != null) {
        items.addAll(relative(event.relative()));
      } else if (event.triplet() != null) {
        items.addAll(triplet(event.triplet()));
      } else if (event.barCheck() != null) {
        items.add(Item.barCheck(event.barCheck().BAR_CHECK().getSymbol()));
      } else if (event.tempo() != null) {
        items.add(tempo(event.tempo()));
      } else if (event.keySignature() != null) {
        items.add(Item.key(event.keySignature()));
      } else if (event.clef() != null) {
        items.add(Item.clef(event.clef()));
      } else if (event.timeSignature() != null) {
        items.add(Item.time(event.timeSignature()));
      }
    }
    return items;
  }

  /**
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once, so a duration carried
   * into them is the same in every pass; with an \alternative each pass ends in its own ending
   */
  private List<Item> repeat(LunaParser.RepeatContext ctx) {
    if (ctx.kind.getType() == LunaLexer.VOLTA) {
      return volta(ctx);
    }
    int times = passes(ctx);
    LunaParser.EndingsContext alternative = endings(ctx);
    List<Item> once = items(ctx.event());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    List<Item> all = new ArrayList<Item>();
    for (int pass = 1; pass <= times; pass++) {
      all.addAll(once);
      for (int i = 0; i < endings.size(); i++) {
        Ending ending = ending(i, endings.size(), times);
        if (pass >= ending.first && pass <= ending.last) {
          all.addAll(endings.get(i));
        }
      }
    }
    return all;
  }

  /** How many times a \repeat is played; with volta, once would be no repeat at all */
  private static int passes(LunaParser.RepeatContext ctx) {
    boolean isVolta = ctx.kind.getType() == LunaLexer.VOLTA;
    int least = isVolta ? 2 : 1;
    String text = ctx.times.getText();
    int times = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (times < least || times > MAX_PASSES) {
      String what = isVolta ? "\\repeat volta" : "a repeat";
      throw CompileError.at(
          ctx.times, what + " needs " + least + " to " + MAX_PASSES + " passes, not " + text);
    }
    return times;
  }

  /** The \alternative of a \repeat, in its braces or after them; null without one */
  private static LunaParser.EndingsContext endings(LunaParser.RepeatContext ctx) {
    LunaParser.EndingsContext inside = null;
    if (!ctx.event().isEmpty()) {
      inside = endingsOf(ctx, ctx.event().get(ctx.event().size() - 1));
    }
    LunaParser.EndingsContext after = endingsOf(ctx, sibling(ctx.getParent(), 1));
    if (inside != null && after != null) {
      throw CompileError.at(after, "a \\repeat has at most one \\alternative");
    }
    LunaParser.EndingsContext endings = inside == null ? after : inside;
    if (endings == null) {
      return null;
    }
    int count = endings.ending().size();
    if (count < 2) {
      throw CompileError.at(
          endings, "\\alternative needs two endings or more, like { { d4 } { e4 } }");
    }
    if (count > passes(ctx)) {
      throw CompileError.at(
          endings,
          "this \\alternative has "
              + count
              + " endings, but the \\repeat has only "
              + passes(ctx)
              + " passes");
    }
    return endings;
  }

  /** This event as the \alternative of this \repeat; null when it is something else */
  private static LunaParser.EndingsContext endingsOf(
      LunaParser.RepeatContext repeat, ParseTree event) {
    if (!(event instanceof LunaParser.EventContext)) {
      return null;
    }
    LunaParser.EndingsContext endings = ((LunaParser.EventContext) event).endings();
    return endings != null && repeatOf(endings) == repeat ? endings : null;
  }

  /**
   * The \repeat right before this \alternative, or the one that it is the last event of, or null
   */
  private static LunaParser.RepeatContext repeatOf(LunaParser.EndingsContext endings) {
    ParserRuleContext event = endings.getParent();
    ParseTree before = sibling(event, -1);
    if (before instanceof LunaParser.EventContext) {
      LunaParser.RepeatContext repeat = ((LunaParser.EventContext) before).repeat();
      if (repeat != null) {
        return repeat;
      }
    }
    boolean isLast = !(sibling(event, 1) instanceof LunaParser.EventContext);
    if (isLast && event.getParent() instanceof LunaParser.RepeatContext) {
      return (LunaParser.RepeatContext) event.getParent();
    }
    return null;
  }

  /** What is this many places after it in the same braces, or null */
  private static ParseTree sibling(ParserRuleContext ctx, int places) {
    ParserRuleContext parent = ctx.getParent();
    int index = parent.children.indexOf(ctx) + places;
    return index >= 0 && index < parent.children.size() ? parent.children.get(index) : null;
  }

  /** The first ending is for all passes that the others leave */
  private static Ending ending(int index, int count, int passes) {
    int last = passes - count + 1 + index;
    return new Ending(index == 0 ? 1 : last, last, passes);
  }

  /** What is in each of these endings, in order */
  private List<List<Item>> endingItems(LunaParser.EndingsContext ctx) {
    List<List<Item>> endings = new ArrayList<List<Item>>();
    for (LunaParser.EndingContext ending : ctx.ending()) {
      List<Item> items = items(ending.event());
      if (!hasEvent(items)) {
        throw CompileError.at(ending, "this ending has nothing to play: it needs a note or rest");
      }
      endings.add(items);
    }
    return endings;
  }

  /**
   * \repeat volta 2 { d e } -> d e, between two repeat signs; with an \alternative the endings are
   * after it, and there is a repeat sign after each of them but the last
   */
  private List<Item> volta(LunaParser.RepeatContext ctx) {
    int passes = passes(ctx);
    if (isInVolta) {
      throw CompileError.at(ctx, "\\repeat volta inside \\repeat volta is not supported");
    }
    if (isInTriplet) {
      throw CompileError.at(ctx, "\\repeat volta inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = endings(ctx);
    isInVolta = true;
    List<Item> body = items(ctx.event());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    isInVolta = false;

    if (!hasEvent(body)) {
      throw CompileError.at(
          ctx, "this \\repeat volta has nothing to repeat: it needs a note or rest");
    }
    checkNoTempoAtEnd(
        body,
        alternative == null
            ? "a \\tempo at the end of a \\repeat volta goes after its }"
            : "a \\tempo right before the endings goes into each of them");
    List<Item> items = new ArrayList<Item>();
    items.add(Item.repeatStart(ctx));
    items.addAll(body);
    for (int i = 0; i < endings.size(); i++) {
      boolean isLast = i == endings.size() - 1;
      if (!isLast) {
        checkNoTempoAtEnd(
            endings.get(i), "a \\tempo at the end of an ending is only for the last one");
        checkNoTime(endings.get(i));
      }
      items.add(Item.endingStart(alternative, ending(i, endings.size(), passes)));
      items.addAll(endings.get(i));
      items.add(Item.endingEnd());
    }
    items.add(Item.repeatEnd(ctx));
    return items;
  }

  private static boolean hasEvent(List<Item> items) {
    for (Item item : items) {
      if (item.event != null) {
        return true;
      }
    }
    return false;
  }

  /**
   * No \tempo at the very end: it would be unclear whether it holds for the next pass too, or only
   * for what is written after it
   */
  private static void checkNoTempoAtEnd(List<Item> items, String message) {
    TempoMark last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(last.start, message);
    }
  }

  /**
   * No \time in an ending but the last: the next ending would go back to the \time from before the
   * endings without a sign for it
   */
  private static void checkNoTime(List<Item> ending) {
    for (Item item : ending) {
      if (item.time != null) {
        throw CompileError.at(item.time, "among the endings only the last one can have a \\time");
      }
    }
  }

  private static int ticks(List<Item> items) {
    int ticks = 0;
    for (Item item : items) {
      ticks += item.ticks();
    }
    return ticks;
  }

  /** Every \repeat volta in these items, in order */
  private static List<Volta> voltas(List<Item> items) {
    List<Volta> voltas = new ArrayList<Volta>();
    int position = 0;
    int start = 0;
    List<Integer> endings = new ArrayList<Integer>();
    for (Item item : items) {
      position += item.ticks();
      if (item.repeatStart != null) {
        start = position;
        endings = new ArrayList<Integer>();
      } else if (item.endingStart != null) {
        endings.add(position);
      } else if (item.repeatEnd != null) {
        voltas.add(new Volta(item.repeatEnd, start, position, endings));
      }
    }
    return voltas;
  }

  /**
   * The staves go back together, so each one that is still playing has the same repeats: a repeat
   * sign is drawn on every staff, so every staff that is still playing must have it
   */
  private static void checkSameRepeats(List<List<Item>> music) {
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        for (int other = 0; other < music.size(); other++) {
          if (ticks(music.get(other)) > volta.start && !hasSame(music.get(other), volta)) {
            throw CompileError.at(
                volta.ctx,
                "staff "
                    + (other + 1)
                    + " has no such \\repeat volta at the same time: all staves of a score need the"
                    + " same ones");
          }
        }
      }
    }
  }

  /**
   * Each ending after the first one goes back to the \time from before the endings, in every staff;
   * so a new \time at its start must be in every staff, or it would hold for only some of them
   *
   * @param times every \time of the score, by how many ticks after the start of the music it is
   */
  private static void checkTimesOfEndings(
      List<List<Item>> music, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (int i = 0; i < music.size(); i++) {
      TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
      addEndings(music.get(i), endings);
      TreeMap<Integer, LunaParser.TimeSignatureContext> own =
          new TreeMap<Integer, LunaParser.TimeSignatureContext>();
      addTimes(music.get(i), own);
      for (Integer ticks : endings.keySet()) {
        boolean isFirst = endings.get(ticks).endingStart.first == 1;
        if (!isFirst && times.containsKey(ticks) && !own.containsKey(ticks)) {
          throw CompileError.at(
              times.get(ticks),
              "a \\time at the start of an ending must be in every staff: staff "
                  + (i + 1)
                  + " has none there");
        }
      }
    }
  }

  private static boolean hasSame(List<Item> staff, Volta wanted) {
    for (Volta volta : voltas(staff)) {
      if (volta.isSame(wanted)) {
        return true;
      }
    }
    return false;
  }

  /**
   * A \tempo right before a \repeat volta is over the repeat sign, so it could be meant for the
   * first pass or for all of them; when the tempo changes during the repeat it must say which
   */
  private void checkTemposBeforeRepeats(List<Item> items) {
    List<Volta> voltas = voltas(items);
    int next = 0;
    TempoMark before = null;
    for (Item item : items) {
      if (item.event != null) {
        before = null;
      } else if (item.tempo != null) {
        before = item.tempo;
      } else if (item.repeatStart != null) {
        Volta volta = voltas.get(next);
        next++;
        if (before != null && hasTempoBetween(volta.start, volta.lastPart())) {
          throw CompileError.at(
              before.start,
              "the tempo changes during the \\repeat volta after this \\tempo: write this one"
                  + " inside its { }, so that every pass starts with it");
        }
        before = null;
      }
    }
  }

  private boolean hasTempoBetween(int start, int end) {
    for (int tick : tempos.keySet()) {
      if (tick > start && tick < end) {
        return true;
      }
    }
    return false;
  }

  /**
   * \tuplet 3/2 { c8 d e } -> three eighths in the time of two; what follows them is plain again
   */
  private List<Item> triplet(LunaParser.TripletContext ctx) {
    Token tuplet = ctx.TUPLET().getSymbol();
    Token fraction = ctx.FRACTION().getSymbol();
    if (isInTriplet) {
      throw CompileError.at(tuplet, "\\tuplet inside \\tuplet is not supported");
    }
    if (!fraction.getText().equals(TRIPLET)) {
      throw CompileError.at(
          fraction,
          "\\tuplet " + fraction.getText() + ": only triplets for now, \\tuplet " + TRIPLET);
    }
    isInTriplet = true;
    List<Item> plain = items(ctx.event());
    isInTriplet = false;

    int last = -1;
    int written = 0;
    for (int i = 0; i < plain.size(); i++) {
      if (plain.get(i).event != null) {
        last = i;
        written += plain.get(i).ticks();
      }
    }
    // Then it lasts a whole number of 64ths, so what follows it can be written without a triplet
    if (last < 0 || written % (3 * TICKS_PER_SIXTY_FOURTH) != 0) {
      throw CompileError.at(
          tuplet, "a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }");
    }
    List<Item> items = new ArrayList<Item>();
    for (int i = 0; i < plain.size(); i++) {
      Item item = plain.get(i);
      items.add(item.event == null ? item : item.inTriplet(tuplet, i == last));
    }
    return items;
  }

  /**
   * Every | must come where a bar starts, and every triplet must end in the bar it starts in; the
   * first bar starts after the pickup, if any
   */
  private static void checkBars(List<Item> items, Bars bars) {
    int position = bars.start;
    int tripletStart = -1;
    for (Item item : items) {
      if (item.triplet != null && tripletStart < 0) {
        tripletStart = position;
      }
      position += item.ticks();
      if (item.triplet != null && item.event.length.isLastInTriplet) {
        int last = position - 1;
        if (tripletStart - bars.intoBar(tripletStart) != last - bars.intoBar(last)) {
          throw CompileError.at(
              item.triplet,
              "this triplet crosses a barline: it must stay within one "
                  + bars.time(tripletStart)
                  + " bar");
        }
        tripletStart = -1;
      }
      int intoBar = bars.intoBar(position);
      Time time = bars.time(position);
      if (item.barCheck != null && intoBar != 0) {
        throw CompileError.at(
            item.barCheck,
            "bar check failed: this | comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
    }
  }

  /**
   * There is only one tempo at a time, also in the staves before this one, and every \tempo needs a
   * note or rest after it
   */
  private void checkTempos(List<Item> items) {
    int position = 0;
    TempoMark last = null;
    for (Item item : items) {
      position += item.ticks();
      if (item.event != null) {
        last = null;
      }
      if (item.tempo == null) {
        continue;
      }
      last = item.tempo;
      TempoMark other = tempos.get(position);
      if (other != null && !other.tempo.isSame(last.tempo)) {
        throw CompileError.at(
            last.start,
            "another \\tempo starts at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      tempos.put(position, last);
    }
    if (last != null) {
      throw CompileError.at(
          last.start, "nothing is played at this \\tempo: a note or rest must follow");
    }
  }

  /**
   * There is only one key and one clef at a time, and every \key and \clef needs a note or rest
   * after it
   */
  private static void checkKeysAndClefs(List<Item> items, Settings settings) {
    ParserRuleContext key = settings.key;
    ParserRuleContext clef = settings.clef;
    for (Item item : items) {
      if (item.event != null) {
        key = null;
        clef = null;
      } else if (item.key != null) {
        checkSame(key, item.key);
        key = item.key;
      } else if (item.clef != null) {
        checkSame(clef, item.clef);
        clef = item.clef;
      }
    }
    // One before all of the music may also be before none at all
    if (key != settings.key) {
      checkSomethingFollows(key);
    }
    if (clef != settings.clef) {
      checkSomethingFollows(clef);
    }
  }

  /** Two \key or two \clef at the same time must agree; before is null when there is only one */
  private static void checkSame(ParserRuleContext before, ParserRuleContext change) {
    if (before != null && !isSame(before, change)) {
      throw CompileError.at(
          change,
          "another "
              + change.start.getText()
              + " starts at the same time, on line "
              + before.start.getLine()
              + ": a staff has one at a time");
    }
  }

  private static boolean isSame(ParserRuleContext some, ParserRuleContext other) {
    if (some instanceof LunaParser.ClefContext) {
      return clef((LunaParser.ClefContext) some).equals(clef((LunaParser.ClefContext) other));
    }
    return key((LunaParser.KeySignatureContext) some)
        .isSame(key((LunaParser.KeySignatureContext) other));
  }

  /** The last \key or \clef of a staff, which is null when a note or rest came after it */
  private static void checkSomethingFollows(ParserRuleContext last) {
    if (last != null) {
      throw CompileError.at(
          last,
          "nothing is played after this " + last.start.getText() + ": a note or rest must follow");
    }
  }

  /**
   * In beats when it is a whole number of them, else in sixteenths, thirty-seconds or 64ths: 3/4,
   * 3/16, 3/32, 7/64; after a dotted 64th or in the middle of a triplet none of them fits, so it is
   * as short as it can be: 3/128, 1/12
   */
  private static String fraction(int ticks, Time time) {
    if (ticks % time.beatTicks() == 0) {
      return ticks / time.beatTicks() + "/" + time.beat;
    }
    for (int part = 16; part <= 64; part *= 2) {
      int ticksPerPart = TICKS_PER_WHOLE / part;
      if (ticks % ticksPerPart == 0) {
        return ticks / ticksPerPart + "/" + part;
      }
    }
    int parts = TICKS_PER_WHOLE;
    while (ticks % 2 == 0 && parts % 2 == 0) {
      ticks /= 2;
      parts /= 2;
    }
    if (ticks % 3 == 0) {
      ticks /= 3;
      parts /= 3;
    }
    return ticks + "/" + parts;
  }

  /**
   * A tied note must be followed by a note of the same pitch; only what is between events, such as
   * a bar check, may sit in between. In chords one pitch that both have is enough, and only what
   * both have is held on
   */
  private static void checkTies(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      Token tie = item.marks.tie;
      if (tie == null) {
        continue;
      }
      int next = i + 1;
      while (next < items.size() && items.get(next).event == null) {
        next++;
      }
      if (next == items.size()) {
        throw CompileError.at(tie, "this ~ ties to nothing: a note of the same pitch must follow");
      }
      Item after = items.get(next);
      if (after.pitches().isEmpty()) {
        throw CompileError.at(tie, "this ~ ties to a rest: a note of the same pitch must follow");
      }
      if (!haveOneTogether(item.pitches(), after.pitches())) {
        throw CompileError.at(
            tie,
            "this ~ ties "
                + show(item.pitches())
                + " to "
                + show(after.pitches())
                + ": a tie needs the same pitch on both sides");
      }
    }
  }

  /** Every ( needs a ) on a later note, before the next ( */
  private static void checkSlurs(List<Item> items) {
    Token open = null;
    for (Item item : items) {
      // Whichever is written first: a note ends the slur before it, and then starts its own
      if (item.marks.slurEnd != null) {
        if (open == null) {
          throw CompileError.at(
              item.marks.slurEnd, "this ) ends no slur: an earlier note needs a (, like d4( e)");
        }
        open = null;
      }
      if (item.marks.slurStart != null) {
        if (open != null) {
          throw CompileError.at(
              item.marks.slurStart,
              "this ( starts a slur inside the one from line "
                  + open.getLine()
                  + ": that one must end with a ) first");
        }
        open = item.marks.slurStart;
      }
    }
    if (open != null) {
      throw CompileError.at(open, "this slur never ends: a later note needs a ), like d4( e)");
    }
  }

  /** Every \< or \> needs an end on a later note: a \!, a dynamic, or the next \< or \> */
  private static void checkHairpins(List<Item> items) {
    Token open = null;
    for (Item item : items) {
      MarkTokens marks = item.marks;
      if (marks.hairpinEnd != null && open == null) {
        throw CompileError.at(
            marks.hairpinEnd,
            "this \\! ends no hairpin: an earlier note or rest needs a \\< or \\>, like d4\\<"
                + " e\\!");
      }
      if (marks.hairpinEnd != null || marks.dynamic != null) {
        open = null;
      }
      if (marks.hairpin != null) {
        open = marks.hairpin;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open,
          "this "
              + open.getText()
              + " never ends: a later note or rest needs a \\! or a dynamic, like d4\\< e\\f");
    }
  }

  private static boolean haveOneTogether(List<Pitch> some, List<Pitch> others) {
    for (Pitch pitch : some) {
      if (isIn(others, pitch)) {
        return true;
      }
    }
    return false;
  }

  private static boolean isIn(List<Pitch> pitches, Pitch wanted) {
    for (Pitch pitch : pitches) {
      if (pitch.isSame(wanted)) {
        return true;
      }
    }
    return false;
  }

  /** D3 for a note, and <C3 E3> for a chord */
  private static String show(List<Pitch> pitches) {
    if (pitches.size() == 1) {
      return pitches.get(0).toString();
    }
    List<String> all = new ArrayList<String>();
    for (Pitch pitch : pitches) {
      all.add(pitch.toString());
    }
    return "<" + String.join(" ", all) + ">";
  }

  /**
   * \relative c' { ... }: each note is put in the octave nearest the previous one (at most a fourth
   * away), then moved by its own ' and , marks; the start pitch is written in absolute octaves, f
   * (F3) when none is given
   */
  private List<Item> relative(LunaParser.RelativeContext ctx) {
    if (previous != null) {
      throw CompileError.at(ctx, "\\relative inside \\relative is not supported");
    }
    if (ctx.start == null) {
      previous = RELATIVE_DEFAULT_START;
    } else {
      int octave = OCTAVE_WITHOUT_MARKS + marks(ctx.octave());
      previous = octave * 7 + LETTERS.indexOf(ctx.start.getText().charAt(0));
    }
    List<Item> items = items(ctx.event());
    previous = null;
    return items;
  }

  /** d'' -> 2, d, -> -1; d,' is an error */
  private static int marks(List<LunaParser.OctaveContext> octave) {
    int marks = 0;
    for (LunaParser.OctaveContext mark : octave) {
      if (mark.start.getType() != octave.get(0).start.getType()) {
        throw CompileError.at(mark, "a note goes up with ' or down with , but not both");
      }
      marks += mark.OCTAVE_UP() != null ? 1 : -1;
    }
    return marks;
  }

  /** fis'4. -> F#4, a dotted quarter */
  private Item note(LunaParser.NoteContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(pitch(ctx.pitch()));
    Length length = length(ctx.length(), ctx.pitch(), ctx.pitch().getText());
    return note(pitches, length, ctx.mark());
  }

  /**
   * <c e g>4 -> C3, E3 and G3, a quarter; inside \relative each one is near the one before it, and
   * what comes after the chord is near its first one
   */
  private Item chord(LunaParser.ChordContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    List<String> written = new ArrayList<String>();
    Integer first = null;
    for (LunaParser.PitchContext one : ctx.pitch()) {
      Pitch pitch = pitch(one);
      if (isIn(pitches, pitch)) {
        throw CompileError.at(one, pitch + " is already in this chord");
      }
      pitches.add(pitch);
      written.add(one.getText());
      if (first == null) {
        first = previous;
      }
    }
    previous = first;
    Length length = length(ctx.length(), ctx, "<" + String.join(" ", written) + ">");
    return note(pitches, length, ctx.mark());
  }

  private static Item note(List<Pitch> pitches, Length length, List<LunaParser.MarkContext> ctx) {
    MarkTokens tokens = marksAfter(ctx, "note");
    return Item.event(new Note(pitches, length, marks(tokens)), tokens);
  }

  private static Marks marks(MarkTokens tokens) {
    Marks marks = new Marks();
    marks.isTied = tokens.tie != null;
    marks.startsSlur = tokens.slurStart != null;
    marks.endsSlur = tokens.slurEnd != null;
    marks.endsHairpin = tokens.hairpinEnd != null;
    marks.hasFermata = tokens.fermata != null;
    if (tokens.dynamic != null) {
      marks.dynamic = dynamic(tokens.dynamic);
    }
    if (tokens.hairpin != null) {
      boolean isLouder = tokens.hairpin.getType() == LunaLexer.CRESCENDO;
      marks.hairpin = isLouder ? "Crescendo" : "Decrescendo";
    }
    for (Token articulation : tokens.articulations) {
      marks.articulations.add(articulation(articulation));
    }
    return marks;
  }

  /** \mf -> Mf */
  private static String dynamic(Token token) {
    String name = token.getText().substring(1);
    return name.substring(0, 1).toUpperCase() + name.substring(1);
  }

  /** -. or \staccato -> Staccato */
  private static String articulation(Token token) {
    switch (token.getType()) {
      case LunaLexer.STACCATO:
        return "Staccato";
      case LunaLexer.STACCATISSIMO:
        return "Staccatissimo";
      case LunaLexer.TENUTO:
        return "Tenuto";
      case LunaLexer.PORTATO:
        return "Portato";
      case LunaLexer.ACCENT:
        return "Accent";
      default:
        return "Marcato";
    }
  }

  /** The earlier one of the same kind, or null */
  private static Token sameKind(List<Token> tokens, Token wanted) {
    for (Token token : tokens) {
      if (token.getType() == wanted.getType()) {
        return token;
      }
    }
    return null;
  }

  /**
   * The marks in any order, each at most once
   *
   * @param owner what they are after: a note or a rest
   */
  private static MarkTokens marksAfter(List<LunaParser.MarkContext> ctx, String owner) {
    MarkTokens marks = new MarkTokens();
    for (LunaParser.MarkContext mark : ctx) {
      Token token = mark.start;
      String kind = token.getText();
      Token before;
      switch (token.getType()) {
        case LunaLexer.TIE:
          before = marks.tie;
          marks.tie = token;
          break;
        case LunaLexer.SLUR_START:
          before = marks.slurStart;
          marks.slurStart = token;
          break;
        case LunaLexer.SLUR_END:
          before = marks.slurEnd;
          marks.slurEnd = token;
          break;
        case LunaLexer.HAIRPIN_END:
          before = marks.hairpinEnd;
          marks.hairpinEnd = token;
          break;
        case LunaLexer.DYNAMIC:
          kind = "dynamic";
          before = marks.dynamic;
          marks.dynamic = token;
          break;
        case LunaLexer.CRESCENDO:
        case LunaLexer.DECRESCENDO:
          kind = "\\< or \\>";
          before = marks.hairpin;
          marks.hairpin = token;
          break;
        case LunaLexer.FERMATA:
          before = marks.fermata;
          marks.fermata = token;
          break;
        default:
          before = sameKind(marks.articulations, token);
          marks.articulations.add(token);
          break;
      }
      if (before != null) {
        throw CompileError.at(
            token,
            "a "
                + owner
                + " has at most one "
                + kind
                + (before.getText().equals(kind)
                    ? ""
                    : ", and this one has " + before.getText() + " already"));
      }
    }
    return marks;
  }

  /** r4 -> a quarter rest; r4\p -> the same, and what follows it is soft */
  private Item rest(LunaParser.RestContext ctx) {
    Length length = length(ctx.length(), ctx, ctx.REST().getText());
    for (LunaParser.MarkContext mark : ctx.mark()) {
      if (!isForRests(mark.start)) {
        throw CompileError.at(
            mark, "a rest cannot have a " + mark.start.getText() + ", only a note can");
      }
    }
    MarkTokens tokens = marksAfter(ctx.mark(), "rest");
    return Item.event(new Rest(length, marks(tokens)), tokens);
  }

  /** Whether a rest can have this mark too */
  private static boolean isForRests(Token mark) {
    switch (mark.getType()) {
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_END:
      case LunaLexer.FERMATA:
        return true;
      default:
        return false;
    }
  }

  /** fis' -> F#4, or inside \relative the F# nearest the note before it, and an octave up */
  private Pitch pitch(LunaParser.PitchContext ctx) {
    Token name = ctx.NOTE_NAME().getSymbol();
    int step = LETTERS.indexOf(name.getText().charAt(0));
    int octave;
    if (previous == null) {
      octave = OCTAVE_WITHOUT_MARKS + marks(ctx.octave());
    } else {
      int up = Math.floorMod(step - previous, 7);
      if (up > 3) {
        // More than a fourth up, so going down is nearer
        up -= 7;
      }
      int nearest = previous + up;
      previous = nearest + 7 * marks(ctx.octave());
      octave = Math.floorDiv(previous, 7);
    }
    return new Pitch(letter(name), accidental(name), octave);
  }

  /**
   * 4. -> a dotted quarter; a missing length repeats the one before, or is an error without one
   *
   * @param text the note, chord or rest as it is written, without a length
   */
  private Length length(LunaParser.LengthContext given, ParserRuleContext noteOrRest, String text) {
    if (given == null && duration == null) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: it is the first in its staff or music block, so there is no length to repeat");
    }
    if (given != null) {
      Length length = written(given);
      duration = length.duration;
      dots = length.dots;
    }
    return new Length(duration, dots);
  }

  /** 4. -> a dotted quarter */
  private static Length written(LunaParser.LengthContext ctx) {
    String number = ctx.duration.getText();
    String duration = Music.DURATIONS.get(number);
    if (duration == null) {
      throw CompileError.at(
          ctx.duration, "duration " + number + " is not supported: use 1, 2, 4, 8, 16, 32 or 64");
    }
    if (ctx.DOT().size() > MAX_DOTS) {
      throw CompileError.at(
          ctx.DOT(MAX_DOTS).getSymbol(), "at most " + MAX_DOTS + " dots, like d4..");
    }
    return new Length(duration, ctx.DOT().size());
  }

  /** \tempo 4. = 60 -> 60 dotted quarters a minute; it is not a length for the notes after it */
  private static Item tempo(LunaParser.TempoContext ctx) {
    Length beat = written(ctx.beat);
    if (beat.duration.equals("SixtyFourth")) {
      throw CompileError.at(
          ctx.beat, "a tempo cannot count 64ths: use a beat of 1, 2, 4, 8, 16 or 32");
    }
    // How many of these beats a minute are as fast as those quarters, rounded up
    int slowest = (MIN_QUARTERS_PER_MINUTE * TICKS_PER_QUARTER + beat.ticks() - 1) / beat.ticks();
    int least = Math.max(MIN_PER_MINUTE, slowest);
    String text = ctx.perMinute.getText();
    int perMinute = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (perMinute < least || perMinute > MAX_PER_MINUTE) {
      throw CompileError.at(
          ctx.perMinute,
          "a tempo needs " + least + " to " + MAX_PER_MINUTE + " beats a minute, not " + text);
    }
    return Item.tempo(new TempoMark(new Tempo(beat, perMinute), ctx.start));
  }

  /** \clef bass -> Bass */
  private static String clef(LunaParser.ClefContext ctx) {
    String name = ctx.CLEF_NAME().getText();
    return name.substring(0, 1).toUpperCase() + name.substring(1);
  }

  /** \key d \major -> D major */
  private static Key key(LunaParser.KeySignatureContext ctx) {
    Token tonic = ctx.NOTE_NAME().getSymbol();
    String mode = ctx.scale.getType() == LunaLexer.MAJOR ? "Major" : "Minor";
    return new Key(letter(tonic), accidental(tonic), mode);
  }

  /** \time 7/4 */
  private static Time time(LunaParser.TimeSignatureContext ctx) {
    Token fraction = ctx.FRACTION().getSymbol();
    String[] parts = fraction.getText().split("/");
    int beats = parts[0].length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(parts[0]);
    if (beats < 1 || beats > MAX_BEATS) {
      throw CompileError.at(
          fraction, "a time signature needs 1 to " + MAX_BEATS + " beats, not " + parts[0]);
    }
    if (!Music.DURATIONS.containsKey(parts[1])) {
      throw CompileError.at(
          fraction, "\\time " + fraction.getText() + ": the beat must be 1, 2, 4, 8, 16, 32 or 64");
    }
    return new Time(beats, parts[1]);
  }

  /** fis -> F */
  private static String letter(Token name) {
    return name.getText().substring(0, 1).toUpperCase();
  }

  /** fis -> Sharp, bes -> Flat, d -> Natural */
  private static String accidental(Token name) {
    return Music.ACCIDENTALS.get(name.getText().substring(1));
  }
}
