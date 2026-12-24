package luna;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.Lexer;

/** How Luna words the characters its lexer cannot use: inside music, and between blocks */
public final class LunaError implements CompileError.LexerErrors {

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (lexer._mode != Lexer.DEFAULT_MODE) {
      String c = start < in.size() ? show(charAt(in, start)) : "the end of the file";
      return new CompileError(
          line,
          col,
          c
              + " is not allowed in music: write notes like d4 fis8. cis'2~, rests like r4, bar"
              + " checks |, \\repeat unfold 2 { } or \\relative { }, and close with }");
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
