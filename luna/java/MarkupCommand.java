package luna;

import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** A command of a \markup such as \box, or the #3 after a \fontsize, and the token it is in */
final class MarkupCommand {
  final String text;
  final Token token;

  MarkupCommand(String text, Token token) {
    this.text = text;
    this.token = token;
  }

  /** Whether it takes all that is in the braces after it, instead of one after another */
  boolean isForList() {
    return kind().isPresent()
        && (text.equals("\\line") || text.equals("\\concat") || text.endsWith("column"));
  }

  /** The diana_music TextKind that it makes of what is after it; empty when it is only a style */
  Optional<String> kind() {
    if (MarkupMove.isCommand(text)) {
      return Optional.of(MarkupMove.kind(text, token));
    }
    return wordKind();
  }

  private Optional<String> wordKind() {
    switch (text) {
      case "\\line":
        return Optional.of("Line");
      case "\\concat":
        return Optional.of("Joined");
      case "\\column":
        return Optional.of("Column");
      case "\\left-column":
        return Optional.of("LeftColumn");
      case "\\center-column":
        return Optional.of("CenterColumn");
      case "\\right-column":
        return Optional.of("RightColumn");
      case "\\box":
        return Optional.of("Box");
      case "\\rounded-box":
        return Optional.of("RoundedBox");
      case "\\whiteout":
        return Optional.of("Whiteout");
      case "\\circle":
        return Optional.of("Circle");
      case "\\parenthesize":
        return Optional.of("Parentheses");
      case "\\center-align":
        return Optional.of("Centered");
      case "\\left-align":
        return Optional.of("Aligned(-100)");
      case "\\right-align":
        return Optional.of("Aligned(100)");
      case "\\underline":
        return Optional.of("Underline");
      case "\\super":
        return Optional.of("Raised");
      case "\\sub":
        return Optional.of("Lowered");
      default:
        return Optional.empty();
    }
  }
}
