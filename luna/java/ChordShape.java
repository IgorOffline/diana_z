package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * The common shapes of chords on a guitar, ukulele or mandolin, which a \new FretBoards shows for
 * the chords of a \chordmode, or for the same notes in any other way: c e g, and not e c g or c e g
 * c
 */
final class ChordShape {
  private static final List<String> ROOTS =
      Arrays.asList("c", "cis", "d", "ees", "e", "f", "fis", "g", "aes", "a", "bes", "b");

  /** Two names of one key, such as cis and des, have the same shapes; b sharp and the like none */
  private static final List<String> SHARPS = Arrays.asList("C", "D", "F", "G", "A");

  private static final List<String> FLATS = Arrays.asList("D", "E", "G", "A", "B");

  /** A \chordmode has its roots from c' to b' */
  private static final int OCTAVE = 4;

  /** Where a shape is looked for: at the chord itself, then an octave higher, then lower */
  private static final List<Integer> OCTAVES = Arrays.asList(0, 1, -1);

  /**
   * The kind of chord for the distances from its root to its other notes, each as steps and quarter
   * tones: 2/8 is a major third, and 2/6 a minor one
   */
  private static final Map<String, String> KINDS = new HashMap<String, String>();

  static {
    KINDS.put("2/8 4/14", "");
    KINDS.put("2/6 4/14", ":m");
    KINDS.put("2/8 4/16", ":aug");
    KINDS.put("2/6 4/12", ":dim");
    KINDS.put("2/6 4/12 6/18", ":dim7");
    KINDS.put("2/8 4/14 6/20", ":7");
    KINDS.put("2/8 4/14 6/22", ":maj7");
    KINDS.put("2/6 4/14 6/20", ":m7");
    KINDS.put("2/6 4/12 6/20", ":m7.5-");
    KINDS.put("2/6 4/14 6/22", ":m7+");
    KINDS.put("2/8 4/14 6/20 8/28", ":9");
    KINDS.put("2/8 4/14 6/20 8/26", ":7.9-");
    KINDS.put("2/8 4/14 5/18", ":6");
    KINDS.put("2/6 4/14 5/18", ":m6");
    KINDS.put("2/6 4/14 5/16", ":m6-");
    KINDS.put("1/4 4/14", ":sus2");
    KINDS.put("3/10 4/14", ":sus4");
    KINDS.put("3/10 4/14 6/20", ":7sus4");
  }

  private static final List<ShapeTable> TABLES =
      Arrays.asList(GuitarShape.table(), UkuleleShape.table(), MandolinShape.table());

  private ChordShape() {}

  /**
   * The common shape of each of these chords; empty for one that has none, and after a
   * \predefinedFretboardsOff
   */
  static List<Optional<FretDiagram>> shapes(List<Item> items, Tuning tuning) {
    List<Optional<FretDiagram>> shapes = new ArrayList<Optional<FretDiagram>>();
    Optional<ShapeTable> table = table(tuning);
    boolean isOn = true;
    for (Item item : items) {
      Optional<FretDiagram> shape = Optional.empty();
      if (item.tabChange.isPresent()) {
        isOn = isOn(item.tabChange.get());
      } else if (isOn && item.isNote()) {
        Token at = item.marks.start.get();
        shape = shape(tuning, table, (Note) item.event.get(), at);
      }
      shapes.add(shape);
    }
    return shapes;
  }

  /** Empty for strings that have no common shapes here; a violin has those of a mandolin */
  private static Optional<ShapeTable> table(Tuning tuning) {
    for (ShapeTable table : TABLES) {
      if (tuning.hasStringsOf(Tuning.of(table.tuning).get())) {
        return Optional.of(table);
      }
    }
    return Optional.empty();
  }

  static CompileError onlyInFretBoards(Token change) {
    return CompileError.at(
        change,
        change.getText()
            + " is only for a \\new FretBoards { }, which shows where the fingers of chords go");
  }

  private static boolean isOn(LunaParser.TabChangeContext change) {
    return Tree.has(change.SHAPES()) && change.SHAPES().getText().endsWith("On");
  }

  private static Optional<FretDiagram> shape(
      Tuning tuning, Optional<ShapeTable> table, Note note, Token at) {
    for (int octaves : OCTAVES) {
      Optional<FretDiagram> stored = StoredShape.find(tuning, note.pitches, octaves);
      if (stored.isPresent()) {
        checkMarks(note.marks, at);
        return stored;
      }
      if (table.isPresent() && note.pitches.get(0).octave + octaves == OCTAVE) {
        Optional<FretDiagram> common = common(table.get(), note, at);
        if (common.isPresent()) {
          return common;
        }
      }
    }
    return Optional.empty();
  }

  private static void checkMarks(MarkGroup marks, Token at) {
    if (!marks.noteFingers.isEmpty() || !marks.noteStrings.isEmpty()) {
      throw CompileError.at(
          at,
          "this chord has a common shape, which would take the place of its own fingers and"
              + " strings: write \\predefinedFretboardsOff before it");
    }
  }

  private static Optional<FretDiagram> common(ShapeTable table, Note note, Token at) {
    Optional<String> kind = kind(note.pitches);
    if (!kind.isPresent()) {
      return Optional.empty();
    }
    Pitch root = note.pitches.get(0);
    int key = Math.floorMod(root.quarterTones() - lowestC().quarterTones(), 24) / 2;
    String name = ROOTS.get(key) + kind.get();
    Optional<String> shape = table.shape(name);
    Optional<String> proposal = table.proposal(name);
    if (!shape.isPresent() && !proposal.isPresent()) {
      return Optional.empty();
    }
    checkMarks(note.marks, at);
    if (proposal.isPresent()) {
      throw CompileError.at(
          at,
          "this chord has no common shape here: write one before the first score, such as "
              + StoredShape.COMMAND
              + "\\chordmode { "
              + NoteName.written(root, at)
              + kind.get()
              + " } #"
              + table.tuning
              + " \""
              + proposal.get()
              + "\"");
    }
    FretDiagram diagram = DiagramReader.readTerse(shape.get(), at);
    diagram.fingers = "UnderString";
    return Optional.of(diagram);
  }

  /** a c' e' -> :m, and nothing after the root for c' e' g'; empty for any other chord */
  private static Optional<String> kind(List<Pitch> pitches) {
    Pitch root = pitches.get(0);
    boolean isRoot =
        root.accidental.equals("Natural")
            || root.accidental.equals("Sharp") && SHARPS.contains(root.letter)
            || root.accidental.equals("Flat") && FLATS.contains(root.letter);
    if (!isRoot) {
      return Optional.empty();
    }
    String kind = "";
    for (int i = 1; i < pitches.size(); i++) {
      Pitch pitch = pitches.get(i);
      // With the steps, as b' d'' f'' is a chord here and b' d'' eis'' is not
      int steps = pitch.steps() - root.steps();
      int quarterTones = pitch.quarterTones() - root.quarterTones();
      kind += (i > 1 ? " " : "") + steps + "/" + quarterTones;
    }
    return Optional.ofNullable(KINDS.get(kind));
  }

  private static Pitch lowestC() {
    return new Pitch.Builder().letter("C").accidental("Natural").octave(0).build();
  }
}
