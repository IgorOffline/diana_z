package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.TreeMap;
import luna.FigureLine.FigureStack;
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
 * <p>The comments in luna/g4 show each piece of the syntax, and the Luna tests in the silver
 * projects what it means
 */
public class MusicReader {
  /** The highest number that a \mark, \segnoMark or \codaMark may have */
  static final int MAX_MARK = 999;

  /** In whole notes, with everything that is repeated; the ticks of more would not fit in an int */
  private static final int MAX_WHOLES = 20000;

  /** Defaults for a staff that does not say otherwise */
  private static final Clef DEFAULT_CLEF =
      new Clef.Builder().name("TREBLE").octaves(0).number("Plain").build();

  /** The same for a drum staff */
  private static final Clef DRUM_CLEF =
      new Clef.Builder().name("PERCUSSION").octaves(0).number("Plain").build();

  private static final Clef TAB_CLEF =
      new Clef.Builder().name("TAB").octaves(0).number("Plain").build();

  private static final Key DEFAULT_KEY =
      new Key.Builder().letter("C").accidental("Natural").mode("Major").build();

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** Every \mark so far by the tick it is at, in order, as all staves count them together */
  final TreeMap<Integer, SharedMark> rehearsalMarks = new TreeMap<Integer, SharedMark>();

  /** Every \mark that nothing is played at in its voice, by the tick it is at */
  final TreeMap<Integer, Token> endMarks = new TreeMap<Integer, Token>();

  int musicEnd = 0;

  final MarkLook markLook = new MarkLook();

  final OttavaPadding ottavaPadding = new OttavaPadding();

  final PedalStyle pedalStyle = new PedalStyle();

  private final NoteSpacing spacing = new NoteSpacing();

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

