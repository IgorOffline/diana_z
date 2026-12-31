package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import luna.Sheet.InstrumentName;
import luna.Sheet.PianoStaff;
import luna.Sheet.StaffGroup;
import org.antlr.v4.runtime.Token;

/** Finds the staves of a score from the top down, and what joins them */
final class StaffReader {
  final List<LunaParser.StaffContext> staves = new ArrayList<LunaParser.StaffContext>();
  final List<PianoStaff> pianos = new ArrayList<PianoStaff>();
  final List<StaffGroup> groups = new ArrayList<StaffGroup>();

  /** Every line of chord names, from the top down */
  final List<LunaParser.ChordNamesContext> chordNames =
      new ArrayList<LunaParser.ChordNamesContext>();

  /** The place of the staff after each of them; too high for those that are under the last one */
  final List<Integer> stavesOfChords = new ArrayList<Integer>();

  /** Every figured bass, from the top down */
  final List<LunaParser.FiguredBassContext> figuredBasses =
      new ArrayList<LunaParser.FiguredBassContext>();

  /** How many staves are before each of them */
  final List<Integer> stavesBeforeFigures = new ArrayList<Integer>();

  private static final String LYRICS_AT_DYNAMICS =
      "lyrics are for a staff with notes: write them right after that staff, before a \\new"
          + " Dynamics";

  /** Every \new Lyrics, from the top down */
  private final List<LyricsLine> lyricsLines = new ArrayList<LyricsLine>();

  /** What the \with of a piano or group says each of its staves sounds like, by its place */
  private final TreeMap<Integer, String> instruments = new TreeMap<Integer, String>();

  /** The same for a staff that is left out where it is empty: a diana_music WhenEmpty */
  private final TreeMap<Integer, String> whenEmpty = new TreeMap<Integer, String>();

  /** Those for a part of the music that are under all others, and the staff that they start in */
  private final List<LunaParser.StaffContext> passingStaves =
      new ArrayList<LunaParser.StaffContext>();

  private Optional<LunaParser.StaffContext> staffOfPassing = Optional.empty();

  /** Whether there is no staff after the last chord names yet */
  private boolean isAfterChords;

  /** The same for figured bass */
  private boolean isAfterFigures;

  /** \new DrumStaff \drummode { bd4 sn }, or \drums { bd4 sn } */
  static boolean isForDrums(LunaParser.StaffContext ctx) {
    return Tree.has(ctx.DRUMS()) || ctx.kind.getType() == LunaLexer.DRUM_STAFF;
  }

  /** \new RhythmicStaff { c4 c8 c }, where all notes are on one line */
  static boolean isRhythmic(LunaParser.StaffContext ctx) {
    return !Tree.has(ctx.DRUMS()) && ctx.kind.getType() == LunaLexer.RHYTHMIC_STAFF;
  }

  /** \new TabStaff { c4 e g c' }, with a line for each string */
  static boolean isTab(LunaParser.StaffContext ctx) {
    return !Tree.has(ctx.DRUMS()) && ctx.kind.getType() == LunaLexer.TAB_STAFF;
  }

  /** \new Dynamics { s2\p s2\f }, a row of signs without lines */
  static boolean isDynamics(LunaParser.StaffContext ctx) {
    return !Tree.has(ctx.DRUMS()) && ctx.kind.getType() == LunaLexer.DYNAMICS;
  }

  /** The diana_music StaffKind; `isFullTab` is whether it has a \tabFullNotation */
  static String kind(LunaParser.StaffContext ctx, boolean isFullTab) {
    if (isDynamics(ctx)) {
      return "Dynamics";
    }
    Optional<Integer> lines = StaffOption.lineCount(ctx);
    if (isTab(ctx)) {
      return (isFullTab ? "FullTab(" : "Tab(")
          + TabOption.tuning(Optional.ofNullable(ctx.with())).stringCount()
          + ")";
    }
    if (isRhythmic(ctx)) {
      return "Rhythmic(" + lines.orElse(1) + ")";
    }
    return lines.isPresent() ? "Lines(" + lines.get() + ")" : "Usual";
  }

