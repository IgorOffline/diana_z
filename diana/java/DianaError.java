package diana;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.misc.Interval;

/** How Diana words the characters its lexer cannot use */
public final class DianaError implements CompileError.LexerErrorWording {

  private static final String ALLOWED_CODE =
      "only lowercase a-z, digits 0-9 and '_' are allowed, plus ':' and ',' in functions and"
          + " calls, '-' right before a number, and '?' at the end of a name";

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (charAt(in, start).equals("{") || charAt(in, start).equals("<")) {
      return new CompileError.Builder()
          .line(line)
          .col(col)
          .message(
              "character "
                  + show(charAt(in, start))
                  + " is not allowed: music and scores are written in a .luna file, not in .diana")
          .build();
    }
    if (start + 1 < in.size() && in.getText(Interval.of(start, start + 1)).equals("//")) {
      return new CompileError.Builder()
          .line(line)
          .col(col)
          .message("a comment goes on a line of its own")
          .build();
    }
    if (!charAt(in, start).equals("\"")) {
      return new CompileError.Builder()
          .line(line)
          .col(col)
          .message("character " + show(charAt(in, start)) + " is not allowed: " + ALLOWED_CODE)
          .build();
    }

    // A color: "..." followed by _hex, with something other than six digits or A-F inside
    int close = start + 1;
    while (close < in.size() && !charAt(in, close).matches("[\"\r\n]")) {
      close++;
    }
    if (close + 4 < in.size()
        && charAt(in, close).equals("\"")
        && in.getText(Interval.of(close + 1, close + 4)).equals("_hex")) {
      return new CompileError.Builder()
          .line(line)
          .col(col)
          .message("a color is six digits 0-9 or uppercase A-F, like \"CBA6F7\"_hex")
          .build();
    }

    // A string: "..."_str on one line, and close is where its next quote or the end of the line is
    if (close >= in.size() || !charAt(in, close).equals("\"")) {
      return new CompileError.Builder()
          .line(line)
          .col(col)
          .message("unterminated string: strings are written \"...\"_str on one line")
          .build();
    }
    return new CompileError.Builder()
        .line(line)
        .col(col + (close - start))
        .message("a string must end with \"_str, and cannot have a \" inside")
        .build();
  }
}
