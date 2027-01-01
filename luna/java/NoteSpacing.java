package luna;

import compiler.CompileError;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/**
 * How far apart the notes of a score are, by each \override Score.SpacingSpanner.spacing-increment
 * = #1.5 or Score.SpacingSpanner.shortest-duration-space = #3 at the start of it
 */
public final class NoteSpacing {
  private static final String SIGN = "Score.SpacingSpanner";
  private static final String SHORTEST = "shortest-duration-space";
  private static final String STEP = "spacing-increment";
  private static final Pattern VALUE = Pattern.compile("#?([0-9]{1,3}(?:\\.[0-9]*)?|\\.[0-9]+)");
  private static final double MOST = 100;

  /** Both in hundredths: how many steps the shortest notes have, and how long a step is */
  int shortest = 200;

  int step = 120;

  private Optional<Token> first = Optional.empty();

  static boolean has(String sign, String property) {
    return sign.equals(SIGN) && (property.equals(SHORTEST) || property.equals(STEP));
  }

  static boolean has(Token change) {
    return change.getText().contains(SIGN);
  }

  /** Stops at a value that it cannot have */
  static void check(Token change) {
    if (!has(change)) {
      return;
    }
    String name = DirectionRule.name(change);
    if (!name.equals("\\override")) {
      throw CompileError.at(
          change,
          "the spacing of a score is the same from its start to its end: write only an \\override,"
              + " and that at the start");
    }
    Matcher value = VALUE.matcher(DirectionRule.value(change));
    if (!value.matches() || Double.parseDouble(value.group(1)) > MOST) {
      boolean isStep = change.getText().contains(STEP);
      throw CompileError.at(
          change,
          (isStep
                  ? "this is how much more room a note has for each time that it is twice as long,"
                      + " in spaces between staff lines: usually 1.2, as in \\override "
                  : "this is how much room the shortest notes have, in steps of the"
                      + " spacing-increment: usually 2, as in \\override ")
              + SIGN
              + (isStep ? "." + STEP + " = #1.5" : "." + SHORTEST + " = #3")
              + ", and at most 100");
    }
  }

  /** Stops at the first one in music without a score */
  void checkNone() {
    if (first.isPresent()) {
      throw CompileError.at(
          first.get(),
          "this is the spacing of a whole score: write it in a staff of a score << >>, as music"
              + " alone has none");
    }
  }

  /**
   * Adds one that is at this tick of the score
   *
   * @param position how many ticks after the start of the music it is
   */
  void add(Token change, int position) {
    if (position != 0) {
      throw CompileError.at(
          change,
          "the spacing of a score is the same from its start to its end: write this before the"
              + " first note");
    }
    Matcher value = VALUE.matcher(DirectionRule.value(change));
    value.matches();
    int hundredths = (int) Math.round(100 * Double.parseDouble(value.group(1)));
    if (!first.isPresent()) {
      first = Optional.of(change);
    }
    if (change.getText().contains(STEP)) {
      step = hundredths;
    } else {
      shortest = hundredths;
    }
  }
}