  /**
   * What the staff at this place sounds like, a diana_music Instrument: it has its own, or that of
   * the piano or group around it
   */
  String instrument(int staff) {
    LunaParser.StaffContext ctx = staves.get(staff);
    if (isForDrums(ctx)) {
      Optional<LunaParser.FieldContext> field =
          InstrumentReader.field(Optional.ofNullable(ctx.with()));
      if (field.isPresent()) {
        throw CompileError.at(field.get(), InstrumentReader.NOT_FOR_DRUMS);
      }
      return InstrumentReader.DEFAULT;
    }
    Optional<String> own = InstrumentReader.instrument(Optional.ofNullable(ctx.with()));
    if (own.isPresent()) {
      return own.get();
    }
    return instruments.containsKey(staff) ? instruments.get(staff) : InstrumentReader.DEFAULT;
  }

  /** Whether the staff at this place is left out where it is empty, a diana_music WhenEmpty */
  String whenEmpty(int staff) {
    String around = whenEmpty.containsKey(staff) ? whenEmpty.get(staff) : "Kept";
    return StaffOption.whenEmpty(Optional.ofNullable(staves.get(staff).with()), around);
  }

  private void addWhenEmpty(Optional<LunaParser.WithContext> with, int first) {
    for (int i = first; i < staves.size(); i++) {
      String inner = whenEmpty.containsKey(i) ? whenEmpty.get(i) : "Kept";
      whenEmpty.put(i, StaffOption.whenEmpty(with, inner));
    }
  }

  /** For the staves from the one at this place on, but not for those that have one already */
  private void addInstrument(Optional<LunaParser.WithContext> with, int first) {
    Optional<String> instrument = InstrumentReader.instrument(with);
    for (int i = first; i < staves.size(); i++) {
      if (instrument.isPresent() && !instruments.containsKey(i)) {
        instruments.put(i, instrument.get());
      }
    }
  }

  /** All parts of a score, or of a group */
  void read(List<LunaParser.ScorePartContext> parts) {
    for (LunaParser.ScorePartContext part : parts) {
      if (Tree.has(part.chordNames())) {
        addChords(part.chordNames());
      } else if (Tree.has(part.figuredBass())) {
        addFigures(part.figuredBass());
      } else if (Tree.has(part.lyricsLine())) {
        addLyrics(part.lyricsLine());
      } else if (Tree.has(part.staffGroup())) {
        addGroup(part.staffGroup());
      } else {
        if (Tree.has(part.staff())) {
          addStaff(part.staff());
        } else {
          addPiano(part.pianoStaff());
        }
      }
    }
  }

  private void addStaff(LunaParser.StaffContext staff) {
    if (isDynamics(staff)) {
      StaffOption.checkDynamics(staff);
      if (isAfterChords) {
        throw CompileError.at(
            staff, "chord names are over a staff with notes: write them after this \\new Dynamics");
      }
      if (!staff.lyrics().isEmpty()) {
        throw CompileError.at(staff.lyrics(0), LYRICS_AT_DYNAMICS);
      }
    }
    addPassingStaves(staff);
    isAfterChords = false;
    isAfterFigures = false;
    staves.add(staff);
  }

  /** Those in the music of this staff: right over it, or else under all staves, see below */
  private void addPassingStaves(LunaParser.StaffContext staff) {
    for (LunaParser.StaffContext passing : PassingStaff.in(staff)) {
      if (PassingStaff.isAbove(passing, staff)) {
        boolean isAfterLyrics = staves.isEmpty() && !lyricsLines.isEmpty();
        if (isAfterChords || isAfterLyrics || staves.isEmpty() && isAfterFigures) {
          throw CompileError.at(
              passing,
              "this staff would be between the staff under it and what that has over it: leave out"
                  + " its alignAboveContext, or those chord names, figured bass or lyrics");
        }
        staves.add(passing);
      } else {
        if (staffOfPassing.isPresent() && staffOfPassing.get() != staff) {
          throw notAtBottom(passing, "only one staff of a score can have others under all staves");
        }
        staffOfPassing = Optional.of(staff);
        passingStaves.add(passing);
      }
    }
  }

