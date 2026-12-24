package diana;

import compiler.CompileError;
import compiler.Translator;
import java.io.IOException;
import org.antlr.v4.runtime.BaseErrorListener;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;

public class Main implements Translator.Language {

  public static void main(String[] args) throws IOException {
    Translator.run(args, new Main());
  }

  /** A .diana file: programs, the functions and vals they share, and gfx windows */
  @Override
  public String translate(CharStream input, boolean module) {
    BaseErrorListener errors = CompileError.listener(new DianaError());
    DianaLexer lexer = new DianaLexer(input);
    Translator.report(lexer, errors);
    DianaParser parser = new DianaParser(new CommonTokenStream(lexer));
    Translator.report(parser, errors);

    DianaVisitor visitor = new DianaVisitor(module);
    visitor.visit(parser.file());
    return visitor.getOutput();
  }
}
