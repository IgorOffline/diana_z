package luna;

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
    return kind() != null
        && (text.equals("\\line") || text.equals("\\concat") || text.endsWith("column"));
  }

  /** The diana_music TextKind that it makes of what is after it; null when it is only a style */
  String kind() {
    switch (text) {
      case "\\line":
        return "Line";
      case "\\concat":
        return "Joined";
      case "\\column":
        return "Column";
      case "\\left-column":
        return "LeftColumn";
      case "\\center-column":
        return "CenterColumn";
      case "\\right-column":
        return "RightColumn";
      case "\\box":
        return "Box";
      case "\\rounded-box":
        return "RoundedBox";
      case "\\circle":
        return "Circle";
      case "\\parenthesize":
        return "Parentheses";
      case "\\center-align":
        return "Centered";
      case "\\underline":
        return "Underline";
      case "\\super":
        return "Raised";
      case "\\sub":
        return "Lowered";
      default:
        return null;
    }
  }
}