  private static CompileError notAtBottom(LunaParser.StaffContext passing, String why) {
    return CompileError.at(
        passing,
        why
            + ": write this one over the staff that it starts in, as in \\new Staff = \"melody\" {"
            + " << { c'1 } \\new Staff \\with { alignAboveContext = \"melody\" } { e'1 } >> }");
  }

  /**
   * Adds the staves that are under all others, once these are known; where the staff that they
   * start in is in a piano or a group, that one has to be the last, as they are in it too
   */
  void placePassingStaves() {
    if (passingStaves.isEmpty()) {
      return;
    }
    LunaParser.StaffContext first = passingStaves.get(0);
    if (isAfterChords) {
      throw notAtBottom(first, "a staff cannot be under the chord names under the last staff");
    }
    int around = staves.indexOf(staffOfPassing.get());
    int last = staves.size() - 1;
    int count = 0;
    for (int i = 0; i < pianos.size(); i++) {
      PianoStaff piano = pianos.get(i);
      if (piano.first <= around && around <= piano.last) {
        count++;
        checkIsLast(piano.last, first);
        pianos.set(
            i,
            new PianoStaff.Builder()
                .first(piano.first)
                .last(last + passingStaves.size())
                .name(piano.name)
                .staysTogether(piano.staysTogether)
                .build());
      }
    }
    for (int i = 0; i < groups.size(); i++) {
      StaffGroup group = groups.get(i);
      if (group.first <= around && around <= group.last) {
        count++;
        checkIsLast(group.last, first);
        groups.set(
            i,
            new StaffGroup.Builder()
                .first(group.first)
                .last(last + passingStaves.size())
                .name(group.name)
                .joinsBarlines(group.joinsBarlines)
                .build());
      }
    }
    if (count > 1) {
      throw notAtBottom(first, "a staff cannot be under all others from a group inside of another");
    }
    staves.addAll(passingStaves);
  }

  private void checkIsLast(int last, LunaParser.StaffContext passing) {
    if (last < staves.size() - 1) {
      throw notAtBottom(
          passing, "a staff cannot be under all others from a group that has staves under it");
    }
  }

  /** A score of only dynamics has nothing that they are for */
  void checkHasNotes() {
    for (LunaParser.StaffContext staff : staves) {
      if (!isDynamics(staff)) {
        return;
      }
    }
    if (!staves.isEmpty()) {
      throw CompileError.at(
          staves.get(0), "a \\new Dynamics needs a \\new Staff { } that it is next to");
    }
  }

  /** Those before the first staff are over it, and all others under the staff before them */
  private void addFigures(LunaParser.FiguredBassContext figures) {
    if (staves.isEmpty() && !lyricsLines.isEmpty()) {
      throw CompileError.at(
          figures, "figured bass over a staff is over its lyrics too: write it before them");
    }
    if (!staves.isEmpty() && isAfterChords) {
      throw CompileError.at(
          figures,
          "figured bass is under the staff before it: write it right after that staff and its"
              + " lyrics, before these chord names");
    }
    if (!staves.isEmpty() && isDynamics(staves.get(staves.size() - 1))) {
      throw CompileError.at(
          figures,
          "figured bass is under a staff with notes: write it right after that staff, before this"
              + " \\new Dynamics");
    }
    isAfterFigures = true;
    figuredBasses.add(figures);
    stavesBeforeFigures.add(staves.size());
  }

  /** Figured bass needs notes that it is for */
  void checkFigures() {
    if (figuredBasses.isEmpty()) {
      return;
    }
    if (staves.isEmpty()) {
      throw CompileError.at(
          figuredBasses.get(0),
          "figured bass needs a \\new Staff { } that it is under, as in \\new Staff { c1 }"
              + " \\figures { <6>1 }");
    }
    if (stavesBeforeFigures.get(0) == 0 && isDynamics(staves.get(0))) {
      throw CompileError.at(
          figuredBasses.get(0),
          "figured bass is at a staff with notes: write it after this \\new Dynamics and the staff"
              + " after that");
    }
  }

