package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;
import luna.Music.Block;
import luna.Music.ChangeGroup;
import luna.Music.ChordLine;
import luna.Music.Clef;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.InstrumentName;
import luna.Music.JumpSign;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.PianoStaff;
import luna.Music.RehearsalMark;
import luna.Music.Score;
import luna.Music.Staff;
import luna.Music.TextPart;
import luna.Music.Time;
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
  private static final int MAX_MARK = 999;

  /** In whole notes, with everything that is repeated; the ticks of more would not fit in an int */
  private static final int MAX_WHOLES = 20000;

  /** Defaults for a staff that does not say otherwise */
  private static final Clef DEFAULT_CLEF = new Clef("TREBLE", 0, "Plain");

  /** The same for a drum staff */
  private static final Clef DRUM_CLEF = new Clef("PERCUSSION", 0, "Plain");

  private static final Key DEFAULT_KEY = new Key("C", "Natural", "Major");

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  private final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** Every \mark so far by the tick it is at, in order, as all staves count them together */
  private final TreeMap<Integer, SharedMark> rehearsalMarks = new TreeMap<Integer, SharedMark>();

  private final TreeMap<Integer, SharedSign> jumpSigns = new TreeMap<Integer, SharedSign>();

  /** Every \textMark so far by the tick it is at */
  private final Map<Integer, Token> startWords = new HashMap<Integer, Token>();

  private final Map<Integer, Token> endWords = new HashMap<Integer, Token>();

  /** The words of every \jump, by how many ticks after the start of the music it is */
  private final Map<Integer, Token> jumps = new HashMap<Integer, Token>();

  /** Where each staff has a \fine, in the order the staves are read */
  private final List<TreeMap<Integer, Token>> finesOfStaves =
      new ArrayList<TreeMap<Integer, Token>>();

  private final ItemReader reader;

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
    List<Event> events = events(items, bars, settings);
    List<Token> starts = new ArrayList<Token>();
    starts.add(null);
    List<List<Event>> notes = new ArrayList<List<Event>>();
    notes.add(events);
    BeamReader.addRules(music, starts, notes);
    checkTemposBeforeRepeats(items);
    numberMarks();
    numberSigns();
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
      List<Event> events = events(music.get(i), bars, staff);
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
      checkTemposBeforeRepeats(items);
    }
    checkSameFines();
    numberMarks();
    numberSigns();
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

  /**
   * The events of these items, once everything about them is checked
   *
   * @param settings the \key and \clef before all of them, if any
   */
  private List<Event> events(List<Item> items, BarCounter bars, StaffSetup settings) {
    BarCheck.checkBars(items, bars, bars.start);
    items = BarCheck.withBars(items, bars, bars.start);
    checkTempos(items);
    if (settings.isForDrums) {
      StaffCheck.checkDrumStaff(items, settings);
    }
    if (settings.isRhythmic) {
      StaffCheck.checkRhythmicStaff(items);
    }
    if (settings.isDynamics) {
      StaffCheck.checkDynamics(items);
    }
    StaffCheck.checkStaffChanges(items, settings.index, settings);
    StaffCheck.checkKeysAndClefs(items, settings);
    StaffCheck.checkOttavas(items);
    StaffCheck.checkStyles(items);
    StaffCheck.checkSounds(items, false);
    StaffCheck.checkSounds(items, true);
    LineCheck.checkGraces(items);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    LineCheck.checkLines(items);
    LineCheck.checkBeams(items, bars, bars.start);
    LineCheck.checkHairpins(items);
    LineCheck.checkMelismas(items);
    LineCheck.checkPedals(items, "\\sustainOn", "\\sustainOff");
    LineCheck.checkPedals(items, "\\sostenutoOn", "\\sostenutoOff");
    LineCheck.checkPedals(items, "\\unaCorda", "\\treCorde");
    List<Event> checked = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    int position = 0;
    Token lastMark = null;
    Token lastWords = null;
    Token lastSign = null;
    // The \fine that the music ends at, after which nothing may be played, and why
    Token endsAt = null;
    String whyEnds = null;
    Token lastFine = null;
    TreeMap<Integer, Token> fines = new TreeMap<Integer, Token>();
    if (!settings.isDynamics) {
      finesOfStaves.add(fines);
    }
    int staff = settings.index;
    boolean isInVoices = false;
    // Where the staff goes on after several voices
    int staffAround = staff;
    HandDirection around = new HandDirection(false);
    HandDirection directions = around;
    // The repeats with signs that are open here, where each one starts, and how many endings each
    // of them has had
    List<LunaParser.RepeatContext> openRepeats = new ArrayList<LunaParser.RepeatContext>();
    List<Integer> repeatPositions = new ArrayList<Integer>();
    List<Integer> endingCounts = new ArrayList<Integer>();
    Ending ending = null;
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
        changes.grace = directions.withLook(item.grace.grace);
        noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        directions = item.isSameVoice ? around.inVoices() : new HandDirection(true);
        around.endOnce();
        isInVoices = !item.isSameVoice;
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
        isInVoices = false;
        if (item.isSameVoice) {
          around = directions.afterVoices();
        }
        directions = around;
        if (staff != staffAround && !item.isSameVoice) {
          staff = staffAround;
          changes.staff = staff;
        }
      } else if (item.repeatStart != null) {
        changes.repeatStarts++;
        openRepeats.add(item.repeatStart);
        repeatPositions.add(position);
        endingCounts.add(0);
        if (RepeatReader.isSegno(item.repeatStart)) {
          changes.bySegno = true;
          if (position > 0) {
            lastSign = item.repeatStart.kind;
            checkSegnoPlace(lastSign, "a \\repeat segno", position, bars);
            checked.get(checked.size() - 1).changes.sign =
                sharedSign("Segno", 0, lastSign, position);
          }
        }
      } else if (item.repeatEnd != null) {
        LunaParser.RepeatContext repeat = openRepeats.remove(openRepeats.size() - 1);
        boolean isAtStart = repeatPositions.remove(repeatPositions.size() - 1) == 0;
        int endingCount = endingCounts.remove(endingCounts.size() - 1);
        Event last = checked.get(checked.size() - 1);
        if (endingCount == 0) {
          last.changes.passes.add(RepeatReader.passes(repeat));
        }
        if (RepeatReader.isSegno(repeat)) {
          last.changes.bySegno = true;
          if (endingCount == 0) {
            int times = RepeatReader.passes(repeat) - 1;
            addJumpWords(repeat, times, false, isAtStart, checked);
          }
          if (RepeatReader.hasFine(repeat)) {
            endsAt = lastFine;
            whyEnds =
                "the music ends at this \\fine, in the last pass: nothing can come after the"
                    + " \\repeat segno that has it";
          }
        }
      } else if (item.endingStart != null) {
        changes.ending = item.endingStart;
        ending = item.endingStart;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        int endingCount = endingCounts.get(endingCounts.size() - 1) + 1;
        endingCounts.set(endingCounts.size() - 1, endingCount);
        if (RepeatReader.isSegno(repeat)) {
          changes.bySegno = true;
          lastSign = repeat.kind;
          checkSegnoPlace(lastSign, "an ending of a \\repeat segno", position, bars);
          checked.get(checked.size() - 1).changes.sign =
              sharedSign("Coda", endingCount, lastSign, position);
        }
      } else if (item.isEndingEnd) {
        Event last = checked.get(checked.size() - 1);
        last.changes.endingEnds++;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        if (RepeatReader.isSegno(repeat)) {
          last.changes.bySegno = true;
          // A \repeat segno has no other one in it, so this is the ending that started last
          if (ending.goesBack()) {
            boolean isAtStart = repeatPositions.get(repeatPositions.size() - 1) == 0;
            addJumpWords(repeat, ending.count(), true, isAtStart, checked);
          }
        }
      } else if (item.ottava != null) {
        changes.ottava = SymbolReader.octaves(item.ottava);
      } else if (item.startsCadenza()) {
        changes.startsCadenza = true;
      } else if (item.endsCadenza()) {
        checked.get(checked.size() - 1).changes.endsCadenza = true;
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.accidentalStyle != null) {
        changes.accidentalStyle =
            SymbolReader.accidentalStyle(item.accidentalStyle, settings.isInPiano);
      } else if (item.staffLook != null) {
        item.staffLook.checkAfter(changes.grace);
        changes.staffSigns.add(item.staffLook.change);
      } else if (item.instrument != null) {
        changes.instrument = InstrumentReader.instrument(item.instrument);
      } else if (item.transposition != null) {
        changes.transposition = SymbolReader.absolute(item.transposition.pitch());
      } else if (item.lineBreak != null) {
        addLineBreak(item.lineBreak, checked);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(lastSign, position, bars);
        checked.get(checked.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.startWords != null) {
        lastWords = item.startWords.start;
        checkOnlyWords(startWords, lastWords, position);
        changes.startWords = words(item.startWords.words, item.startWords.markup());
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, checked);
      } else if (item.jump != null) {
        addJump(item.jump, position, checked);
      } else if (item.breath != null) {
        addBreath(item.breath, checked);
      } else if (item.afterGrace != null) {
        checked.get(checked.size() - 1).changes.afterGrace = directions.withLook(item.afterGrace);
      } else if (item.fine != null) {
        addFine(item, checked);
        lastFine = item.fine;
        fines.put(position, item.fine);
        if (!item.isPassFine) {
          endsAt = item.fine;
          whyEnds = "the music ends at this \\fine: nothing can come after it";
        }
      } else if (item.barline != null) {
        ChangeGroup last = checked.get(checked.size() - 1).changes;
        // A \section after a \fine leaves its final barline
        if (!last.isFine || item.barline.SECTION() == null) {
          last.barline = SymbolReader.barline(item.barline);
        }
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.beamChange != null && BeamReader.isForVoice(item.beamChange)) {
        directions.changeBeams(item.beamChange);
      } else if (item.event != null) {
        if (endsAt != null) {
          throw CompileError.at(endsAt, whyEnds);
        }
        directions.addTo(item.event, changes);
        Event event = item.event.withChanges(changes);
        event.isInVoices = isInVoices;
        directions.addLook(event);
        checked.add(event);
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

  private static void checkOtherVoice(List<Item> items, BarCounter bars, int start) {
    BarCheck.checkBars(items, bars, start);
    items = BarCheck.withBars(items, bars, start);
    LineCheck.checkGraces(items);
    LineCheck.checkBeams(items, bars, start);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    LineCheck.checkLines(items);
    LineCheck.checkHairpins(items);
    LineCheck.checkMelismas(items);
  }

  /**
   * The events of a voice next to the first one, or of a part of it, that starts at this position
   *
   * @param staff the staff where all voices start
   */
  private List<Event> otherVoice(
      List<Item> items, BarCounter bars, int start, int staff, StaffSetup settings) {
    items = BarCheck.withBars(items, bars, start);
    List<Event> events = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (staff != settings.index) {
      changes.staff = staff;
    }
    HandDirection directions = new HandDirection(true);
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
        changes.startWords = words(item.startWords.words, item.startWords.markup());
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, events);
      } else if (item.jump != null) {
        addJump(item.jump, position, events);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(lastSign, position, bars);
        events.get(events.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.accidentalStyle != null) {
        changes.accidentalStyle =
            SymbolReader.accidentalStyle(item.accidentalStyle, settings.isInPiano);
      } else if (item.staffLook != null) {
        item.staffLook.checkAfter(changes.grace);
        changes.staffSigns.add(item.staffLook.change);
      } else if (item.instrument != null) {
        changes.instrument = InstrumentReader.instrument(item.instrument);
      } else if (item.transposition != null) {
        changes.transposition = SymbolReader.absolute(item.transposition.pitch());
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = directions.withLook(item.grace.grace);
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
        events.get(events.size() - 1).changes.afterGrace = directions.withLook(item.afterGrace);
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.beamChange != null && BeamReader.isForVoice(item.beamChange)) {
        directions.changeBeams(item.beamChange);
      } else if (item.event != null) {
        directions.addTo(item.event, changes);
        Event event = item.event.withChanges(changes);
        directions.addLook(event);
        events.add(event);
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
      return new RehearsalMark(MarkupReader.plain(ctx.words, new TextStyle()), 0);
    }
    if (ctx.markup() != null) {
      return new RehearsalMark(MarkupReader.parts(ctx.markup(), new TextStyle()), 0);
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

  /** The segno or coda of a \repeat segno is at a barline: what has it starts a bar */
  private static void checkSegnoPlace(Token start, String what, int position, BarCounter bars) {
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          start,
          what
              + " starts a bar: this one starts "
              + BarCheck.fraction(intoBar, time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** A segno or coda sign is at a barline after some music; {@code start} is the word for it */
  private static void checkSignPlace(Token start, int position, BarCounter bars) {
    String name = start.getText();
    if (position == 0) {
      throw CompileError.at(start, "a " + name + " comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          start,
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
    return sharedSign(kind, number, ctx.start, position);
  }

  /** The same for a sign of this kind and number, 0 for the next one, written at {@code start} */
  private JumpSign sharedSign(String kind, int number, Token start, int position) {
    JumpSign sign = new JumpSign(kind, number);
    SharedSign shared = jumpSigns.get(position);
    if (shared == null) {
      jumpSigns.put(position, new SharedSign(sign, start));
      return sign;
    }
    if (!shared.sign.isSame(sign)) {
      throw CompileError.at(
          start,
          "another "
              + shared.start.getText()
              + " is at the same time, on line "
              + shared.start.getLine()
              + ": there is only one sign at a time");
    }
    shared.count++;
    checkSignAndGrace(shared, start);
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
    events.get(events.size() - 1).changes.endWords = words(ctx.words, ctx.markup());
  }

  /** Those of a \textMark, for example: between quotes, or else in a \markup */
  private static List<TextPart> words(Token words, LunaParser.MarkupContext markup) {
    if (words == null) {
      return MarkupReader.parts(markup, new TextStyle());
    }
    List<TextPart> parts = new ArrayList<TextPart>();
    parts.add(new TextStyle().part(SymbolReader.words(words)));
    return parts;
  }

  /**
   * The words of a \jump belong to the last one of these events; there is only one at a time, and
   * all staves share it
   */
  private void addJump(LunaParser.JumpContext ctx, int position, List<Event> events) {
    String words = SymbolReader.words(ctx.words);
    ChangeGroup changes = events.get(events.size() - 1).changes;
    Token other = jumps.get(position);
    if (changes.jumpWords != null
        || other != null && !other.getText().equals(ctx.words.getText())) {
      throw CompileError.at(
          ctx, "there are other words under this barline already: write all in one \\jump");
    }
    changes.jumpWords = words;
    jumps.put(position, ctx.words);
  }

  /**
   * The D.S. or D.C. under the staff at the end of a \repeat segno, or of an ending of it that is
   * played this many times and goes back, for the last of these events
   */
  private static void addJumpWords(
      LunaParser.RepeatContext repeat,
      int times,
      boolean isEnding,
      boolean isAtStart,
      List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    String words = RepeatReader.jumpWords(times, isEnding, RepeatReader.hasFine(repeat), isAtStart);
    if (changes.jumpWords != null) {
      throw CompileError.at(
          repeat, "this has a " + words + " where it goes back: leave out the \\jump there");
    }
    changes.jumpWords = words;
  }

  /** A final barline after the last of these events, and with a \volta also the word Fine */
  private static void addFine(Item item, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(item.fine, "a \\fine comes after a note or rest, not at the start");
    }
    ChangeGroup changes = events.get(events.size() - 1).changes;
    changes.barline = "Final";
    changes.isFine = true;
    if (item.isPassFine) {
      if (changes.jumpWords != null) {
        throw CompileError.at(
            item.fine, "the word Fine is under this barline: leave out the \\jump there");
      }
      changes.jumpWords = "Fine";
    }
  }

  /** Every staff ends at the same \fine, or none of them does */
  private void checkSameFines() {
    for (TreeMap<Integer, Token> fines : finesOfStaves) {
      for (TreeMap<Integer, Token> others : finesOfStaves) {
        for (Map.Entry<Integer, Token> fine : fines.entrySet()) {
          if (!others.containsKey(fine.getKey())) {
            throw CompileError.at(
                fine.getValue(),
                "every staff needs this \\fine, at the same time, as the music ends there");
          }
        }
      }
    }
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
        boolean hasSpeed = before != null && before.tempo.beat != null;
        if (hasSpeed && hasTempoBetween(volta.start, volta.lastPart())) {
          throw CompileError.at(
              before.start,
              "the tempo changes during the "
                  + RepeatReader.name(volta.ctx)
                  + " after this \\tempo: write this one"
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
  /**
   * A \break, \pageBreak, \noBreak or \noPageBreak after the last event; two that disagree get a
   * clear error
   */
  private static void addLineBreak(Token lineBreak, List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    int type = lineBreak.getType();
    if (type == LunaParser.NO_BREAK) {
      changes.hasNoBreak = true;
    } else if (type == LunaParser.NO_PAGE_BREAK) {
      changes.hasNoPageBreak = true;
    } else {
      changes.hasLineBreak = true;
      changes.hasPageBreak |= type == LunaParser.PAGE_BREAK;
    }
    if (changes.hasLineBreak && changes.hasNoBreak) {
      throw CompileError.at(
          lineBreak, "the line cannot both end and go on here: write \\break or \\noBreak");
    }
    if (changes.hasPageBreak && changes.hasNoPageBreak) {
      throw CompileError.at(
          lineBreak, "the page cannot both end and go on here: write \\pageBreak or \\noPageBreak");
    }
  }
}
