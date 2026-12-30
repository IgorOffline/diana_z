package compiler;

import java.util.Optional;
import org.antlr.v4.runtime.BaseErrorListener;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.RecognitionException;
import org.antlr.v4.runtime.Recognizer;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.misc.Interval;

/** A Diana or Luna error at a source position: reported as `line:col: message` */
public class CompileError extends RuntimeException {

  private final String position;
  private final String text;

  /** Both 0 without a position; the column also starts at 1 */
  private final int line;

  private final int column;

  public CompileError(String message) {
    this(0, 0, "", message);
  }

  private CompileError(int line, int col, String message) {
    this(line, col + 1, line + ":" + (col + 1) + ": ", message);
  }

  /** Names each value as it is given, so that two of one type cannot trade places */
  public static final class Builder {
    private Optional<Integer> line = Optional.empty();
    private Optional<Integer> col = Optional.empty();
    private Optional<String> message = Optional.empty();

    public Builder line(int line) {
      this.line = Optional.of(line);
      return this;
    }

    public Builder col(int col) {
      this.col = Optional.of(col);
      return this;
    }

    public Builder message(String message) {
      this.message = Optional.of(message);
      return this;
    }

    public CompileError build() {
      if (!line.isPresent() || !col.isPresent() || !message.isPresent()) {
        throw new IllegalStateException("a CompileError needs its line, col and message");
      }
      return new CompileError(line.get(), col.get(), message.get());
    }
  }

  private CompileError(int line, int column, String position, String text) {
    super(position + text);
    this.line = line;
    this.column = column;
    this.position = position;
    this.text = text;
  }

  public String text() {
    return text;
  }

  public CompileError withText(String other) {
    return new CompileError(line, column, position, other);
  }

  public boolean isBetween(Token first, Token last) {
    boolean isBefore =
        line < first.getLine()
            || (line == first.getLine() && column <= first.getCharPositionInLine());
    boolean isAfter =
        line > last.getLine()
            || (line == last.getLine() && column > last.getCharPositionInLine() + 1);
    return !isBefore && !isAfter;
  }

  public static CompileError at(Token token, String message) {
    return new CompileError.Builder()
        .line(token.getLine())
        .col(token.getCharPositionInLine())
        .message(message)
        .build();
  }

  public static CompileError at(ParserRuleContext ctx, String message) {
    return at(ctx.start, message);
  }

  /** Explains a character the lexer could not use: each language words this its own way */
  public interface LexerErrorWording {
    CompileError explain(Lexer lexer, int line, int col);
  }

  /**
   * Stops the lexer and parser at the first error instead of printing it and carrying on; lexer
   * errors are worded by the language's own `lexerErrors`
   */
  public static BaseErrorListener listener(LexerErrorWording lexerErrors) {
    return new FirstErrorListener(lexerErrors);
  }

  private static class FirstErrorListener extends BaseErrorListener {

    private final LexerErrorWording lexerErrors;

    FirstErrorListener(LexerErrorWording lexerErrors) {
      this.lexerErrors = lexerErrors;
    }

    @Override
    public void syntaxError(
        Recognizer<?, ?> recognizer,
        Object offendingSymbol,
        int line,
        int col,
        String msg,
        RecognitionException e) {
      if (recognizer instanceof Lexer) {
        throw lexerErrors.explain((Lexer) recognizer, line, col);
      }
      throw new CompileError.Builder().line(line).col(col).message(msg).build();
    }
  }

  public static String charAt(CharStream in, int i) {
    return in.getText(Interval.of(i, i));
  }

  /** 'x', or U+XXXX for characters you cannot see (spaces, tabs, a BOM, ...) */
  public static String show(String c) {
    int cp = c.codePointAt(0);
    boolean isInvisible =
        Character.isISOControl(cp)
            || Character.isWhitespace(cp)
            || Character.isSpaceChar(cp)
            || Character.getType(cp) == Character.FORMAT;
    if (isInvisible) {
      return String.format("U+%04X", cp);
    }
    return "'" + c + "'";
  }
}
