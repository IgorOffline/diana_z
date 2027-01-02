package luna;

import compiler.CompileError;
import java.util.Optional;
import luna.Marking.TextPart;
import org.antlr.v4.runtime.Token;

/** What the commands of a \markup say about the words after them; each change makes another one */
final class TextStyle {
  /** Of the size: letters at most four times as large as usual, or as small */
  private static final int MOST_STEPS = 12;

  /** That of a finger over a note, next to usual words */
  private static final int FINGER_SIZE = -5;

  private boolean isBold;

  private boolean isItalic;

  boolean isDynamic;

  /** Whether the words are in letters of dynamics until a \normal-text, also after an \italic */
  boolean isLoudness;

  /**
   * Whether the words are in the digits of fingers, of any size, for which bold and italic change
   * nothing
   */
  boolean isFinger;

  boolean isSmallCapitals;

  int size;

  /** That of a \with-color, such as Color::new(..) */
  Optional<String> color = Optional.empty();

  /** How many steps farther than usual lines and words are apart, which only \fontsize changes */
  int distance;

  /** That of the words of a \tempo, which are bold */
  static TextStyle ofTempo() {
    TextStyle style = new TextStyle();
    style.isBold = true;
    return style;
  }

  /** That of the words in a \new Dynamics, which are italic */
  static TextStyle ofDynamics() {
    TextStyle style = new TextStyle();
    style.isItalic = true;
    return style;
  }

  /** That of the words of a dynamic, which are in letters such as those of f */
  static TextStyle ofLoudness() {
    TextStyle style = new TextStyle();
    style.isDynamic = true;
    style.isLoudness = true;
    return style;
  }

  private TextStyle copy() {
    TextStyle style = new TextStyle();
    style.isBold = isBold;
    style.isItalic = isItalic;
    style.isDynamic = isDynamic;
    style.isLoudness = isLoudness;
    style.isFinger = isFinger;
    style.isSmallCapitals = isSmallCapitals;
    style.size = size;
    style.distance = distance;
    style.color = color;
    return style;
  }

  /** The same with one more command, such as \bold; the last one of a kind counts */
  TextStyle with(String command, Token token) {
    return with(copy(), command, token);
  }

  // The style is a copy of this one, which the command changes
  private TextStyle with(TextStyle style, String command, Token token) {
    switch (command) {
      case "\\bold":
        style.isBold = !isLoudness;
        style.isDynamic = isLoudness;
        return style;
      case "\\normal-text":
        style.isBold = false;
        style.isItalic = false;
        style.isDynamic = false;
        style.isLoudness = false;
        style.isFinger = false;
        style.isSmallCapitals = false;
        return style;
      case "\\normal-weight":
        style.isBold = false;
        return style;
      case "\\italic":
        style.isItalic = !isLoudness;
        style.isDynamic = isLoudness;
        return style;
      case "\\upright":
        style.isItalic = false;
        return style;
      case "\\dynamic":
        style.isBold = false;
        style.isItalic = false;
        style.isDynamic = true;
        style.isFinger = false;
        return style;
      case "\\number":
        style.isDynamic = false;
        style.isFinger = true;
        return style;
      case "\\finger":
        style.isDynamic = false;
        style.isFinger = true;
        style.size = FINGER_SIZE;
        return style;
      case "\\smallCaps":
      case "\\caps":
        style.isSmallCapitals = true;
        return style;
      case "\\teeny":
        return withSize(-3);
      case "\\tiny":
        return withSize(-2);
      case "\\small":
        return withSize(-1);
      case "\\normalsize":
        return withSize(0);
      case "\\large":
        return withSize(1);
      case "\\huge":
        return withSize(2);
      case "\\larger":
        return larger("#1", token);
      case "\\smaller":
        return larger("#-1", token);
      case "\\sans":
      case "\\typewriter":
        throw CompileError.at(
            token, "a " + command + " is not supported: there is only one font for words");
      default:
        throw CompileError.at(
            token,
            command
                + " is not supported in a \\markup: use \\bold, \\italic, \\dynamic, \\finger,"
                + " \\number, \\normal-weight, \\normal-text, \\upright, \\smallCaps, \\teeny,"
                + " \\tiny, \\small, \\normalsize, \\large, \\huge, \\smaller, \\larger, \\fontsize"
                + " #3, \\super, \\sub, \\underline, \\with-color \"red\", \\box, \\rounded-box,"
                + " \\circle, \\parenthesize, \\left-align, \\center-align, \\right-align, \\halign"
                + " #-1, \\hspace #3, \\raise #1, \\lower #1, \\translate #'(1 . 2), \\line,"
                + " \\concat, \\column, \\left-column, \\center-column or \\right-column, or signs"
                + " such as \\sharp, \\flat, \\note { 4. } #1 and \\musicglyph \"scripts.segno\"");
    }
  }

  TextStyle withColor(MarkupCommand command) {
    TextStyle style = copy();
    style.color = Optional.of(ColorName.rust(command.text, command.token));
    return style;
  }

  private TextStyle withSize(int other) {
    TextStyle style = copy();
    style.size = other;
    return style;
  }

  /** The same, larger by the steps in a #3, or smaller with a #-3 */
  TextStyle larger(String steps, Token token) {
    if (!steps.matches("#-?\\d{1,2}")) {
      throw CompileError.at(
          token,
          "a \\fontsize needs a # and a whole number after it, as in \\fontsize #3 or \\fontsize"
              + " #-2");
    }
    int more = Integer.parseInt(steps.substring(1));
    checkSize(size + more, token);
    TextStyle style = withSize(size + more);
    style.distance = distance + more;
    return style;
  }

  /** That of words after a \super or \sub */
  TextStyle forRaised(Token token) {
    checkSize(size - 3, token);
    return withSize(size - 3);
  }

  TextStyle forSmallCapital(Token token) {
    checkSize(size - 2, token);
    return withSize(size - 2);
  }

  private static void checkSize(int size, Token token) {
    if (Math.abs(size) > MOST_STEPS) {
      throw CompileError.at(
          token,
          "these words would be "
              + Math.abs(size)
              + " steps "
              + (size > 0 ? "larger" : "smaller")
              + " than usual: at most "
              + MOST_STEPS
              + " can be drawn");
    }
  }

  TextPart part(String words) {
    return new TextPart.Builder()
        .words(words)
        .isBold(isBold)
        .isItalic(isItalic)
        .isDynamic(isDynamic)
        .size(size)
        .build()
        .finger(isFinger)
        .colored(color);
  }
}
