package luna;

import compiler.CompileError;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/**
 * How the rehearsal marks with a number are written, by a \set Score.rehearsalMarkFormatter =
 * #format-mark-box-letters in any staff of a score: as letters or numbers, and with what around
 * them
 */
final class MarkFormat {
  static final String NAME = "Score.rehearsalMarkFormatter";

  private static final Pattern VALUE =
      Pattern.compile("#format-mark-(?:(box|circle)-)?(letters|alphabet|numbers|barnumbers)");

  private MarkFormat() {}

  static boolean is(Token change) {
    return SignLook.name(change).endsWith("rehearsalMarkFormatter");
  }

  /** Stops at one that is not for the whole score, or that has another value */
  static void check(Token change) {
    boolean isUnset = DirectionRule.name(change).equals("\\unset");
    if (isUnset) {
      throw CompileError.at(
          change,
          "without this there are no rehearsal marks at all: for letters without a box write \\set "
              + NAME
              + " = #format-mark-letters");
    }
    boolean isForScore = SignLook.name(change).equals(NAME);
    if (!isForScore || !VALUE.matcher(DirectionRule.value(change)).matches()) {
      throw CompileError.at(
          change,
          "this is how all staves write their rehearsal marks: as letters, as the alphabet with an"
              + " I, as numbers or as barnumbers, and each of them also in a box or circle, as in"
              + " \\set "
              + NAME
              + " = #format-mark-box-letters");
    }
  }

  static boolean isBarNumber(Token change) {
    return value(change).group(2).equals("barnumbers");
  }

  /** What is new in diana_music: MarkFormat::new(MarkFigure::Letters, MarkFrame::Box) */
  static String rust(Token change) {
    Matcher value = value(change);
    String frame = capital(Optional.ofNullable(value.group(1)).orElse("none"));
    String figures = isBarNumber(change) ? "Numbers" : capital(value.group(2));
    return "MarkFormat::new(MarkFigure::" + figures + ", MarkFrame::" + frame + ")";
  }

  private static Matcher value(Token change) {
    Matcher value = VALUE.matcher(DirectionRule.value(change));
    value.matches();
    return value;
  }

  private static String capital(String word) {
    return Character.toUpperCase(word.charAt(0)) + word.substring(1);
  }
}
