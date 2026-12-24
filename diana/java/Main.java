package diana;

import compiler.CompileError;
import compiler.Translator;
import java.io.IOException;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;

public class Main {
  public static void main(String[] args) throws IOException {
    Translator.run(args, Main::translate);
  }

  /** A .diana file: programs, the functions and vals they share, and gfx windows */
  static String translate(CharStream input, boolean module) {
    var errors = CompileError.listener(DianaError::lexerError);
    var lexer = new DianaLexer(input);
    Translator.report(lexer, errors);
    var parser = new DianaParser(new CommonTokenStream(lexer));
    Translator.report(parser, errors);

    var visitor = new DianaVisitor(module);
    visitor.visit(parser.file());
    return visitor.getOutput();
  }
}