  public MusicReader(MusicTable music) {
    this.reader = new ItemReader(music);
  }

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    List<Item> items = reader.items(ctx.event());
    reader.emptyChord.checkEnd();
    checkTotal(items, ctx.name);
    StaffSetup settings = new StaffSetup();
    // It may be for a piano, as the staves with it say later
    settings.isInPiano = true;
    settings.isInOnlyPiano = true;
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
    Optional<Length> pickup = BarReader.sharedPickup(all);
    BarCounter bars =
        BarReader.bars(
            times,
            endings,
            BarReader.sharedCadenzas(music),
            BarReader.partials(music, times),
            pickup);
    List<Event> events = eventReader.events(items, bars, settings);
    List<Optional<Token>> starts = new ArrayList<Optional<Token>>();
    starts.add(Optional.<Token>empty());
    List<List<Event>> notes = new ArrayList<List<Event>>();
    notes.add(events);
    BeamReader.addRules(music, starts, notes);
    sharedReader.checkTemposBeforeRepeats(items);
    sharedReader.numberMarks(bars);
    ottavaPadding.addToBrackets();
    pedalStyle.addToEvents();
    sharedReader.numberSigns();
    spacing.checkNone();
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
      if (item.repeatStart.isPresent()) {
        before.add(played);
        played = 0;
      } else if (item.repeatEnd.isPresent()) {
        played =
            before.remove(before.size() - 1) + played * RepeatReader.passes(item.repeatEnd.get());
      }
      if (played * times > (long) MAX_WHOLES * SymbolReader.TICKS_PER_WHOLE) {
        throw CompileError.at(
            start,
            "this music is too long: it may last " + MAX_WHOLES + " whole notes, with repeats");
      }
    }
  }

  /**
   * A barline at the same time as the staves, which is at the start of the music and not drawn:
   * only a plain one may be there
   */
  private static void checkLastBarline(LunaParser.BarlineContext barline) {
    boolean isPlain = barline.stop.getText().matches("\"(\\|\\||\\|\\.?)\"");
    if (!isPlain) {
      throw CompileError.at(
          barline,
          "this barline is at the start of the music, as the staves before it are: write it inside"
              + " a staff, after the last note there");
    }
  }

  /**
   * score name << \new Staff { ... } ... >>: every \time and the pickup are looked for in all of
   * the staves first, as they hold for the staves before them too
   */
  public Score score(LunaParser.ScoreContext ctx) {
    StaffReader parts = new StaffReader(reader.staffPartReader);
    parts.read(ctx.scorePart());
    parts.addSettings(ctx.scoreSetting(), Optional.of(ctx.scorePart(0)));
    if (Tree.has(ctx.barline())) {
      checkLastBarline(ctx.barline());
    }
    parts.checkChords();
    parts.checkFigures();
    parts.placeLyrics();
    parts.placePassingStaves();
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
        staff.pianoStyle = Optional.ofNullable(parts.pianoStyles.get(piano.first));
        staff.isInOnlyPiano = piano.first == 0 && piano.last == settings.size() - 1;
      }
    }
    VoiceReader.checkNames(written, parts.sungVoices());
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    Optional<LunaParser.TimeSignatureContext> shared = BarReader.sharedTime(settings);
    if (shared.isPresent()) {
      times.put(0, shared.get());
    }
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    Map<LunaParser.StaffContext, PassingStaff> passing =
        new HashMap<LunaParser.StaffContext, PassingStaff>();
    parts.start.addTo(settings, reader);
    List<List<Item>> all = staffItems(written, parts.relatives, passing);
    parts.start.addTo(written, all);
    SharedRepeat.addTo(all, written);
    List<List<Item>> music = new ArrayList<List<Item>>();
    for (int i = 0; i < written.size(); i++) {
      List<Item> items = all.get(i);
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
    RepeatReader.checkTimesOfEndings(lasting(music, written), times);
    RepeatReader.checkBarlines(music);
    Optional<Length> pickup = BarReader.sharedPickup(settings);
    BarCounter bars =
        BarReader.bars(
            times,
            endings,
            BarReader.sharedCadenzas(music),
            BarReader.partials(music, times),
            pickup);
    List<Staff> staves = new ArrayList<Staff>();
    for (int i = 0; i < settings.size(); i++) {
      StaffSetup staff = settings.get(i);
      Clef clef = staff.isForDrums ? DRUM_CLEF : DEFAULT_CLEF;
      // One that cannot be seen moves no rest either, as in a'4\rest
      if (staff.tuning.isPresent()) {
        clef = TAB_CLEF;
      } else if (staff.clef.isPresent() && !staff.isRhythmic) {
        clef = SymbolReader.clef(staff.clef.get());
      }
      Key key = !staff.key.isPresent() ? DEFAULT_KEY : staff.key.get().key;
      List<Event> events = eventReader.events(music.get(i), bars, staff);
      Optional<PassingStaff> part = Optional.ofNullable(passing.get(written.get(i)));
      InstrumentName name =
          part.isPresent()
              ? new InstrumentName()
              : HeaderReader.instrumentName(Optional.ofNullable(written.get(i).with()));
      Optional<Integer> startsAt =
          part.isPresent() ? Optional.of(part.get().startsAt) : Optional.<Integer>empty();
      String kind = StaffReader.kind(written.get(i), staff.isFullTab);
      String whenEmpty = parts.whenEmpty(i);
      String instrument = parts.instrument(i);
      Time time = BarReader.firstTime(times);
      int versesOver = LyricsReader.countOver(parts.lyrics(i));
      staves.add(
          new Staff.Builder()
              .name(name)
              .kind(kind)
              .whenEmpty(whenEmpty)
              .instrument(instrument)
              .clef(clef)
              .key(key)
              .time(time)
              .pickup(pickup)
              .versesOver(versesOver)
              .startsAt(startsAt)
              .size(staff.size)
              .events(events)
              .build());
    }
    addLyrics(written, staves, parts, bars);
    NameReader.addChanges(music, staves, parts);
    List<Optional<Token>> starts = new ArrayList<Optional<Token>>();
    List<List<Event>> notes = new ArrayList<List<Event>>();
    for (int i = 0; i < staves.size(); i++) {
      Optional<LunaParser.TimeSignatureContext> time = settings.get(i).time;
      starts.add(time.isPresent() ? Optional.of(time.get().start) : Optional.<Token>empty());
      notes.add(staves.get(i).events);
    }
    BeamReader.addRules(music, starts, notes);
    ArpeggioReader.join(music, settings, notes);
    for (List<Item> items : music) {
      sharedReader.checkTemposBeforeRepeats(items);
    }
    sharedReader.checkSameFines();
    sharedReader.numberMarks(bars);
    ottavaPadding.addToBrackets();
    pedalStyle.addToEvents();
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
      parts.start.chords.addTo(chords);
      chordLines.add(new ChordLine(staff, isUnder, chords));
    }
    List<Volta> repeats = new ArrayList<Volta>();
    for (List<Item> items : music) {
      repeats.addAll(RepeatReader.voltas(items));
    }
    List<FigureLine> figureLines = new ArrayList<FigureLine>();
    for (int i = 0; i < parts.figuredBasses.size(); i++) {
      int stavesBefore = parts.stavesBeforeFigures.get(i);
      boolean isUnder = stavesBefore > 0;
      List<FigureStack> stacks =
          reader.figureReader.stacks(parts.figuredBasses.get(i), bars, staffTicks, repeats);
      figureLines.add(new FigureLine(isUnder ? stavesBefore - 1 : 0, isUnder, stacks));
    }
    return new Score(
        ctx.name.getText(),
        HeaderReader.header(ctx.header()),
        staves,
        parts.pianos,
        parts.groups,
        chordLines,
        figureLines,
        GroupDistance.ofStaves(parts.pianos, parts.groups, staves.size()),
        parts.lyricsPlaces(),
        spacing);
  }

  /** In this staff, one for the score's marks, spacing, or brackets of octaves and pedals */
  void addLook(Token change, int position, StaffSetup staff) {
    if (NoteSpacing.has(change)) {
      spacing.add(change, position);
    } else if (OttavaPadding.is(change)) {
      ottavaPadding.add(change, position, staff);
    } else if (PedalStyle.is(change)) {
      pedalStyle.add(change, position, staff);
    } else {
      markLook.add(change, position);
    }
  }

  private void addLyrics(
      List<LunaParser.StaffContext> written,
      List<Staff> staves,
      StaffReader parts,
      BarCounter bars) {
    List<List<Event>> all = new ArrayList<List<Event>>();
    List<Boolean> severalVoices = new ArrayList<Boolean>();
    for (int i = 0; i < staves.size(); i++) {
      all.add(staves.get(i).events);
      severalVoices.add(reader.staffPartReader.voices(written.get(i)).size() > 1);
    }
    for (int i = 0; i < staves.size(); i++) {
      for (LyricsLine line : parts.lyrics(i)) {
        if (line.nullVoice.isPresent()) {
          List<Item> items = reader.items(line.nullVoice.get());
          checkTotal(items, line.nullVoice.get().start);
          line.nullEvents = eventReader.events(items, bars, new StaffSetup());
          continue;
        }
        LunaParser.StaffContext staff = written.get(line.staffOfSinger);
        reader.passingVoiceReader.findPlace(line, reader.staffPartReader.voices(staff));
      }
    }
    for (int i = 0; i < staves.size(); i++) {
      LyricsReader.add(written.get(i), i, parts.lyrics(i), all, severalVoices, bars);
    }
  }

  /**
   * The music of each staff; that of one for a part of the music is found in that of another one
   */
  private List<List<Item>> staffItems(
      List<LunaParser.StaffContext> written,
      Map<LunaParser.StaffContext, LunaParser.RelativeStavesContext> relatives,
      Map<LunaParser.StaffContext, PassingStaff> passing) {
    // The last note so far in each \relative around staves
    Map<LunaParser.RelativeStavesContext, Integer> last =
        new HashMap<LunaParser.RelativeStavesContext, Integer>();
    Map<LunaParser.StaffContext, List<Item>> found =
        new HashMap<LunaParser.StaffContext, List<Item>>();
    for (LunaParser.StaffContext staff : written) {
      if (!PassingStaff.isOne(staff)) {
        List<Item> items = items(staff, relatives, last);
        found.put(staff, items);
        PassingStaff.addAll(items, passing);
      }
    }
    List<List<Item>> music = new ArrayList<List<Item>>();
    for (LunaParser.StaffContext staff : written) {
      music.add(found.containsKey(staff) ? found.get(staff) : passing.get(staff).items);
    }
    return music;
  }

  private List<Item> items(
      LunaParser.StaffContext staff,
      Map<LunaParser.StaffContext, LunaParser.RelativeStavesContext> relatives,
      Map<LunaParser.RelativeStavesContext, Integer> last) {
    if (!relatives.containsKey(staff)) {
      return reader.items(staff);
    }
    LunaParser.RelativeStavesContext relative = relatives.get(staff);
    List<Item> items =
        reader.octaveReader.relativeItems(staff, relative, Optional.ofNullable(last.get(relative)));
    last.put(relative, reader.previous.get());
    reader.previous = Optional.empty();
    return items;
  }

  /** The music of the staves that are there from start to end */
  private static List<List<Item>> lasting(
      List<List<Item>> music, List<LunaParser.StaffContext> written) {
    List<List<Item>> lasting = new ArrayList<List<Item>>();
    for (int i = 0; i < written.size(); i++) {
      if (!PassingStaff.isOne(written.get(i))) {
        lasting.add(music.get(i));
      }
    }
    return lasting;
  }

  /** Tells every staff where the staves with a name are, as in \new Staff = "left" { ... } */
  private static void nameStaves(List<LunaParser.StaffContext> written, List<StaffSetup> settings) {
    Map<String, Integer> places = new HashMap<String, Integer>();
    Set<String> withoutPitches = new HashSet<String>();
    for (int i = 0; i < written.size(); i++) {
      settings.get(i).index = i;
      settings.get(i).places = places;
      settings.get(i).stavesWithoutPitches = withoutPitches;
      if (!Tree.has(written.get(i).name)) {
        continue;
      }
      Token name = written.get(i).name;
      StaffSetup staff = settings.get(i);
      boolean isTab = staff.tuning.isPresent();
      if (staff.isForDrums || staff.isRhythmic || staff.isDynamics || isTab) {
        withoutPitches.add(name.getText());
      }
      Optional<Integer> before = Optional.ofNullable(places.put(name.getText(), i));
      if (before.isPresent()) {
        throw CompileError.at(
            name,
            "the staff on line "
                + written.get(before.get()).start.getLine()
                + " is "
                + name.getText()
                + " already: each needs a name of its own");
      }
    }
  }

  /** \clef bass \key d \major \time 7/4 \partial 4, in any order and each at most once */
  private static StaffSetup settings(LunaParser.StaffContext ctx) {
    StaffSetup settings = new StaffSetup();
    settings.size = PassingStaff.isOne(ctx) ? StaffSize.of(Optional.ofNullable(ctx.with())) : 0;
    settings.isForDrums = StaffReader.isForDrums(ctx);
    settings.isRhythmic = StaffReader.isRhythmic(ctx);
    settings.isDynamics = StaffReader.isDynamics(ctx);
    TabOption.addTo(settings, ctx);
    // Also where no drum asks for it
    StaffOption.drumStyle(ctx);
    settings.fingers = StaffOption.fingers(ctx);
    settings.switches = StaffOption.switches(ctx);
    settings.looks = StaffOption.looks(ctx);
    ArpeggioReader.addTo(settings, Optional.ofNullable(ctx.with()));
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      if (!Tree.has(start.setting())) {
        continue;
      }
      LunaParser.SettingContext setting = start.setting();
      String what = setting.start.getText();
      if (settings.isDynamics && Tree.has(setting.keySignature())) {
        // As StaffCheck.java says
        continue;
      }
      boolean isForAll = Tree.has(setting.timeSignature()) || Tree.has(setting.pickup());
      if (settings.isDynamics && !isForAll) {
        throw CompileError.at(
            setting,
            "a \\new Dynamics cannot have a " + what + ": write it in the music of a staff");
      }
      // Of several clefs the last one counts
      if (given.containsKey(what) && !Tree.has(setting.clef())) {
        throw CompileError.at(
            setting, what + " given twice in one staff, first on line " + given.get(what));
      }
      given.put(what, setting.start.getLine());
      if (Tree.has(setting.clef())) {
        settings.clef = Optional.ofNullable(setting.clef());
      } else if (Tree.has(setting.keySignature())) {
        settings.key =
            Optional.of(
                new KeyMark(SymbolReader.key(setting.keySignature()), setting.keySignature()));
      } else if (Tree.has(setting.timeSignature())) {
        settings.time = Optional.ofNullable(setting.timeSignature());
      } else if (Tree.has(setting.pickup())) {
        settings.pickup = Optional.ofNullable(setting.pickup());
      }
    }
    return settings;
  }
}