  private void addChords(LunaParser.ChordNamesContext chords) {
    if (staves.isEmpty() && isAfterFigures) {
      throw CompileError.at(
          chords, "chord names over a staff are over its figured bass too: write them before it");
    }
    isAfterChords = true;
    chordNames.add(chords);
    stavesOfChords.add(staves.size());
  }

  /** Whether these chord names, the last ones, are under the last staff */
  boolean isUnder(int line) {
    return stavesOfChords.get(line) == staves.size();
  }

  /** Those after the last staff are under it, so it needs notes */
  void checkChords() {
    if (!isAfterChords) {
      return;
    }
    LunaParser.ChordNamesContext last = chordNames.get(chordNames.size() - 1);
    if (staves.isEmpty()) {
      throw CompileError.at(last, "chord names need a \\new Staff { } that they are over or under");
    }
    if (isDynamics(staves.get(staves.size() - 1))) {
      throw CompileError.at(
          last,
          "chord names are under a staff with notes: write them before this \\new Dynamics, and"
              + " that before the staff");
    }
  }

  private void addLyrics(LunaParser.LyricsLineContext ctx) {
    LyricsLine line;
    if (ctx.kind.getType() == LunaLexer.NEW) {
      line = new LyricsLine(ctx, staves.size(), isAfterChords);
      line.isAfterFigures = isAfterFigures;
      Optional<LyricsLine> before = lyricsLine(ctx.name);
      if (before.isPresent()) {
        throw CompileError.at(
            ctx.name,
            "the lyrics on line "
                + before.get().place.start.getLine()
                + " are "
                + ctx.name.getText()
                + " already: each needs a name of its own");
      }
      lyricsLines.add(line);
      if (!line.written.isPresent()) {
        return;
      }
    } else {
      if (!LyricsLine.hasSyllables(ctx)) {
        throw LyricsLine.emptyContext(ctx);
      }
      Optional<LyricsLine> found = lyricsLine(ctx.name);
      if (!found.isPresent()) {
        throw LyricsLine.noLine(ctx);
      }
      line = found.get();
      line.write(ctx);
    }
    if (Tree.has(ctx.LYRICS_TO())) {
      findVoice(line);
    }
  }

  /** The \new Lyrics with this name; empty without one */
  private Optional<LyricsLine> lyricsLine(Token name) {
    for (LyricsLine line : lyricsLines) {
      Token other = line.place.name;
      if (Tree.has(name) && Tree.has(other) && other.getText().equals(name.getText())) {
        return Optional.of(line);
      }
    }
    return Optional.empty();
  }

  /** \lyricsto "alto" { -> the voice of that name, which must be in the staff over or under it */
  private void findVoice(LyricsLine line) {
    Token lyricsTo = line.written.get().LYRICS_TO().getSymbol();
    String text = lyricsTo.getText();
    String name = text.substring(text.indexOf('"'), text.lastIndexOf('"') + 1);
    boolean isInPlace = line.written.get() == line.place;
    if (isInPlace && (staves.isEmpty() || line.isAfterChords)) {
      throw CompileError.at(line.place, LyricsReader.AFTER_STAFF);
    }
    int found = -1;
    for (int i = 0; i < staves.size(); i++) {
      int voice = voicePlace(staves.get(i), name);
      if (voice >= 0) {
        found = i;
        line.voice = voice;
      }
    }
    if (isInPlace && found != line.stavesBefore - 1) {
      throw CompileError.at(
          lyricsTo,
          "the staff before this has no \\new Voice = " + name + ": " + LyricsReader.AFTER_STAFF);
    }
    if (found < 0) {
      throw CompileError.at(
          lyricsTo, "there is no \\new Voice = " + name + " in the staves before this");
    }
    if (found != line.stavesBefore && found != line.stavesBefore - 1) {
      throw CompileError.at(
          lyricsTo,
          "the \\new Voice = "
              + name
              + " is not in the staff right over or under the \\new Lyrics = "
              + line.place.name.getText()
              + " on line "
              + line.place.start.getLine());
    }
    line.staff = found;
    line.isOver = found == line.stavesBefore;
  }

