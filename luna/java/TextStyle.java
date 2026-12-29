package luna;

import compiler.CompileError;
import luna.Music.TextPart;
import org.antlr.v4.runtime.Token;

/** What the commands of a \markup say about the words after them; it never changes */
final class TextStyle {
  final boolean isBold;

  final boolean isItalic;

  final boolean isDynamic;

  final int size;

  /** That of plain words */
  TextStyle() {
    this(false, false, false, 0);
  }

  private TextStyle(boolean isBold, boolean isItalic, boolean isDynamic, int size) {
    this.isBold = isBold;
    this.isItalic = isItalic;
    this.isDynamic = isDynamic;
    this.size = size;
  }

  /** The same with one more command, such as \bold; the last one of a kind counts */
  TextStyle with(String command, Token token) {
    switch (command) {
      case "\\bold":
        return new TextStyle(true, isItalic, false, size);
      case "\\medium":
        return new TextStyle(false, isItalic, isDynamic, size);
      case "\\italic":
        return new TextStyle(isBold, true, false, size);
      case "\\upright":
        return new TextStyle(isBold, false, isDynamic, size);
      case "\\dynamic":
        return new TextStyle(false, false, true, size);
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
      default:
        throw CompileError.at(
            token,
            command
                + " is not supported in a \\markup: use \\bold, \\italic, \\dynamic, \\medium,"
                + " \\upright, \\tiny, \\small, \\normalsize, \\large or \\huge");
    }
  }

  private TextStyle withSize(int other) {
    return new TextStyle(isBold, isItalic, isDynamic, other);
  }

  boolean isThatOf(TextPart part) {
    boolean isSameFont =
        isBold == part.isBold && isItalic == part.isItalic && isDynamic == part.isDynamic;
    return isSameFont && size == part.size;
  }

  TextPart part(String words) {
    return new TextPart(words, isBold, isItalic, isDynamic, size);
  }
}
