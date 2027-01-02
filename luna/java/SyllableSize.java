package luna;

import compiler.CompileError;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * How large the syllables are, by each \override LyricText.font-size = #2 in the lyrics before
 * them; #1 is as usual, and each step more or less is that of a \fontsize
 */
final class SyllableSize {
  private static final int USUAL = 1;

  private TextStyle always = new TextStyle();

  /** The same after a \once, only for the next syllable */
  private Optional<TextStyle> once = Optional.empty();

  static boolean isFor(Token change) {
    return change.getText().contains("font-size");
  }

  void change(Token change) {
    String text = change.getText();
    boolean isOnce = text.startsWith("\\once");
    if (text.contains("\\revert") && !isOnce && !text.contains("=")) {
      always = new TextStyle();
      return;
    }
    String value = text.contains("=") ? DirectionRule.value(change) : "";
    if (text.contains("\\revert") || !value.matches("#[-+]?\\d{1,2}")) {
      throw CompileError.at(
          change,
          "the size of syllables is a whole number, where 1 is as usual, as in \\override"
              + " LyricText.font-size = #2, and \\revert LyricText.font-size ends that");
    }
    int steps = Integer.parseInt(value.substring(1)) - USUAL;
    TextStyle style = new TextStyle().larger("#" + steps, change);
    if (isOnce) {
      once = Optional.of(style);
    } else {
      always = style;
    }
  }

  /** Of the next syllable */
  TextStyle style() {
    return once.orElse(always);
  }

  void endOnce() {
    once = Optional.empty();
  }
}
