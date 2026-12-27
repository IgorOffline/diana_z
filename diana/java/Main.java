package diana;

import compiler.CompileError;
import compiler.Translator;
import java.io.IOException;
import java.util.Arrays;
import java.util.HashMap;
import java.util.Map;
import org.antlr.v4.runtime.BaseErrorListener;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;

/**
 * Diana's translator: java diana.Main [--setting regina.dini] [--module] input.diana [output.rs],
 * or --each for the tests, as Translator.run explains
 */
public class Main implements Translator.Language {
  /** A file with this ending has settings, and no programs */
  static final String SETTING_ENDING = ".dini";

  /** What every module can read, from the file after --setting */
  private final Map<String, DianaVal> settings;

  private Main(Map<String, DianaVal> settings) {
    this.settings = settings;
  }

  /** A mistake in the settings stops it before any module is read */
  public static void main(String[] args) throws IOException {
    Map<String, DianaVal> settings = new HashMap<String, DianaVal>();
    if (args.length > 1 && args[0].equals("--setting")) {
      try {
        settings = DianaSetting.read(args[1]).vals;
      } catch (CompileError e) {
        System.err.println(args[1] + ":" + e.getMessage());
        System.exit(1);
      }
      args = Arrays.copyOfRange(args, 2, args.length);
    }
    Translator.run(args, new Main(settings));
  }

  /**
   * A .diana file has programs, the functions and vals they share, and gfx windows; a .dini file
   * has settings
   */
  @Override
  public String translate(CharStream input, boolean module) {
    if (input.getSourceName().endsWith(SETTING_ENDING)) {
      return new DianaSetting(parser(input).settingFile(), "").getOutput();
    }
    DianaVisitor visitor = new DianaVisitor(module, settings);
    visitor.visit(parser(input).file());
    return visitor.getOutput();
  }

  /** A parser that stops at the first mistake, which Diana words its own way */
  static DianaParser parser(CharStream input) {
    BaseErrorListener errors = CompileError.listener(new DianaError());
    DianaLexer lexer = new DianaLexer(input);
    Translator.report(lexer, errors);
    DianaParser parser = new DianaParser(new CommonTokenStream(lexer));
    Translator.report(parser, errors);
    return parser;
  }
}
