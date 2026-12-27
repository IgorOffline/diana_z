package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Music.Block;
import luna.Music.ChangeGroup;
import luna.Music.Clef;
import luna.Music.Event;
import luna.Music.InstrumentName;
import luna.Music.JumpSign;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.PianoStaff;
import luna.Music.RehearsalMark;
import luna.Music.Score;
import luna.Music.Staff;
import luna.Music.Time;
import org.antlr.v4.runtime.Token;

/**
 * Reads music from the parse tree and checks it, without writing any Rust: notes, rests and
 * settings become Music values, and every error is reported here
 *
 * <p>Octaves are absolute: d is D3, d' is D4 and d, is D2
 *
 * <p>c4 8 8 has a c three times: a length alone repeats the note or chord before it
 *
 * <p><c e g>4 is a chord: its notes start and end together; a q after it is the same chord again
 *
 * <p>c4( d e) is a slur over three notes. A slur that never ends, or one that starts before the one
 * before it ends, is an error
 *
 * <p>\repeat unfold 12 { ... } writes its events out 12 times
 *
 * <p>\repeat volta 2 { ... } puts repeat signs around its events, which are played twice. All
 * staves of a score have the same ones. Another one may be inside, which is then played as often in
 * each pass
 *
 * <p>\repeat volta 2 { c1 } \alternative { { d1 } { e1 } } ends in d the first time and in e the
 * second one. The endings start with a bar, and a first one may stop before the end of its last bar
 *
 * <p>A bar check | must fall at the start of a bar of the \time that holds there, 4/4 when none is
 * given
 *
 * <p>\tuplet 3/2 { c8 d e } is a triplet: three notes in the time of two. It must fill three equal
 * parts and stay within one bar; \tuplet 5/4 has five notes in the time of four, and so on. \tuplet
 * 3/2 4 { c8 d e f g a } is two triplets, as a new one starts every quarter. A tuplet may have
 * others inside, but those have none
 *
 * <p><< { c'4 d' } \\\\ { e4 f } >> has two voices on one staff, which play at the same time: the
 * first one has its stems up, and the second one down. So far they have only notes, chords, rests,
 * ties and bar checks
 *
 * <p>\grace d8 c4 plays d just before c, which stays on its beat. The grace note takes no time of
 * its own in the bar. \afterGrace c2 { d16 e } plays d and e at the end of c, before what follows;
 * a slur may start or end at those
 *
 * <p>\partial 4 starts the music with a pickup, a quarter before the first bar; later in the music
 * the bar that it is in ends a quarter after it. A \time or \partial in one staff holds for every
 * staff of its score
 *
 * <p>\numericTimeSignature writes 4/4 and 2/2 as numbers from there on, and \defaultTimeSignature
 * with a C again
 *
 * <p>\time 3/4 between two notes starts another time there, which must be the start of a bar
 *
 * <p>\tempo 4 = 90 plays what follows it at 90 quarters a minute, in every staff of its score
 *
 * <p>\tempo "Allegro" 4 = 120 has words too, and \tempo "Allegro" only words, which are drawn and
 * change nothing else
 *
 * <p>\mark \default is a rehearsal mark at the start of what follows it, for all staves: the next
 * of A, B, C and so on, without an I. \mark 5 is an E, from which later ones count on, and \mark
 * "Solo" has words of its own, which do not count
 *
 * <p>\segnoMark \default and \codaMark \default are signs over a barline, counted for all staves
 * too, and \textEndMark "D.S. al Coda" is words that end at it; the music is played without the
 * jumps. \textMark "Trio" is words that start at a barline or a note
 *
 * <p>c4^"pizz." has words over it, and c4_"dolce" or c4-"dolce" under it; they are only drawn
 *
 * <p>c4^. has its dot over it and c4_\fermata the sign under it, wherever they would be otherwise
 *
 * <p>\key g \major between two notes changes the key of its own staff from there on, and \clef
 * treble its clef; \clef "treble_8" is one whose notes are an octave lower, and \key d \dorian is
 * in one of the church modes
 *
 * <p>\change Staff = "left" writes the notes after it on the staff \new Staff = "left" { ... } of
 * the same score, where the music for them is s4, for example
 *
 * <p>A missing length repeats the one before it, so the first note or rest of every staff and music
 * block needs one; then its rhythm never depends on the staff or block before it
 *
 * <p>d4. and d4.. are dotted, d2~ d4 is tied (the same pitch must follow), and \relative { ... }
 * puts each note in the octave nearest the note before it
 *
 * <p>c4\sustainOn d e\sustainOff has the pedal of a piano down until the e, so c and d ring on.
 * \sostenutoOn and \sostenutoOff are its middle pedal, and the left one goes up at a \treCorde
 *
 * <p>cis!4 has its sharp in any case, and cis?4 has it in parentheses; the notes that a q or a
 * length alone repeats do not
 *
 * <p>\fixed c' { c4 e } counts the ' and , marks from the octave of c', so it is C4 and E4
 *
 * <p>\transpose c d { ... } moves the notes and keys in it as far as d is from c. One inside
 * another adds to it
 *
 * <p>The notes in a \relative, \fixed or \transpose do not count for a \relative around it, which
 * goes on from its own last note
 */
