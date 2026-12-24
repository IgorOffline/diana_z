package luna;

import compiler.CompileError;
import compiler.Translator;
import java.io.IOException;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;

public class Main {
  public static void main(String[] args) throws IOException {
    Translator.run(args, Main::translate);
  }

  /** A .luna file: music blocks and scores, which become diana_music values, so only --module */
  static String translate(CharStream input, boolean module) {
    var errors = CompileError.listener(LunaError::lexerError);
    var lexer = new LunaLexer(input);
    Translator.report(lexer, errors);
    var parser = new LunaParser(new CommonTokenStream(lexer));
    Translator.report(parser, errors);

    var visitor = new LunaVisitor(module);
    visitor.visit(parser.file());
    return visitor.getOutput();
  }
}
