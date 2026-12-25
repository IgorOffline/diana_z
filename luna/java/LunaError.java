package luna;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.Token;

/** How Luna explains the characters and words it cannot use: inside music, and between blocks */
public final class LunaError implements CompileError.LexerErrors {

  /** What comes after something that music cannot have */
  static final String NOT_IN_MUSIC =
      " is not allowed in music: write notes like d4 fis8. bes'2~, slurs like d4( e), dynamics like"
          + " d4\\p or d4\\< e\\!, articulations like d4-. or d4->, fermatas like d4\\fermata,"
          + " chords like <c e g>4, rests like r4, bar checks |, \\tempo 4 = 90, \\key d \\major,"
          + " \\clef bass, \\time 3/4, \\repeat unfold 2 { },"
          + " \\repeat volta 2 { } \\alternative { { } { } }, \\tuplet 3/2 { } or \\relative { },"
          + " and close with }";

  /**
   * Stops at the first word that Luna does not know, or at a comment that never ends, before the
   * parser stumbles over what follows
   */
  static void refuseUnusable(CommonTokenStream tokens) {
    tokens.fill();
    for (Token token : tokens.getTokens()) {
      if (token.getType() == LunaLexer.WORD) {
        throw CompileError.at(token, "'" + token.getText() + "'" + NOT_IN_MUSIC);
      }
      if (token.getType() == LunaLexer.UNCLOSED_COMMENT) {
        throw CompileError.at(token, "this %{ comment never ends: close it with %}");
      }
    }
  }

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (lexer._mode != Lexer.DEFAULT_MODE) {
      String c = start < in.size() ? show(charAt(in, start)) : "the end of the file";
      return new CompileError(line, col, c + NOT_IN_MUSIC);
    }
    return new CompileError(
        line,
        col,
        "character "
            + show(charAt(in, start))
            + " is not allowed: a .luna file holds music name { ... } and score name << ... >>,"
            + " with names in lowercase a-z, digits 0-9 and '_'");
  }
}
