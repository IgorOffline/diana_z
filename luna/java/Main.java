package luna;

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

  /** A .luna file: music blocks and scores, which become diana_music values, so only --module */
  @Override
  public String translate(CharStream input, boolean module) {
    BaseErrorListener errors = CompileError.listener(new LunaError());
    LunaLexer lexer = new LunaLexer(input);
    Translator.report(lexer, errors);
    NoteName.reset();
    StoredShape.reset();
    CommonTokenStream tokens = VariableTable.place(new CommonTokenStream(lexer));
    LunaError.refuseUnusable(tokens);
    LunaParser parser = new LunaParser(tokens);
    Translator.report(parser, errors);

    LunaVisitor visitor = new LunaVisitor(module);
    visitor.visit(parser.file());
    return visitor.getOutput();
  }
}
