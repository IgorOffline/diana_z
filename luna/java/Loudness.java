package luna;

import compiler.CompileError;
import compiler.Translator;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.TextPart;
import org.antlr.v4.runtime.CharStreams;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.ListTokenSource;
import org.antlr.v4.runtime.Token;

/**
 * How loud it is from a note on: one of the usual dynamics, as in c4\mf, or words of one's own, as
 * in c4#(make-dynamic-script (markup #:normal-text #:italic "più" #:dynamic "f"))
 *
 * <p>This is the only code after a # that music may have. What it makes of its words is read as the
 * \markup that says the same: \normal-text \italic "più" \dynamic "f"
 */
final class Loudness {
  private static final String EXAMPLE =
      ", as in c4#(make-dynamic-script (markup #:normal-text #:italic \"più\" #:dynamic \"f\"))";

  /** What is around the words, which are a "string", a (markup ...) or a #{ \markup ... #} */
  private static final Pattern CALL =
      Pattern.compile("#\\(\\s*make-dynamic-script(?![\\w-])\\s*([\\s\\S]*?)\\s*\\)");

  private static final Pattern WRITTEN =
      Pattern.compile("#\\{\\s*(\\\\markup\\b[\\s\\S]*?)\\s*#\\}");

  private static final Pattern PROGRAM = Pattern.compile("\\(\\s*markup(?![\\w-])([\\s\\S]*)\\)");

  private static final String STRING = "\"(?:[^\"\\\\]|\\\\[\\s\\S])*\"";

  private static final Pattern WORD =
      Pattern.compile("\\s+|#:[a-zA-Z-]+|" + STRING + "|[+-]?[0-9]*\\.?[0-9]+|[()]|[^\\s()\"]+");

  /** The dynamics that are played when they are among words, as in "più f" */
  private static final Set<String> LEVELS =
      new HashSet<String>(
          Arrays.asList(
              "ppppp", "pppp", "ppp", "pp", "p", "mp", "mf", "f", "ff", "fff", "ffff", "fffff",
              "sf", "sff", "sfz", "fz", "rfz", "fp", "sfp", "sp", "spp", "n"));

  /** A diana_music Dynamic such as Mf; empty for words that say nothing of how it is played */
  final Optional<String> level;

  /** What is written in place of the letters of that dynamic; empty when those are used */
  final List<TextPart> words;

  private Loudness(Optional<String> level, List<TextPart> words) {
    this.level = level;
    this.words = words;
  }

  static Loudness of(Token token) {
    if (!token.getText().startsWith("#")) {
      return new Loudness(
          Optional.of(level(token.getText().substring(1))), new ArrayList<TextPart>());
    }
    List<TextPart> words = words(token);
    List<String> levels = new ArrayList<String>();
    addLevels(words, levels);
    Optional<String> level =
        levels.size() == 1 ? Optional.of(level(levels.get(0))) : Optional.<String>empty();
    TextPart first = words.get(0);
    boolean isUsual =
        words.size() == 1
            && level.isPresent()
            && first.isWords()
            && first.size == 0
            && !first.color.isPresent();
    return new Loudness(level, isUsual ? new ArrayList<TextPart>() : words);
  }

  /** mf -> Mf */
  private static String level(String name) {
    return name.substring(0, 1).toUpperCase() + name.substring(1);
  }

  private static void addLevels(List<TextPart> parts, List<String> levels) {
    for (TextPart part : parts) {
      if (part.isDynamic && LEVELS.contains(part.words)) {
        levels.add(part.words);
      }
      addLevels(part.parts, levels);
    }
  }

  private static List<TextPart> words(Token token) {
    Matcher call = CALL.matcher(token.getText());
    if (!call.matches()) {
      throw noWords(token);
    }
    String value = call.group(1);
    if (value.matches(STRING)) {
      return parsed("\\markup " + value, token);
    }
    Matcher written = WRITTEN.matcher(value);
    if (written.matches()) {
      return parsed(written.group(1), token);
    }
    Matcher program = PROGRAM.matcher(value);
    if (!program.matches()) {
      throw noWords(token);
    }
    return parsed("\\markup { " + commands(program.group(1), token) + " }", token);
  }

  private static CompileError noWords(Token token) {
    return CompileError.at(
        token, "a make-dynamic-script has only the words of one dynamic" + EXAMPLE);
  }

  /** #:bold (#:italic "a" "b") -> \bold { \italic "a" "b" } */
  private static String commands(String program, Token token) {
    String commands = "";
    Matcher word = WORD.matcher(program);
    while (word.find()) {
      String text = word.group();
      if (text.startsWith("#:")) {
        // A #:simple is for what is a plain word anyway
        commands += text.equals("#:simple") ? " " : " \\" + text.substring(2) + " ";
      } else if (text.equals("(")) {
        commands += " { ";
      } else if (text.equals(")")) {
        commands += " } ";
      } else if (text.matches("[+-]?[0-9]*\\.?[0-9]+")) {
        commands += " #" + text + " ";
      } else if (text.startsWith("\"") || text.trim().isEmpty()) {
        commands += text;
      } else {
        throw CompileError.at(
            token,
            "the words of a make-dynamic-script are in quotes, and each command in front of them"
                + " has a #:, so "
                + text
                + " is not supported there"
                + EXAMPLE);
      }
    }
    return commands;
  }

  /** The words of a \markup, whose mistakes are all at this token */
  private static List<TextPart> parsed(String markup, Token token) {
    LunaLexer lexer = new LunaLexer(CharStreams.fromString(markup));
    Translator.report(lexer, CompileError.listener(new LunaError()));
    lexer.pushMode(LunaLexer.MUSIC_MODE);
    List<Token> all = new ArrayList<Token>();
    for (Token each : lexer.getAllTokens()) {
      all.add(at(each, token));
    }
    CommonToken end = new CommonToken(Token.EOF, "<EOF>");
    all.add(at(end, token));
    CommonTokenStream tokens = new CommonTokenStream(new ListTokenSource(all));
    LunaParser parser = new LunaParser(tokens);
    Translator.report(parser, CompileError.listener(new LunaError()));
    LunaParser.MarkupContext ctx = parser.markup();
    if (tokens.LA(1) != Token.EOF) {
      throw noWords(token);
    }
    return MarkupReader.parts(ctx, TextStyle.ofLoudness());
  }

  private static Token at(Token each, Token token) {
    CommonToken placed = new CommonToken(each);
    placed.setLine(token.getLine());
    placed.setCharPositionInLine(token.getCharPositionInLine());
    return placed;
  }
}
