package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import org.antlr.v4.runtime.Token;

/**
 * How the syllables look, by each \override LyricText.font-size = #2 in the lyrics before them,
 * where #1 is as usual and each step more or less is that of a \fontsize; and the same for
 * LyricText.font-series = #'bold and LyricText.font-shape = #'italic
 */
final class SyllableStyle {
  private static final int USUAL = 1;

  private static final String SIZE = "font-size";
  private static final List<String> PROPERTIES = Arrays.asList(SIZE, "font-series", "font-shape");

  /** The command of a \markup that does the same as each of these values */
  private static final Map<String, String> COMMANDS = new HashMap<String, String>();

  static {
    COMMANDS.put("font-series#'bold", "\\bold");
    COMMANDS.put("font-series#'medium", "\\normal-weight");
    COMMANDS.put("font-series#'normal", "\\normal-weight");
    COMMANDS.put("font-shape#'italic", "\\italic");
    COMMANDS.put("font-shape#'upright", "\\upright");
  }

  /** The last change of each of the PROPERTIES, without those that a \revert ended */
  private final Map<String, Token> always = new HashMap<String, Token>();

  /** The same after a \once, only for the next syllable */
  private final Map<String, Token> once = new HashMap<String, Token>();

  static boolean isFor(Token change) {
    return PROPERTIES.contains(property(change));
  }

  private static String property(Token change) {
    return change.getText().split("=")[0].trim().replaceFirst("(?s).*[.'\\s]", "");
  }

  void change(Token change) {
    String text = change.getText();
    String property = property(change);
    boolean isOnce = text.startsWith("\\once");
    if (text.contains("\\revert") && !isOnce && !text.contains("=")) {
      always.remove(property);
      return;
    }
    String value = DirectionRule.value(change);
    boolean isKnown =
        property.equals(SIZE)
            ? value.matches("#[-+]?\\d{1,2}")
            : COMMANDS.containsKey(property + value);
    if (text.contains("\\revert") || !isKnown) {
      throw CompileError.at(change, error(property));
    }
    (isOnce ? once : always).put(property, change);
    // Stops at a size that is too large
    style();
  }

  private static String error(String property) {
    String end = ", and \\revert LyricText." + property + " ends that";
    if (property.equals(SIZE)) {
      return "the size of syllables is a whole number, where 1 is as usual, as in \\override"
          + " LyricText.font-size = #2"
          + end;
    }
    String values = property.equals("font-series") ? "#'bold or #'medium" : "#'italic or #'upright";
    return "the "
        + property
        + " of syllables is "
        + values
        + ", as in \\override LyricText."
        + property
        + " = "
        + values.split(" ")[0]
        + end;
  }

  /** Of the next syllable */
  TextStyle style() {
    TextStyle style = new TextStyle();
    for (String property : PROPERTIES) {
      if (!once.containsKey(property) && !always.containsKey(property)) {
        continue;
      }
      Token change = once.containsKey(property) ? once.get(property) : always.get(property);
      String value = DirectionRule.value(change);
      if (property.equals(SIZE)) {
        int steps = Integer.parseInt(value.substring(1)) - USUAL;
        style = style.larger("#" + steps, change);
      } else {
        style = style.with(COMMANDS.get(property + value), change);
      }
    }
    return style;
  }

  void endOnce() {
    once.clear();
  }
}
