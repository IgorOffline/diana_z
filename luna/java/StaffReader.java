package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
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

  private static final String LYRICS_AT_DYNAMICS =
      "lyrics are for a staff with notes: write them right after that staff, before a \\new"
          + " Dynamics";

  /** Every \new Lyrics, from the top down */
  private final List<LyricsLine> lyricsLines = new ArrayList<LyricsLine>();

  /** What the \with of a piano or group says each of its staves sounds like, by its place */
  private final TreeMap<Integer, String> instruments = new TreeMap<Integer, String>();

  /** The same for a staff that is left out where it is empty: a diana_music WhenEmpty */
  private final TreeMap<Integer, String> whenEmpty = new TreeMap<Integer, String>();

  /** Whether there is no staff after the last chord names yet */
  private boolean isAfterChords;

  /** \new DrumStaff \drummode { bd4 sn }, or \drums { bd4 sn } */
  static boolean isForDrums(LunaParser.StaffContext ctx) {
    return ctx.DRUMS() != null || ctx.kind.getType() == LunaLexer.DRUM_STAFF;
  }

  /** \new RhythmicStaff { c4 c8 c }, where all notes are on one line */
  static boolean isRhythmic(LunaParser.StaffContext ctx) {
    return ctx.DRUMS() == null && ctx.kind.getType() == LunaLexer.RHYTHMIC_STAFF;
  }

  /** \new Dynamics { s2\p s2\f }, a row of signs without lines */
  static boolean isDynamics(LunaParser.StaffContext ctx) {
    return ctx.DRUMS() == null && ctx.kind.getType() == LunaLexer.DYNAMICS;
  }

  /** The diana_music StaffKind */
  static String kind(LunaParser.StaffContext ctx) {
    if (isDynamics(ctx)) {
      return "Dynamics";
    }
    Integer lines = StaffOption.lineCount(ctx);
    if (isRhythmic(ctx)) {
      return "Rhythmic(" + (lines == null ? 1 : lines) + ")";
    }
    return lines == null ? "Usual" : "Lines(" + lines + ")";
  }

  /**
   * What the staff at this place sounds like, a diana_music Instrument: it has its own, or that of
   * the piano or group around it
   */
  String instrument(int staff) {
    LunaParser.StaffContext ctx = staves.get(staff);
    if (isForDrums(ctx)) {
      LunaParser.FieldContext field = InstrumentReader.field(ctx.with());
      if (field != null) {
        throw CompileError.at(field, InstrumentReader.NOT_FOR_DRUMS);
      }
      return InstrumentReader.DEFAULT;
    }
    String own = InstrumentReader.instrument(ctx.with());
    if (own != null) {
      return own;
    }
    return instruments.containsKey(staff) ? instruments.get(staff) : InstrumentReader.DEFAULT;
  }

  /** Whether the staff at this place is left out where it is empty, a diana_music WhenEmpty */
  String whenEmpty(int staff) {
    String around = whenEmpty.containsKey(staff) ? whenEmpty.get(staff) : "Kept";
    return StaffOption.whenEmpty(staves.get(staff).with(), around);
  }

  private void addWhenEmpty(LunaParser.WithContext with, int first) {
    for (int i = first; i < staves.size(); i++) {
      String inner = whenEmpty.containsKey(i) ? whenEmpty.get(i) : "Kept";
      whenEmpty.put(i, StaffOption.whenEmpty(with, inner));
    }
  }

  /** For the staves from the one at this place on, but not for those that have one already */
  private void addInstrument(LunaParser.WithContext with, int first) {
    String instrument = InstrumentReader.instrument(with);
    for (int i = first; i < staves.size(); i++) {
      if (instrument != null && !instruments.containsKey(i)) {
        instruments.put(i, instrument);
      }
    }
  }

  /** All parts of a score, or of a group */
  void read(List<LunaParser.ScorePartContext> parts) {
    for (LunaParser.ScorePartContext part : parts) {
      if (part.chordNames() != null) {
        addChords(part.chordNames());
      } else if (part.lyricsLine() != null) {
        addLyrics(part.lyricsLine());
      } else if (part.staffGroup() != null) {
        addGroup(part.staffGroup());
      } else {
        if (part.staff() != null) {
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
    isAfterChords = false;
    staves.add(staff);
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

  private void addChords(LunaParser.ChordNamesContext chords) {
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
      LyricsLine before = lyricsLine(ctx.name);
      if (before != null) {
        throw CompileError.at(
            ctx.name,
            "the lyrics on line "
                + before.place.start.getLine()
                + " are "
                + ctx.name.getText()
                + " already: each needs a name of its own");
      }
      lyricsLines.add(line);
      if (line.written == null) {
        return;
      }
    } else {
      if (!LyricsLine.hasSyllables(ctx)) {
        throw LyricsLine.emptyContext(ctx);
      }
      line = lyricsLine(ctx.name);
      if (line == null) {
        throw LyricsLine.noLine(ctx);
      }
      line.write(ctx);
    }
    if (ctx.LYRICS_TO() != null) {
      findVoice(line);
    }
  }

  /** The \new Lyrics with this name; null without one */
  private LyricsLine lyricsLine(Token name) {
    for (LyricsLine line : lyricsLines) {
      Token other = line.place.name;
      if (name != null && other != null && other.getText().equals(name.getText())) {
        return line;
      }
    }
    return null;
  }

  /** \lyricsto "alto" { -> the voice of that name, which must be in the staff over or under it */
  private void findVoice(LyricsLine line) {
    Token lyricsTo = line.written.LYRICS_TO().getSymbol();
    String text = lyricsTo.getText();
    String name = text.substring(text.indexOf('"'), text.lastIndexOf('"') + 1);
    boolean isInPlace = line.written == line.place;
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
      if (voice != null && voice.getText().equals(name)) {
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
    LyricsLine over = null;
    for (LyricsLine line : lyricsLines) {
      if (line.written == null) {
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
      if (!line.isOver && over != null && over.stavesBefore == line.stavesBefore) {
        throw CompileError.at(
            line.place,
            "these lyrics are under the staff before them, but those on line "
                + over.place.start.getLine()
                + " are over the next one: write these first");
      }
      over = line.isOver ? line : over;
    }
  }

  private void addPiano(LunaParser.PianoStaffContext piano) {
    int first = staves.size();
    for (LunaParser.StaffContext staff : piano.staff()) {
      addStaff(staff);
    }
    StaffOption.refuse(piano.with());
    StaffLook.refuse(piano.with());
    InstrumentName name = HeaderReader.instrumentName(piano.with());
    addInstrument(piano.with(), first);
    addWhenEmpty(piano.with(), first);
    boolean staysTogether = piano.PIANO_STAFF() != null;
    pianos.add(new PianoStaff(first, staves.size() - 1, name, staysTogether));
  }

  /** The chord names before a group are over its top staff */
  private void addGroup(LunaParser.StaffGroupContext group) {
    int first = staves.size();
    // Before those in it, although its staves are only known after them
    int place = groups.size();
    read(group.scorePart());
    boolean joinsBarlines = group.kind.getType() == LunaLexer.STAFF_GROUP;
    StaffOption.refuse(group.with());
    StaffLook.refuse(group.with());
    InstrumentName name = HeaderReader.instrumentName(group.with());
    addInstrument(group.with(), first);
    addWhenEmpty(group.with(), first);
    groups.add(place, new StaffGroup(first, staves.size() - 1, name, joinsBarlines));
  }
}