public class MusicReader {
  /** The highest number that a \mark, \segnoMark or \codaMark may have */
  private static final int MAX_MARK = 999;

  /** In whole notes, with everything that is repeated; the ticks of more would not fit in an int */
  private static final int MAX_WHOLES = 20000;

  /** Defaults for a staff that does not say otherwise */
  private static final Clef DEFAULT_CLEF = new Clef("TREBLE", 0);

  private static final Key DEFAULT_KEY = new Key("C", "Natural", "Major");

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  private final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** Every \mark so far by the tick it is at, in order, as all staves count them together */
  private final TreeMap<Integer, SharedMark> rehearsalMarks = new TreeMap<Integer, SharedMark>();

  /** The same with every \segnoMark and \codaMark */
  private final TreeMap<Integer, SharedSign> jumpSigns = new TreeMap<Integer, SharedSign>();

  /** Every \textMark so far by the tick it is at */
  private final Map<Integer, Token> startWords = new HashMap<Integer, Token>();

  /** The same with every \textEndMark */
  private final Map<Integer, Token> endWords = new HashMap<Integer, Token>();

  /** Reads all staves or the music block, one after the other */
  private final ItemReader reader;

  public MusicReader(Map<String, LunaParser.MusicContext> music) {
    this.reader = new ItemReader(music);
  }

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    List<Item> items = reader.items(ctx.event());
    checkTotal(items, ctx.name);
    StaffSetup settings = new StaffSetup();
    BarReader.findPickup(items, settings);
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    BarReader.addTimes(items, times);
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    BarReader.addEndings(items, endings);
    List<List<Item>> music = new ArrayList<List<Item>>();
    music.add(items);
    RepeatReader.checkBarlines(music);
    List<StaffSetup> all = new ArrayList<StaffSetup>();
    all.add(settings);
    Length pickup = BarReader.sharedPickup(all, BarReader.firstTime(times));
    BarCounter bars =
        BarReader.bars(
            times, endings, BarReader.sharedCadenzas(music), BarReader.partials(music), pickup);
    List<Event> events = events(items, bars, settings);
    checkTemposBeforeRepeats(items);
    numberMarks();
    numberSigns();
    return new Block(ctx.name.getText(), events);
  }

  /** Its ticks are counted in an int, here and when it is played */
  static void checkTotal(List<Item> items, Token start) {
    long played = 0;
    // What is played before each repeat that is open here
    List<Long> before = new ArrayList<Long>();
    for (Item item : items) {
      played += item.ticks();
      if (item.repeatStart != null) {
        before.add(played);
        played = 0;
      } else if (item.repeatEnd != null) {
        played = before.remove(before.size() - 1) + played * RepeatReader.passes(item.repeatEnd);
      }
      if (played > (long) MAX_WHOLES * SymbolReader.TICKS_PER_WHOLE) {
        throw CompileError.at(
            start,
            "this music is too long: it may last " + MAX_WHOLES + " whole notes, with repeats");
      }
    }
  }

  /**
   * score name << \new Staff { ... } ... >>: every \time and the pickup are looked for in all of
   * the staves first, as they hold for the staves before them too
   */
  public Score score(LunaParser.ScoreContext ctx) {
    List<LunaParser.StaffContext> written = new ArrayList<LunaParser.StaffContext>();
    List<PianoStaff> pianos = new ArrayList<PianoStaff>();
    for (LunaParser.ScorePartContext part : ctx.scorePart()) {
      if (part.staff() != null) {
        written.add(part.staff());
      } else {
        int first = written.size();
        written.addAll(part.pianoStaff().staff());
        InstrumentName name = HeaderReader.instrumentName(part.pianoStaff().with());
        pianos.add(new PianoStaff(first, written.size() - 1, name));
      }
    }
    List<StaffSetup> settings = new ArrayList<StaffSetup>();
    for (LunaParser.StaffContext staff : written) {
      settings.add(settings(staff));
    }
    nameStaves(written, settings);
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    if (BarReader.sharedTime(settings) != null) {
      times.put(0, BarReader.sharedTime(settings));
    }
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    List<List<Item>> music = new ArrayList<List<Item>>();
    for (int i = 0; i < written.size(); i++) {
      List<Item> items = reader.items(written.get(i));
      checkTotal(items, written.get(i).start);
      BarReader.findPickup(items, settings.get(i));
      BarReader.addTimes(items, times);
      BarReader.addEndings(items, endings);
      music.add(items);
    }
    RepeatReader.checkSameRepeats(music);
    RepeatReader.checkTimesOfEndings(music, times);
    RepeatReader.checkBarlines(music);
    Length pickup = BarReader.sharedPickup(settings, BarReader.firstTime(times));
    BarCounter bars =
        BarReader.bars(
            times, endings, BarReader.sharedCadenzas(music), BarReader.partials(music), pickup);
    List<Staff> staves = new ArrayList<Staff>();
    for (int i = 0; i < settings.size(); i++) {
      StaffSetup staff = settings.get(i);
      Clef clef = staff.clef == null ? DEFAULT_CLEF : SymbolReader.clef(staff.clef);
      Key key = staff.key == null ? DEFAULT_KEY : staff.key.key;
      List<Event> events = events(music.get(i), bars, staff);
      InstrumentName name = HeaderReader.instrumentName(written.get(i).with());
      staves.add(new Staff(name, clef, key, BarReader.firstTime(times), pickup, events));
    }
    for (List<Item> items : music) {
      checkTemposBeforeRepeats(items);
    }
    numberMarks();
    numberSigns();
    return new Score(ctx.name.getText(), HeaderReader.header(ctx.header()), staves, pianos);
  }

  /** Tells every staff where the staves with a name are, as in \new Staff = "left" { ... } */
  private static void nameStaves(List<LunaParser.StaffContext> written, List<StaffSetup> settings) {
    Map<String, Integer> places = new HashMap<String, Integer>();
    for (int i = 0; i < written.size(); i++) {
      settings.get(i).index = i;
      settings.get(i).places = places;
      Token name = written.get(i).name;
      if (name == null) {
        continue;
      }
      Integer before = places.put(name.getText(), i);
      if (before != null) {
        throw CompileError.at(
            name,
            "the staff on line "
                + written.get(before).start.getLine()
                + " is "
                + name.getText()
                + " already: each needs a name of its own");
      }
    }
  }

  /** \clef bass \key d \major \time 7/4 \partial 4, in any order and each at most once */
  private static StaffSetup settings(LunaParser.StaffContext ctx) {
    StaffSetup settings = new StaffSetup();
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
        settings.key =
            new KeyMark(SymbolReader.key(setting.keySignature()), setting.keySignature());
      } else if (setting.timeSignature() != null) {
        settings.time = setting.timeSignature();
      } else if (setting.pickup() != null) {
        settings.pickup = setting.pickup();
      }
    }
    return settings;
  }

  /**
   * The events of these items, once everything about them is checked
   *
   * @param settings the \key and \clef before all of them, if any
   */
  private List<Event> events(List<Item> items, BarCounter bars, StaffSetup settings) {
    BarCheck.checkBars(items, bars, bars.start);
    items = BarCheck.withOneRestPerBar(items, bars, bars.start);
    checkTempos(items);
    StaffCheck.checkStaffChanges(items, settings.index, settings);
    StaffCheck.checkKeysAndClefs(items, settings);
    StaffCheck.checkOttavas(items);
    StaffCheck.checkTimeStyles(items);
    LineCheck.checkGraces(items);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    LineCheck.checkLines(items);
    LineCheck.checkBeams(items, bars, bars.start);
    LineCheck.checkHairpins(items);
    LineCheck.checkPedals(items, "\\sustainOn", "\\sustainOff");
    LineCheck.checkPedals(items, "\\sostenutoOn", "\\sostenutoOff");
    LineCheck.checkPedals(items, "\\unaCorda", "\\treCorde");
    List<Event> checked = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    int position = 0;
    Token lastMark = null;
    Token lastWords = null;
    // Since the last note or rest, or null
    Token lastSign = null;
    int staff = settings.index;
    // Where the staff goes on after several voices
    int staffAround = staff;
    HandDirection around = new HandDirection(false);
    HandDirection directions = around;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.clef != null) {
        changes.clef = SymbolReader.clef(item.clef);
      } else if (item.staffChange != null) {
        staff = StaffCheck.place(item.staffChange, settings);
        changes.staff = staff;
      } else if (item.time != null) {
        changes.time = SymbolReader.time(item.time);
      } else if (item.pickup != null && position > 0) {
        changes.partial = SymbolReader.written(item.pickup.length());
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = item.grace.grace;
        noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        directions = new HandDirection(true);
        int start = bars.start + position;
        for (List<Item> voice : item.wholeVoices) {
          checkOtherVoice(voice, bars, start);
        }
        for (List<Item> voice : item.otherVoices) {
          List<Event> events = otherVoice(voice, bars, start, staff, settings);
          changes.otherVoices.add(events);
          if (events.get(0).changes.grace != null) {
            noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
          }
        }
      } else if (item.isVoicesEdge) {
        directions = around;
        if (staff != staffAround) {
          staff = staffAround;
          changes.staff = staff;
        }
      } else if (item.repeatStart != null) {
        changes.repeatStarts++;
      } else if (item.repeatEnd != null && RepeatReader.endings(item.repeatEnd) == null) {
        checked.get(checked.size() - 1).changes.passes.add(RepeatReader.passes(item.repeatEnd));
      } else if (item.endingStart != null) {
        changes.ending = item.endingStart;
      } else if (item.isEndingEnd) {
        checked.get(checked.size() - 1).changes.endingEnds++;
      } else if (item.ottava != null) {
        // Of two in a row only the last one counts
        changes.ottava = SymbolReader.octaves(item.ottava);
      } else if (item.startsCadenza()) {
        changes.startsCadenza = true;
      } else if (item.endsCadenza()) {
        checked.get(checked.size() - 1).changes.endsCadenza = true;
      } else if (item.timeStyle != null) {
        // The same with these
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.lineBreak != null) {
        // checkBars has seen that there is music before it
        addLineBreak(item.lineBreak, checked);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(item.jumpSign, position, bars);
        checked.get(checked.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.startWords != null) {
        lastWords = item.startWords.start;
        checkOnlyWords(startWords, lastWords, position);
        changes.startWords = SymbolReader.words(item.startWords.words);
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, checked);
      } else if (item.breath != null) {
        addBreath(item.breath, checked);
      } else if (item.afterGrace != null) {
        checked.get(checked.size() - 1).changes.afterGrace = item.afterGrace;
      } else if (item.barline != null) {
        checked.get(checked.size() - 1).changes.barline = SymbolReader.barline(item.barline);
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.event != null) {
        directions.addTo(item.event, changes.sides);
        checked.add(item.event.withChanges(changes));
        changes = new ChangeGroup();
        lastSign = null;
        position += item.ticks();
      }
    }
    if (changes.mark != null) {
      throw CompileError.at(
          lastMark, "nothing is played at this \\mark: a note or rest must follow");
    }
    if (changes.startWords != null) {
      throw CompileError.at(
          lastWords,
          "nothing is played at this \\textMark: a note or rest must follow, or use \\textEndMark");
    }
    return checked;
  }

  /** Checks a voice next to the first one, from where it starts to where it ends */
  private static void checkOtherVoice(List<Item> items, BarCounter bars, int start) {
    BarCheck.checkBars(items, bars, start);
    items = BarCheck.withOneRestPerBar(items, bars, start);
    LineCheck.checkGraces(items);
    LineCheck.checkBeams(items, bars, start);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    LineCheck.checkLines(items);
    LineCheck.checkHairpins(items);
  }

  /**
   * The events of a voice next to the first one, or of a part of it, that starts at this position
   *
   * @param staff the staff where all voices start
   */
  private List<Event> otherVoice(
      List<Item> items, BarCounter bars, int start, int staff, StaffSetup settings) {
    items = BarCheck.withOneRestPerBar(items, bars, start);
    List<Event> events = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (staff != settings.index) {
      changes.staff = staff;
    }
    HandDirection directions = new HandDirection(true);
    // Since the last note or rest, or null
    Token lastMark = null;
    Token lastSign = null;
    int position = start - bars.start;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.startWords != null) {
        checkOnlyWords(startWords, item.startWords.start, position);
        changes.startWords = SymbolReader.words(item.startWords.words);
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, events);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(item.jumpSign, position, bars);
        events.get(events.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = item.grace.grace;
        noteGrace(position, lastMark, lastSign);
      } else if (item.staffChange != null) {
        changes.staff = StaffCheck.place(item.staffChange, settings);
      } else if (item.clef != null) {
        changes.clef = SymbolReader.clef(item.clef);
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.time != null) {
        changes.time = SymbolReader.time(item.time);
      } else if (item.ottava != null) {
        changes.ottava = SymbolReader.octaves(item.ottava);
      } else if (item.lineBreak != null) {
        addLineBreak(item.lineBreak, events);
      } else if (item.barline != null) {
        events.get(events.size() - 1).changes.barline = SymbolReader.barline(item.barline);
      } else if (item.breath != null) {
        addBreath(item.breath, events);
      } else if (item.afterGrace != null) {
        events.get(events.size() - 1).changes.afterGrace = item.afterGrace;
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.event != null) {
        directions.addTo(item.event, changes.sides);
        events.add(item.event.withChanges(changes));
        changes = new ChangeGroup();
        lastMark = null;
        lastSign = null;
        position += item.ticks();
      }
    }
    return events;
  }

  /**
   * Checks the \mark and the \segnoMark or \codaMark right before grace notes at this tick; each is
   * null when there is none
   */
  private void noteGrace(int position, Token mark, Token sign) {
    if (mark != null) {
      SharedMark shared = rehearsalMarks.get(position);
      shared.isBeforeGrace = true;
      checkMarkAndGrace(shared, mark);
    }
    if (sign != null) {
      SharedSign shared = jumpSigns.get(position);
      shared.isBeforeGrace = true;
      checkSignAndGrace(shared, sign);
    }
  }

  /** The \mark at this tick; one that is there already, in any staff, must be the same */
  private RehearsalMark sharedMark(LunaParser.RehearsalMarkContext ctx, int position) {
    RehearsalMark mark = rehearsalMark(ctx);
    SharedMark shared = rehearsalMarks.get(position);
    if (shared == null) {
      rehearsalMarks.put(position, new SharedMark(mark, ctx.start));
      return mark;
    }
    if (!shared.mark.isSame(mark)) {
      throw CompileError.at(
          ctx.start,
          "another \\mark is at the same time, on line "
              + shared.start.getLine()
              + ": all staves of a score share one");
    }
    shared.count++;
    checkMarkAndGrace(shared, ctx.start);
    return shared.mark;
  }

  /** In front of grace notes a \mark is a little earlier than one that is not */
  private static void checkMarkAndGrace(SharedMark shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  static RehearsalMark rehearsalMark(LunaParser.RehearsalMarkContext ctx) {
    if (ctx.words != null) {
      return new RehearsalMark(SymbolReader.words(ctx.words), 0);
    }
    if (ctx.number == null) {
      return new RehearsalMark(null, 0);
    }
    return new RehearsalMark(null, markNumber(ctx.number, ctx.start, "an A"));
  }

  /** The number after a \mark, \segnoMark or \codaMark; {@code first} says what its 1 is */
  private static int markNumber(Token number, Token mark, String first) {
    String text = number.getText();
    boolean isTooLong = text.length() > String.valueOf(MAX_MARK).length();
    if (isTooLong || Integer.parseInt(text) < 1 || Integer.parseInt(text) > MAX_MARK) {
      throw CompileError.at(
          number,
          "a " + mark.getText() + " needs a number from 1, which is " + first + ", to " + MAX_MARK);
    }
    return Integer.parseInt(text);
  }

  /** A sign is over the barline after some bar */
  private static void checkSignPlace(
      LunaParser.JumpSignContext ctx, int position, BarCounter bars) {
    String name = ctx.kind.getText();
    if (position == 0) {
      throw CompileError.at(
          ctx.start, "a " + name + " comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          ctx.start,
          "a "
              + name
              + " must be at the end of a bar: this one comes "
              + BarCheck.fraction(intoBar, time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** The sign at this tick; one that is there already, in any staff, must be the same */
  private JumpSign sharedSign(LunaParser.JumpSignContext ctx, int position) {
    String kind = ctx.kind.getType() == LunaLexer.SEGNO ? "Segno" : "Coda";
    int number = ctx.number == null ? 0 : markNumber(ctx.number, ctx.kind, "the first one");
    JumpSign sign = new JumpSign(kind, number);
    SharedSign shared = jumpSigns.get(position);
    if (shared == null) {
      jumpSigns.put(position, new SharedSign(sign, ctx.start));
      return sign;
    }
    if (!shared.sign.isSame(sign)) {
      throw CompileError.at(
          ctx.start,
          "another "
              + shared.start.getText()
              + " is at the same time, on line "
              + shared.start.getLine()
              + ": there is only one sign at a time");
    }
    shared.count++;
    checkSignAndGrace(shared, ctx.start);
    return shared.sign;
  }

  private static void checkSignAndGrace(SharedSign shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  /**
   * Something that all staves share is there twice, and only one of the two is before grace notes
   */
  private static CompileError onlyOnce(Token start) {
    return CompileError.at(
        start,
        "there is another "
            + start.getText()
            + " here, and grace notes come after one of them: write it only once, in one staff");
  }

  /** The words of a \textEndMark belong to the last one of these events */
  private void addEndWords(LunaParser.EndWordsContext ctx, int position, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          ctx.start, "a \\textEndMark comes after a note or rest, not at the start");
    }
    checkOnlyWords(endWords, ctx.start, position);
    events.get(events.size() - 1).changes.endWords = SymbolReader.words(ctx.words);
  }

  /** Adds this \textMark or \textEndMark to those of its kind: there is only one at a time */
  private static void checkOnlyWords(Map<Integer, Token> all, Token start, int position) {
    Token other = all.get(position);
    if (other != null) {
      throw CompileError.at(
          start,
          "another "
              + start.getText()
              + " is at the same time, on line "
              + other.getLine()
              + ": write all words in one of them");
    }
    all.put(position, start);
  }

  /** Gives every \segnoMark \default the number after the segno before it, and codas the same */
  private void numberSigns() {
    int lastSegno = 0;
    int lastCoda = 0;
    for (SharedSign shared : jumpSigns.values()) {
      JumpSign sign = shared.sign;
      boolean isSegno = sign.kind.equals("Segno");
      if (sign.number == 0) {
        sign.number = (isSegno ? lastSegno : lastCoda) + 1;
      }
      if (isSegno) {
        lastSegno = sign.number;
      } else {
        lastCoda = sign.number;
      }
    }
  }

  /** Gives every \mark \default the number after the one before it, in whichever staff that is */
  private void numberMarks() {
    int last = 0;
    for (SharedMark shared : rehearsalMarks.values()) {
      RehearsalMark mark = shared.mark;
      if (mark.words != null) {
        continue;
      }
      if (mark.number == 0) {
        mark.number = last + 1;
      }
      last = mark.number;
    }
  }

  /** A \breathe or \caesura belongs to the last one of these events */
  private static void addBreath(Token breath, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          breath, "a " + breath.getText() + " comes after a note or rest, not at the start");
    }
    ChangeGroup last = events.get(events.size() - 1).changes;
    if (last.breath != null) {
      String before = last.breath.equals("Comma") ? "\\breathe" : "\\caesura";
      throw CompileError.at(breath, "there is a " + before + " here already: one is enough");
    }
    last.breath = breath.getType() == LunaLexer.BREATHE ? "Comma" : "Caesura";
  }

  /**
   * A \tempo right before a \repeat volta is over the repeat sign, so it could be meant for the
   * first pass or for all of them; when the tempo changes during the repeat it must say which
   */
  private void checkTemposBeforeRepeats(List<Item> items) {
    List<Volta> voltas = RepeatReader.voltas(items);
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
        // Words alone change nothing that every pass would have to start with
        boolean hasSpeed = before != null && before.tempo.beat != null;
        if (hasSpeed && hasTempoBetween(volta.start, volta.lastPart())) {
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
      if (tick > start && tick < end && tempos.get(tick).tempo.beat != null) {
        return true;
      }
    }
    return false;
  }

  /**
   * There is only one tempo at a time, also in the staves before this one, and every \tempo needs a
   * note or rest after it
   */
  private void checkTempos(List<Item> items) {
    addTempos(items, 0);
    int position = 0;
    TempoMark last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTempos(voice, position);
      }
      position += item.ticks();
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(
          last.start, "nothing is played at this \\tempo: a note or rest must follow");
    }
  }

  /** Adds each \tempo of these items, the first of which starts at this position */
  private void addTempos(List<Item> items, int position) {
    for (Item item : items) {
      position += item.ticks();
      if (item.tempo == null) {
        continue;
      }
      TempoMark other = tempos.get(position);
      if (other != null && !other.tempo.isSame(item.tempo.tempo)) {
        throw CompileError.at(
            item.tempo.start,
            "another \\tempo starts at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      tempos.put(position, item.tempo);
    }
  }

  /** At the end of the last of these events */
  private static void addLineBreak(Token lineBreak, List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    changes.hasLineBreak = true;
    if (lineBreak.getType() == LunaParser.PAGE_BREAK) {
      changes.hasPageBreak = true;
    }
  }
}
