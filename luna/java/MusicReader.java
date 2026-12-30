package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;
import luna.Music.Event;
import luna.Sheet.Block;
import luna.Sheet.ChordLine;
import luna.Sheet.Clef;
import luna.Sheet.InstrumentName;
import luna.Sheet.Key;
import luna.Sheet.PianoStaff;
import luna.Sheet.Score;
import luna.Sheet.Staff;
import luna.Sheet.Time;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Reads music from the parse tree and checks it, without writing any Rust: notes, rests and
 * settings become Music values, and every error is reported here
 *
 * <p>The comments in luna/g4 show each piece of the syntax, and the Luna tests in test_silver what
 * it means
 */
public class MusicReader {
  /** The highest number that a \mark, \segnoMark or \codaMark may have */
  static final int MAX_MARK = 999;

  /** In whole notes, with everything that is repeated; the ticks of more would not fit in an int */
  private static final int MAX_WHOLES = 20000;

  /** Defaults for a staff that does not say otherwise */
  private static final Clef DEFAULT_CLEF = new Clef("TREBLE", 0, "Plain");

  /** The same for a drum staff */
  private static final Clef DRUM_CLEF = new Clef("PERCUSSION", 0, "Plain");

  private static final Key DEFAULT_KEY = new Key("C", "Natural", "Major");

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** Every \mark so far by the tick it is at, in order, as all staves count them together */
  final TreeMap<Integer, SharedMark> rehearsalMarks = new TreeMap<Integer, SharedMark>();

  final TreeMap<Integer, SharedSign> jumpSigns = new TreeMap<Integer, SharedSign>();

  /** Every \textMark so far by the tick it is at */
  final Map<Integer, Token> startWords = new HashMap<Integer, Token>();

  final Map<Integer, Token> endWords = new HashMap<Integer, Token>();

  /** The words of every \jump, by how many ticks after the start of the music it is */
  final Map<Integer, Token> jumps = new HashMap<Integer, Token>();

  /** Where each staff has a \fine, in the order the staves are read */
  final List<TreeMap<Integer, Token>> finesOfStaves = new ArrayList<TreeMap<Integer, Token>>();

  private final ItemReader reader;
  final SharedReader sharedReader = new SharedReader(this);
  final EventReader eventReader = new EventReader(this);

