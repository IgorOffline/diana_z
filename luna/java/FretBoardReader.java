package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import luna.FretDiagram.Barre;
import luna.FretDiagram.Dot;
import luna.Marking.NoteFinger;
import luna.Marking.NoteFret;
import luna.Music.Note;
import org.antlr.v4.runtime.Token;

/**
 * Makes the grids of a \new FretBoards { }, which finds its frets as a \new TabStaff does, except
 * for chords that have a common shape
 */
final class FretBoardReader {
  private static final int MOST_FINGERS = 4;

  private FretBoardReader() {}

  /**
   * The grid of each of these items: the common shape of a chord, or else where its notes are;
   * empty for what is no chord
   */
  static List<Optional<FretDiagram>> diagrams(LunaParser.ChordNamesContext ctx, List<Item> items) {
    StaffSetup settings = TabOption.ofFretBoards(Optional.ofNullable(ctx.with()));
    Tuning tuning = settings.tuning.get();
    List<Optional<FretDiagram>> diagrams = ChordShape.shapes(items, tuning);
    List<Item> others = new ArrayList<Item>();
    for (int i = 0; i < items.size(); i++) {
      if (items.get(i).isNote() && !diagrams.get(i).isPresent()) {
        others.add(items.get(i));
      }
    }
    TabReader.addFrets(others, settings);
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (item.isNote() && !diagrams.get(i).isPresent()) {
        Note note = (Note) item.event.get();
        Token at = item.marks.start.get();
        diagrams.set(i, Optional.of(diagram(note, tuning.stringCount(), at)));
      }
    }
    return diagrams;
  }

  /** The grid of a chord whose frets are found */
  private static FretDiagram diagram(Note note, int strings, Token at) {
    FretDiagram diagram = new FretDiagram(strings);
    diagram.fingers = "UnderString";
    // The strings from the highest one on
    TreeMap<Integer, NoteFret> played = new TreeMap<Integer, NoteFret>();
    for (NoteFret one : note.marks.noteFrets) {
      played.put(one.string, one);
    }
    for (int string = 1; string <= strings; string++) {
      if (!played.containsKey(string)) {
        diagram.muted.add(string);
        continue;
      }
      NoteFret place = played.get(string);
      if (place.fret == 0) {
        diagram.open.add(string);
        continue;
      }
      Optional<String> finger = finger(note, place.note, at);
      diagram.dots.add(new Dot.Builder().string(string).fret(place.fret).finger(finger).build());
    }
    addBarres(diagram, at);
    // Nothing else shows where a finger is
    boolean hasFingers = false;
    for (Dot dot : diagram.dots) {
      hasFingers = hasFingers || dot.finger.isPresent();
    }
    if (!hasFingers) {
      diagram.fingers = "Hidden";
    }
    return diagram;
  }

  /** The finger of this note, as in <c-3 e-2>1 or c4-1 */
  private static Optional<String> finger(Note note, int place, Token at) {
    int found = 0;
    boolean isOpen = false;
    for (NoteFinger one : note.marks.noteFingers) {
      if (one.note == place) {
        checkOne(found, at);
        found = one.finger;
        isOpen = isOpen || found == 0;
      }
    }
    if (note.pitches.size() == 1) {
      for (int finger : note.marks.fingers) {
        checkOne(found, at);
        found = finger;
        isOpen = isOpen || found == 0;
      }
    }
    if (isOpen) {
      throw CompileError.at(
          at,
          note.pitches.get(place) + " is on no open string: write its finger instead of the -0");
    }
    if (found > MOST_FINGERS) {
      throw CompileError.at(at, "the fingers of this chord are from 1 to 4, as in <c-3 e-2>1");
    }
    return found == 0 ? Optional.<String>empty() : Optional.of(String.valueOf(found));
  }

  private static void checkOne(int before, Token at) {
    if (before != 0) {
      throw CompileError.at(at, "a note has only one finger here, as in <c-3 e-2>1");
    }
  }

  /** A finger that is on several strings lies over all from the lowest to the highest of them */
  private static void addBarres(FretDiagram diagram, Token at) {
    for (int finger = 1; finger <= MOST_FINGERS; finger++) {
      int from = 0;
      int to = 0;
      int fret = 0;
      for (Dot dot : diagram.dots) {
        if (!dot.finger.equals(Optional.of(String.valueOf(finger)))) {
          continue;
        }
        if (fret != 0 && dot.fret != fret) {
          throw CompileError.at(
              at,
              "finger "
                  + finger
                  + " would be at fret "
                  + fret
                  + " and at fret "
                  + dot.fret
                  + " of this chord: write another one at one of them");
        }
        fret = dot.fret;
        to = to == 0 ? dot.string : to;
        from = dot.string;
      }
      if (from > to) {
        diagram.barres.add(new Barre.Builder().from(from).to(to).fret(fret).build());
      }
    }
  }

  /** Only what chooses a string or finger has a place in it */
  static void checkMarks(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (!Tree.has(mark.FINGER()) && !Tree.has(mark.STRING_NUMBER())) {
        throw CompileError.at(
            mark,
            "a \\new FretBoards has only fingers and strings at its notes, as in <c-3 e-2>1 or"
                + " <c\\5 e\\4>1: write this sign at a note of a staff");
      }
    }
  }
}
