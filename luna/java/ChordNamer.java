package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Sheet.ChordName;
import luna.Sheet.RaisedStep;
import org.antlr.v4.runtime.Token;

/**
 * Names a chord by its steps: m for a minor third, then its main step, the steps that are changed,
 * sus for a 2 or 4, and add for those that the main one does not lead to
 */
final class ChordNamer {
  private ChordNamer() {}

  /**
   * The name of this chord; the root of one that is not from a \chordmode is its lowest note
   *
   * @param style the \germanChords, for example, that the names of its notes follow
   */
  static ChordName name(Note chord, String style, Token at) {
    List<Pitch> pitches =
        chord.marks.namedNotes.isPresent() ? chord.marks.namedNotes.get() : sorted(chord.pitches);
    Pitch root = pitches.get(0);
    List<ChordStep> steps = new ArrayList<ChordStep>();
    for (Pitch pitch : pitches.subList(1, pitches.size())) {
      Optional<ChordStep> step = ChordStep.between(root, pitch);
      if (!step.isPresent()) {
        throw CompileError.at(
            at,
            "there is no name for this chord, whose lowest note is " + root + ", with " + pitch);
      }
      steps.add(step.get());
    }
    String[] named = NoteName.inChord(root, style, false);
    ChordName name =
        new ChordName.Builder()
            .root(Optional.of(named[0]))
            .accidental(Optional.of(named[1]))
            .build();
    if (chord.marks.namedBass.isPresent()) {
      String[] low = NoteName.inChord(chord.marks.namedBass.get(), style, true);
      name.bass = Optional.of(low[0]);
      name.bassAccidental = Optional.of(low[1]);
    }
    addSteps(name, steps);
    return name;
  }

  private static List<Pitch> sorted(List<Pitch> pitches) {
    List<Pitch> sorted = new ArrayList<Pitch>();
    for (Pitch pitch : pitches) {
      int at = sorted.size();
      while (at > 0 && ChordReader.isLower(pitch, sorted.get(at - 1))) {
        at--;
      }
      sorted.add(at, pitch);
    }
    return sorted;
  }

  /** Adds all but the root and the bass to the name */
  private static void addSteps(ChordName name, List<ChordStep> steps) {
    if (hasOwnName(name, steps)) {
      return;
    }
    List<ChordStep> added = new ArrayList<ChordStep>();
    List<ChordStep> suspended = new ArrayList<ChordStep>();
    for (int number = 2; number <= 4; number += 2) {
      Optional<ChordStep> step = ChordStep.find(steps, number);
      if (!step.isPresent()) {
        continue;
      }
      Optional<ChordStep> third = ChordStep.find(steps, 3);
      if (third.isPresent()) {
        added.add(third.get());
        ChordStep.removeAll(steps, 3);
      }
      suspended.add(0, step.get());
    }
    Optional<ChordStep> third = ChordStep.find(steps, 3);
    if (third.isPresent() && third.get().change == -1) {
      name.quality = "m";
    }
    Optional<ChordStep> found = mainStep(steps);
    List<ChordStep> stacked = new ArrayList<ChordStep>();
    splitUpper(steps, stacked, added);
    if (found.isPresent()) {
      ChordStep main = found.get();
      stacked.remove(main);
      added.remove(main);
      // 7, 9 and 11 are called 11
      if (main.number == 7 && main.change == 0 && areNaturalOverSeven(stacked)) {
        main = stacked.get(stacked.size() - 1);
        stacked.clear();
      }
      if (main.change != 0 || main.number != 3 && main.number != 5) {
        addStep(name, "", main);
      }
    }
    for (int i = 0; i < stacked.size(); i++) {
      ChordStep step = stacked.get(i);
      boolean isTop = i == stacked.size() - 1 && step.number > 5;
      if (step.change != 0 || isTop) {
        addStep(name, "", step);
      }
    }
    for (ChordStep step : suspended) {
      addStep(name, "sus", step);
    }
    for (ChordStep step : added) {
      addStep(name, "add", step);
    }
  }

  /** The chords that are not named by their steps */
  private static boolean hasOwnName(ChordName name, List<ChordStep> steps) {
    List<String> written = new ArrayList<String>();
    for (ChordStep step : steps) {
      written.add(step.toString());
    }
    String all = String.join(" ", written);
    if (all.equals("3 5+")) {
      name.quality = "+";
    } else if (all.equals("3- 5-")) {
      name.raised.add(RaisedStep.sign("Diminished"));
    } else if (all.equals("3- 5- 7-")) {
      name.raised.add(RaisedStep.sign("Diminished"));
      name.raised.add(RaisedStep.words("7"));
    } else if (all.equals("3- 5- 7")) {
      name.raised.add(RaisedStep.sign("HalfDiminished"));
    } else if (all.equals("3 5 7 9- 10- 11+ 13-")) {
      name.raised.add(RaisedStep.words("alt"));
    } else if (all.equals("5") || all.equals("5 8")) {
      name.raised.add(RaisedStep.words("5"));
    } else {
      return false;
    }
    return true;
  }

  /** The 7 when there is one, otherwise the 6, 5, 4 or 3 */
  private static Optional<ChordStep> mainStep(List<ChordStep> steps) {
    for (int number = 7; number >= 3; number--) {
      Optional<ChordStep> step = ChordStep.find(steps, number);
      if (step.isPresent()) {
        return step;
      }
    }
    return Optional.empty();
  }

  /** Those from step 5 on: the ones that are a third apart from the first on, and all others */
  private static void splitUpper(
      List<ChordStep> steps, List<ChordStep> stacked, List<ChordStep> others) {
    boolean isStacked = true;
    for (ChordStep step : steps) {
      if (step.number < 5) {
        continue;
      }
      if (!stacked.isEmpty() && step.number != stacked.get(stacked.size() - 1).number + 2) {
        isStacked = false;
      }
      if (isStacked) {
        stacked.add(step);
      } else {
        others.add(step);
      }
    }
  }

  /** Whether there is one over step 7, and none is raised or lowered */
  private static boolean areNaturalOverSeven(List<ChordStep> steps) {
    for (ChordStep step : steps) {
      if (step.change != 0) {
        return false;
      }
    }
    return !steps.isEmpty() && steps.get(steps.size() - 1).number > 7;
  }

  private static void addStep(ChordName name, String before, ChordStep step) {
    if (step.number == 7 && step.change == 1) {
      name.raised.add(RaisedStep.sign("MajorSeventh"));
    } else if (step.change == 0) {
      name.raised.add(RaisedStep.words(before + step.number));
    } else {
      name.raised.add(
          new RaisedStep.Builder()
              .before(before)
              .accidental(Optional.of(step.accidental()))
              .number(Optional.of("" + step.number))
              .build());
    }
  }
}
