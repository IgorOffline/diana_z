package luna;

import java.util.List;
import java.util.Optional;
import luna.Music.Interval;
import luna.Music.Pitch;

/** A note of a chord by its step above the root, which is step 1: the 5- of c:7.5- is Gb */
final class ChordStep {
  /** The highest one that a \chordmode can name */
  static final int MAX = 13;

  /** The semitones from the root to the steps 1 to 7; the step 7 of a chord is the minor one */
  private static final int[] SEMITONES = {0, 2, 4, 5, 7, 9, 10};

  final int number;

  /** 1 when it is raised by a semitone, as in 5+, -1 when it is lowered, 0 when it is neither */
  final int change;

  private ChordStep(int number, int change) {
    this.number = number;
    this.change = change;
  }

  /** Names each value as it is given, so that two of one type cannot trade places */
  static final class Builder {
    private Optional<Integer> number = Optional.empty();
    private Optional<Integer> change = Optional.empty();

    Builder number(int number) {
      this.number = Optional.of(number);
      return this;
    }

    Builder change(int change) {
      this.change = Optional.of(change);
      return this;
    }

    ChordStep build() {
      if (!number.isPresent() || !change.isPresent()) {
        throw new IllegalStateException("a ChordStep needs its number and change");
      }
      return new ChordStep(number.get(), change.get());
    }
  }

  /** That of a note over this root; empty when it is changed by a quarter tone, or by too much */
  static Optional<ChordStep> between(Pitch root, Pitch pitch) {
    int steps = pitch.steps() - root.steps();
    int quarterTones = pitch.quarterTones() - root.quarterTones() - 2 * semitones(steps);
    if (quarterTones % 2 != 0 || Math.abs(quarterTones) > Music.MOST_QUARTER_TONES) {
      return Optional.empty();
    }
    return Optional.of(new ChordStep.Builder().number(steps + 1).change(quarterTones / 2).build());
  }

  /** The step 14 is the major one, as only the 7 itself is the minor one */
  private static int semitones(int steps) {
    int usual = SEMITONES[Math.floorMod(steps, 7)] + 12 * Math.floorDiv(steps, 7);
    return steps > 6 && steps % 7 == 6 ? usual + 1 : usual;
  }

  /** The diana_music Accidental in front of its number */
  String accidental() {
    if (change == 0) {
      return "Natural";
    }
    return (change == 2 || change == -2 ? "Double" : "") + (change > 0 ? "Sharp" : "Flat");
  }

  static void removeAll(List<ChordStep> steps, int number) {
    Optional<ChordStep> step = find(steps, number);
    while (step.isPresent()) {
      steps.remove(step.get());
      step = find(steps, number);
    }
  }

  /** How far it is above the root */
  Interval interval() {
    int steps = number - 1;
    return Interval.ofSemitones(steps, semitones(steps) + change);
  }

  /** The step with this number, if any */
  static Optional<ChordStep> find(List<ChordStep> steps, int number) {
    for (ChordStep step : steps) {
      if (step.number == number) {
        return Optional.of(step);
      }
    }
    return Optional.empty();
  }

  /** 5, 5+ or 5-, as it is written, and 5++ for one that no \chordmode can write */
  @Override
  public String toString() {
    if (change == 0) {
      return "" + number;
    }
    String sign = change > 0 ? "+" : "-";
    return number + (Math.abs(change) == 1 ? sign : sign + sign);
  }
}