  /** The place of the voice with this name in the staff, from 0; below 0 without one */
  private static int voicePlace(LunaParser.StaffContext staff, String name) {
    for (int i = 0; i < staff.voice().size(); i++) {
      Token voice = staff.voice(i).name;
      if (Tree.has(voice) && voice.getText().equals(name)) {
        return i;
      }
    }
    return -1;
  }

  /** The lyrics over and under the staff at this place, from the top down */
  List<LyricsLine> lyrics(int staff) {
    List<LyricsLine> lines = new ArrayList<LyricsLine>();
    for (LyricsLine line : lyricsLines) {
      if (line.staff == staff) {
        lines.add(line);
      }
    }
    return lines;
  }

  /** Finds the staves of the lyrics without a voice, once all staves are known */
  void placeLyrics() {
    Optional<LyricsLine> over = Optional.empty();
    for (LyricsLine line : lyricsLines) {
      if (!line.written.isPresent()) {
        throw line.noSyllables();
      }
      if (line.voice < 0) {
        // Lyrics between two staves are those of the upper one
        line.isOver = line.stavesBefore == 0;
        line.staff = line.isOver ? 0 : line.stavesBefore - 1;
      }
      if (staves.isEmpty()) {
        throw CompileError.at(
            line.place, "lyrics need a \\new Staff { } that they are over or under");
      }
      if (isDynamics(staves.get(line.staff))) {
        throw CompileError.at(line.place, LYRICS_AT_DYNAMICS);
      }
      if (line.isOver && !line.isAfterChords && stavesOfChords.contains(line.staff)) {
        throw CompileError.at(
            line.place,
            "lyrics over a staff are between its chord names and the staff: write them after the"
                + " chord names");
      }
      if (!line.isOver && line.isAfterChords) {
        throw CompileError.at(
            line.place,
            "these lyrics are under the staff before the chord names: write them right after that"
                + " staff");
      }
      if (!line.isOver && line.isAfterFigures) {
        throw CompileError.at(
            line.place,
            "these lyrics are under the staff before the figured bass: write them right after that"
                + " staff");
      }
      if (!line.isOver && over.isPresent() && over.get().stavesBefore == line.stavesBefore) {
        throw CompileError.at(
            line.place,
            "these lyrics are under the staff before them, but those on line "
                + over.get().place.start.getLine()
                + " are over the next one: write these first");
      }
      if (line.isOver) {
        over = Optional.of(line);
      }
    }
  }

  private void addPiano(LunaParser.PianoStaffContext piano) {
    int first = staves.size();
    for (LunaParser.StaffContext staff : piano.staff()) {
      addStaff(staff);
    }
    Optional<LunaParser.WithContext> with = Optional.ofNullable(piano.with());
    StaffOption.refuse(with);
    StaffLook.refuse(with);
    InstrumentName name = HeaderReader.instrumentName(with);
    addInstrument(with, first);
    addWhenEmpty(with, first);
    boolean staysTogether = Tree.has(piano.PIANO_STAFF());
    pianos.add(
        new PianoStaff.Builder()
            .first(first)
            .last(staves.size() - 1)
            .name(name)
            .staysTogether(staysTogether)
            .build());
  }

  /** The chord names before a group are over its top staff */
  private void addGroup(LunaParser.StaffGroupContext group) {
    int first = staves.size();
    // Before those in it, although its staves are only known after them
    int place = groups.size();
    read(group.scorePart());
    boolean joinsBarlines = group.kind.getType() == LunaLexer.STAFF_GROUP;
    Optional<LunaParser.WithContext> with = Optional.ofNullable(group.with());
    StaffOption.refuse(with);
    StaffLook.refuse(with);
    InstrumentName name = HeaderReader.instrumentName(with);
    addInstrument(with, first);
    addWhenEmpty(with, first);
    groups.add(
        place,
        new StaffGroup.Builder()
            .first(first)
            .last(staves.size() - 1)
            .name(name)
            .joinsBarlines(joinsBarlines)
            .build());
  }
}
