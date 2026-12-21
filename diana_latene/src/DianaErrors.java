package diana;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.misc.Interval;

/** How Diana words the characters its lexer cannot use */
public final class DianaErrors {

  private DianaErrors() {}

  private static final String ALLOWED = "only lowercase a-z, digits 0-9 and '_' are allowed";
  private static final String ALLOWED_CODE =
      "only lowercase a-z, digits 0-9 and '_' are allowed, plus ':' and ',' in call arguments";

  /** Explains which character the lexer could not use, pointing at that exact character */
  public static CompileError lexerError(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (charAt(in, start).equals("{") || charAt(in, start).equals("<")) {
      return new CompileError(
          line,
          col,
          "character "
              + show(charAt(in, start))
              + " is not allowed: music and scores are written in a .luna file, not in .diana");
    }
    if (charAt(in, start).matches("[0-9]")) {
      return new CompileError(
          line,
          col,
          "a number needs a type suffix, like 10_i32, 1_250_u32 or 30d0_f32 (d is the decimal"
              + " point)");
    }
    if (!charAt(in, start).equals("\"")) {
      return new CompileError(
          line, col, "character " + show(charAt(in, start)) + " is not allowed: " + ALLOWED_CODE);
    }

    // A color: "..." followed by _hex, with something other than six digits or A-F inside
    int close = start + 1;
    while (close < in.size() && !charAt(in, close).matches("[\"\r\n]")) {
      close++;
    }
    if (close + 4 < in.size()
        && charAt(in, close).equals("\"")
        && in.getText(Interval.of(close + 1, close + 4)).equals("_hex")) {
      return new CompileError(
          line, col, "a color is six digits 0-9 or uppercase A-F, like \"CBA6F7\"_hex");
    }

    // A string: find the first character that breaks "[a-z0-9_]*"_str (strings are one line)
    int i = start + 1;
    while (i < in.size() && charAt(in, i).matches("[a-z0-9_]")) {
      i++;
    }
    int at = col + (i - start);
    if (i >= in.size() || charAt(in, i).matches("[\r\n]")) {
      return new CompileError(
          line, col, "unterminated string: strings are written \"...\"_str on one line");
    }
    if (charAt(in, i).equals("\"")) {
      return new CompileError(line, at, "a string must end with \"_str");
    }
    return new CompileError(
        line, at, "character " + show(charAt(in, i)) + " is not allowed in a string: " + ALLOWED);
  }
}
