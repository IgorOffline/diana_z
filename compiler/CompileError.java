package compiler;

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

  public CompileError(String message) {
    this("", message);
  }

  public CompileError(int line, int col, String message) {
    this(line + ":" + (col + 1) + ": ", message);
  }

  private CompileError(String position, String text) {
    super(position + text);
    this.position = position;
    this.text = text;
  }

  /** The message without its position */
  public String text() {
    return text;
  }

  /** Another message at the same position */
  public CompileError withText(String other) {
    return new CompileError(position, other);
  }

  public static CompileError at(Token token, String message) {
    return new CompileError(token.getLine(), token.getCharPositionInLine(), message);
  }

  public static CompileError at(ParserRuleContext ctx, String message) {
    return at(ctx.start, message);
  }

  /** Explains a character the lexer could not use: each language words this its own way */
  public interface LexerErrors {
    CompileError explain(Lexer lexer, int line, int col);
  }

  /**
   * Stops the lexer and parser at the first error instead of printing it and carrying on; lexer
   * errors are worded by the language's own `lexerErrors`
   */
  public static BaseErrorListener listener(LexerErrors lexerErrors) {
    return new FirstErrorListener(lexerErrors);
  }

  private static class FirstErrorListener extends BaseErrorListener {

    private final LexerErrors lexerErrors;

    FirstErrorListener(LexerErrors lexerErrors) {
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
      throw new CompileError(line, col, msg);
    }
  }

  /** The character at index i of the input */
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
