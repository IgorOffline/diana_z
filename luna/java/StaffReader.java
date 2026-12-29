package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.TreeMap;
import luna.Music.InstrumentName;
import luna.Music.PianoStaff;
import luna.Music.StaffGroup;

/** Finds the staves of a score from the top down, and what joins them */
final class StaffReader {
  final List<LunaParser.StaffContext> staves = new ArrayList<LunaParser.StaffContext>();
  final List<PianoStaff> pianos = new ArrayList<PianoStaff>();
  final List<StaffGroup> groups = new ArrayList<StaffGroup>();

  /** Each line of chord names, by the place of the staff after it */
  final TreeMap<Integer, LunaParser.ChordNamesContext> chordNames =
      new TreeMap<Integer, LunaParser.ChordNamesContext>();

  /** The \new Lyrics after each staff that has some, by the place of the staff */
  final TreeMap<Integer, List<LunaParser.LyricsLineContext>> lyricsLines =
      new TreeMap<Integer, List<LunaParser.LyricsLineContext>>();

  /** The chord names that have no staff under them yet, or null */
  private LunaParser.ChordNamesContext lastChords;

  /** \new DrumStaff \drummode { bd4 sn }, or \drums { bd4 sn } */
  static boolean isForDrums(LunaParser.StaffContext ctx) {
    return ctx.DRUMS() != null || ctx.kind.getType() == LunaLexer.DRUM_STAFF;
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
        lastChords = null;
        if (part.staff() != null) {
          staves.add(part.staff());
        } else {
          addPiano(part.pianoStaff());
        }
      }
    }
    if (lastChords != null) {
      throw CompileError.at(
          lastChords, "chord names go right before the staff that they are over, not after it");
    }
  }

  private void addChords(LunaParser.ChordNamesContext chords) {
    if (lastChords != null) {
      throw CompileError.at(
          chords, "a staff has one line of chord names at most: join these to the ones before");
    }
    lastChords = chords;
    chordNames.put(staves.size(), chords);
  }

  private void addLyrics(LunaParser.LyricsLineContext line) {
    if (staves.isEmpty() || lastChords != null) {
      throw CompileError.at(line, LyricsReader.AFTER_STAFF);
    }
    int staff = staves.size() - 1;
    if (!lyricsLines.containsKey(staff)) {
      lyricsLines.put(staff, new ArrayList<LunaParser.LyricsLineContext>());
    }
    lyricsLines.get(staff).add(line);
  }

  private void addPiano(LunaParser.PianoStaffContext piano) {
    int first = staves.size();
    staves.addAll(piano.staff());
    InstrumentName name = HeaderReader.instrumentName(piano.with());
    pianos.add(new PianoStaff(first, staves.size() - 1, name));
  }

  /** The chord names before a group are over its top staff */
  private void addGroup(LunaParser.StaffGroupContext group) {
    String kind = group.kind.getText();
    for (LunaParser.ScorePartContext part : group.scorePart()) {
      if (part.staffGroup() != null) {
        LunaParser.StaffGroupContext inner = part.staffGroup();
        throw CompileError.at(
            inner,
            "a \\new "
                + inner.kind.getText()
                + " inside a \\new "
                + kind
                + " is not supported: only \\new Staff { }, \\new PianoStaff << >> and chord names"
                + " are");
      }
    }
    int first = staves.size();
    read(group.scorePart());
    boolean joinsBarlines = group.kind.getType() == LunaLexer.STAFF_GROUP;
    InstrumentName name = HeaderReader.instrumentName(group.with());
    groups.add(new StaffGroup(first, staves.size() - 1, name, joinsBarlines));
  }
}
