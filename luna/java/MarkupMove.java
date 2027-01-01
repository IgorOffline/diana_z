package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/**
 * Reads the commands of a \markup that move words, \raise #1, \lower #1, \translate #'(1 . 2) and
 * \halign #-1, and \hspace #3, which is only some room
 */
final class MarkupMove {
  /** Each one with an example of it */
  private static final List<String> EXAMPLES =
      Arrays.asList(
          "\\hspace #3", "\\raise #1", "\\lower #1", "\\halign #-1", "\\translate #'(1 . 2)");

  private static final String NUMBER = "([-+]?(?:[0-9]+\\.?[0-9]*|\\.[0-9]+))";

  private static final Pattern DISTANCE = Pattern.compile("\\\\[a-z]+\\s*#" + NUMBER);

  /** #'(1 . 2), or #(cons 1 2) for the same */
  private static final Pattern PLACE =
      Pattern.compile(
          "\\\\translate\\s*#(?:'\\(\\s*"
              + NUMBER
              + "\\s+\\.|\\(\\s*cons\\s+"
              + NUMBER
              + ")\\s+"
              + NUMBER
              + "\\s*\\)");

  /** Farther than any page is wide, in staff spaces */
  private static final double MOST = 1000;

  private MarkupMove() {}

  /** Whether it is one of these, also when its number is not right */
  static boolean isCommand(String text) {
    return !example(text).isEmpty();
  }

  private static String example(String text) {
    String name = text.split("[\\s#]")[0];
    for (String example : EXAMPLES) {
      if (example.startsWith(name + " ")) {
        return example;
      }
    }
    return "";
  }

  /** The TextKind of diana_music for this command, such as Moved { right: 0, up: 100 } */
  static String kind(String text, Token token) {
    if (text.startsWith("\\translate")) {
      Matcher place = PLACE.matcher(text);
      if (!place.matches()) {
        throw mistake(text, token);
      }
      String right = place.group(place.start(1) < 0 ? 2 : 1);
      return moved(hundredths(right, text, token), hundredths(place.group(3), text, token));
    }
    Matcher distance = DISTANCE.matcher(text);
    if (!distance.matches()) {
      throw mistake(text, token);
    }
    long hundredths = hundredths(distance.group(1), text, token);
    if (text.startsWith("\\hspace")) {
      return "Space(" + hundredths + ")";
    }
    if (text.startsWith("\\halign")) {
      return "Aligned(" + hundredths + ")";
    }
    return moved(0, text.startsWith("\\lower") ? -hundredths : hundredths);
  }

  private static String moved(long right, long up) {
    return "Moved { right: " + right + ", up: " + up + " }";
  }

  private static long hundredths(String number, String text, Token token) {
    double value = Double.parseDouble(number);
    if (Math.abs(value) > MOST) {
      throw mistake(text, token);
    }
    return Math.round(value * 100);
  }

  private static CompileError mistake(String text, Token token) {
    String example = example(text);
    return CompileError.at(
        token,
        "a "
            + example.split(" ")[0]
            + " needs a # and how far after it, from -1000 to 1000, as in "
            + example);
  }
}