  public MusicReader(Map<String, LunaParser.MusicContext> music) {
    this.reader = new ItemReader(music);
  }

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    List<Item> items = reader.items(ctx.event());
    checkTotal(items, ctx.name);
    StaffSetup settings = new StaffSetup();
    // It may be for a piano, as the staves with it say later
    settings.isInPiano = true;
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
    List<Event> events = eventReader.events(items, bars, settings);
    List<Token> starts = new ArrayList<Token>();
    starts.add(null);
    List<List<Event>> notes = new ArrayList<List<Event>>();
    notes.add(events);
    BeamReader.addRules(music, starts, notes);
    sharedReader.checkTemposBeforeRepeats(items);
    sharedReader.numberMarks();
    sharedReader.numberSigns();
    return new Block(ctx.name.getText(), events);
  }

  /** Its ticks are counted in an int, here and when it is played */
  static void checkTotal(List<Item> items, Token start) {
    checkTotal(items, 1, start);
  }

  /** The same when they are played this many times */
  static void checkTotal(List<Item> items, int times, Token start) {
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
      if (played * times > (long) MAX_WHOLES * SymbolReader.TICKS_PER_WHOLE) {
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
    StaffReader parts = new StaffReader();
    parts.read(ctx.scorePart());
    parts.checkChords();
    parts.placeLyrics();
    parts.checkHasNotes();
    List<LunaParser.StaffContext> written = parts.staves;
    List<StaffSetup> settings = new ArrayList<StaffSetup>();
    for (LunaParser.StaffContext staff : written) {
      settings.add(settings(staff));
    }
    nameStaves(written, settings);
    for (PianoStaff piano : parts.pianos) {
      for (StaffSetup staff : settings.subList(piano.first, piano.last + 1)) {
        staff.isInPiano = true;
      }
    }
    VoiceReader.checkNames(written);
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
    List<List<Item>> chordItems = new ArrayList<List<Item>>();
    for (LunaParser.ChordNamesContext line : parts.chordNames) {
      List<Item> items = reader.chordNames(line);
      checkTotal(items, line.start);
      chordItems.add(items);
    }
    RepeatReader.checkSameRepeats(music, written);
    RepeatReader.checkTimesOfEndings(music, times);
    RepeatReader.checkBarlines(music);
    Length pickup = BarReader.sharedPickup(settings, BarReader.firstTime(times));
    BarCounter bars =
        BarReader.bars(
            times, endings, BarReader.sharedCadenzas(music), BarReader.partials(music), pickup);
    List<Staff> staves = new ArrayList<Staff>();
    for (int i = 0; i < settings.size(); i++) {
      StaffSetup staff = settings.get(i);
      Clef clef = staff.isForDrums ? DRUM_CLEF : DEFAULT_CLEF;
      // One that cannot be seen moves no rest either, as in a'4\rest
      if (staff.clef != null && !staff.isRhythmic) {
        clef = SymbolReader.clef(staff.clef);
      }
      Key key = staff.key == null ? DEFAULT_KEY : staff.key.key;
      List<Event> events = eventReader.events(music.get(i), bars, staff);
      List<LyricsLine> lyrics = parts.lyrics(i);
      LyricsReader.add(written.get(i), lyrics, events, bars);
      InstrumentName name = HeaderReader.instrumentName(written.get(i).with());
      String kind = StaffReader.kind(written.get(i));
      String whenEmpty = parts.whenEmpty(i);
      String instrument = parts.instrument(i);
      Time time = BarReader.firstTime(times);
      int versesOver = LyricsReader.countOver(lyrics);
      staves.add(
          new Staff(
              name, kind, whenEmpty, instrument, clef, key, time, pickup, versesOver, events));
    }
    NameReader.addChanges(music, staves, parts);
    List<Token> starts = new ArrayList<Token>();
    List<List<Event>> notes = new ArrayList<List<Event>>();
    for (int i = 0; i < staves.size(); i++) {
      LunaParser.TimeSignatureContext time = settings.get(i).time;
      starts.add(time == null ? null : time.start);
      notes.add(staves.get(i).events);
    }
    BeamReader.addRules(music, starts, notes);
    for (List<Item> items : music) {
      sharedReader.checkTemposBeforeRepeats(items);
    }
    sharedReader.checkSameFines();
    sharedReader.numberMarks();
    sharedReader.numberSigns();
    List<ChordLine> chordLines = new ArrayList<ChordLine>();
    int staffTicks = 0;
    for (List<Item> items : music) {
      staffTicks = Math.max(staffTicks, Item.ticks(items));
    }
    for (int i = 0; i < parts.chordNames.size(); i++) {
      boolean isUnder = parts.isUnder(i);
      int staff = isUnder ? staves.size() - 1 : parts.stavesOfChords.get(i);
      List<Item> items = chordItems.get(i);
      List<Event> nearest = staves.get(staff).events;
      List<Event> chords =
          ChordReader.events(parts.chordNames.get(i), items, bars, staffTicks, nearest);
      chordLines.add(new ChordLine(staff, isUnder, chords));
    }
    return new Score(
        ctx.name.getText(),
        HeaderReader.header(ctx.header()),
        staves,
        parts.pianos,
        parts.groups,
        chordLines);
  }

  /** Tells every staff where the staves with a name are, as in \new Staff = "left" { ... } */
  private static void nameStaves(List<LunaParser.StaffContext> written, List<StaffSetup> settings) {
    Map<String, Integer> places = new HashMap<String, Integer>();
    Set<String> withoutPitches = new HashSet<String>();
    for (int i = 0; i < written.size(); i++) {
      settings.get(i).index = i;
      settings.get(i).places = places;
      settings.get(i).stavesWithoutPitches = withoutPitches;
      Token name = written.get(i).name;
      if (name == null) {
        continue;
      }
      StaffSetup staff = settings.get(i);
      if (staff.isForDrums || staff.isRhythmic || staff.isDynamics) {
        withoutPitches.add(name.getText());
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
    settings.isForDrums = StaffReader.isForDrums(ctx);
    settings.isRhythmic = StaffReader.isRhythmic(ctx);
    settings.isDynamics = StaffReader.isDynamics(ctx);
    // Also where no drum asks for it
    StaffOption.drumStyle(ctx);
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      LunaParser.SettingContext setting = start.setting();
      if (setting == null) {
        continue;
      }
      String what = setting.start.getText();
      if (settings.isDynamics) {
        throw CompileError.at(
            setting,
            "a \\new Dynamics cannot have a " + what + ": write it in the music of a staff");
      }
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
}
