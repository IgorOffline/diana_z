package luna;

import compiler.CompileError;
import compiler.Translator;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.BaseErrorListener;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.ListTokenSource;
import org.antlr.v4.runtime.Token;

/** What a variable has when it is not music: words, as in title = "Waltz", or one command */
final class VariablePiece {

  /** What words can come after in music */
  private static final List<Integer> BEFORE_WORDS =
      Arrays.asList(
          LunaLexer.VARIABLE,
          LunaLexer.OVER,
          LunaLexer.UNDER,
          LunaLexer.EQUALS,
          LunaLexer.TEMPO,
          LunaLexer.MARK,
          LunaLexer.START_WORDS,
          LunaLexer.SECTION_LABEL,
          LunaLexer.END_WORDS);

  private VariablePiece() {}

  /** bass = \clef bass, which is one word up to here -> bass =, \clef and bass */
  static List<Token> split(Token line) {
    String text = line.getText();
    int value = text.indexOf('=') + 1;
    while (Character.isWhitespace(text.charAt(value))) {
      value++;
    }
    CommonToken start = new CommonToken(line);
    start.setType(LunaLexer.VARIABLE);
    start.setText(text.substring(0, text.indexOf('=') + 1));
    start.setStopIndex(line.getStartIndex() + text.indexOf('='));
    List<Token> all = new ArrayList<Token>();
    all.add(start);

    CharStream in = line.getInputStream();
    LunaLexer lexer = new LunaLexer(in);
    Translator.report(lexer, CompileError.listener(new LunaError()));
    lexer.pushMode(LunaLexer.MUSIC_MODE);
    in.seek(line.getStartIndex() + value);
    String before = text.substring(0, value);
    int lineStart = before.lastIndexOf('\n') + 1;
    lexer.setLine(line.getLine() + before.split("\n", -1).length - 1);
    lexer.setCharPositionInLine(
        value - lineStart + (lineStart == 0 ? line.getCharPositionInLine() : 0));
    while (in.index() <= line.getStopIndex()) {
      Token next = lexer.nextToken();
      if (next.getType() != Token.EOF && next.getStartIndex() <= line.getStopIndex()) {
        checkIsOne(all, next);
        all.add(next);
      }
    }
    return all;
  }

  /** Refuses low = \clef bass high = \clef treble, at the second name */
  private static void checkIsOne(List<Token> before, Token next) {
    // The name that has only the variable or a \set in front of it is part of the command
    int last = before.size() - 1;
    Token name = before.get(last);
    String around = last < 2 ? "\\" : before.get(last - 1).getText();
    if (around.equals(".") || around.startsWith("\\")) {
      return;
    }
    boolean isEquals = next.getType() == LunaLexer.EQUALS || next.getType() == LunaLexer.BARE_NAME;
    if (isEquals && name.getType() == LunaLexer.WORD && !name.getText().startsWith("\\")) {
      throw CompileError.at(
          name,
          "write each variable with a command on a line of its own: "
              + name.getText()
              + " = starts another one");
    }
  }

  /** Whether it is one that VariableTable.java has word by word already */
  static boolean isOne(List<Token> value) {
    if (value.isEmpty()) {
      return false;
    }
    int first = value.get(0).getType();
    return isWords(value.get(0))
        || first == LunaLexer.OVER
        || first == LunaLexer.UNDER
        || value.size() == 1 && first != inMusic(value.get(0)).getType();
  }

  private static boolean isWords(Token first) {
    return first.getType() == LunaLexer.MARKUP || first.getType() == LunaLexer.STRING;
  }

  /** The \trill of shake = \trill, which looks like the name of other music at first */
  static List<Token> inMusic(List<Token> value) {
    List<Token> all = new ArrayList<Token>(value);
    int last = all.size() - 1;
    if (last >= 0) {
      all.set(last, inMusic(all.get(last)));
    }
    return all;
  }

  private static Token inMusic(Token token) {
    if (token.getType() != LunaLexer.MUSIC_NAME) {
      return token;
    }
    CommonToken command = new CommonToken(token);
    command.setType(VariableTable.typeInMusic(token.getText()));
    return command;
  }

  /** Refuses more than one command, and any that Luna does not have */
  static void check(List<Token> value) {
    List<Token> all = new ArrayList<Token>();
    if (isWords(value.get(0))) {
      // Words on their own are not right anywhere, but those under a note are
      CommonToken under = new CommonToken(value.get(0));
      under.setType(LunaLexer.UNDER);
      under.setText("_");
      all.add(under);
    }
    for (Token token : value) {
      all.add(new CommonToken(token));
    }
    CommonToken end = new CommonToken(value.get(value.size() - 1));
    end.setType(Token.EOF);
    end.setText("<EOF>");
    all.add(end);
    CommonTokenStream tokens = new CommonTokenStream(new ListTokenSource(all));
    BaseErrorListener errors = CompileError.listener(new LunaError());
    LunaError.refuseUnusable(tokens);
    LunaParser parser = new LunaParser(tokens);
    Translator.report(parser, errors);
    try {
      parser.piece();
    } catch (CompileError error) {
      throw CompileError.at(
          value.get(0),
          "a variable without braces has one whole command, and nothing else on its line, as in low"
              + " = \\clef bass");
    }
  }

  /**
   * The - of c4-\thumb and the \thumb are one word, also where the \thumb is in a variable: puts
   * the last of these words into this one
   */
  static void joinSide(List<Token> before, Token first) {
    int last = before.size() - 1;
    boolean hasSide =
        first.getType() == LunaLexer.PLUCK
            || first.getType() == LunaLexer.THUMB
            || first.getType() == LunaLexer.STRING_NUMBER;
    boolean isAfterSide =
        last >= 0
            && (before.get(last).getType() == LunaLexer.OVER
                || before.get(last).getType() == LunaLexer.UNDER);
    if (hasSide && isAfterSide && first.getText().startsWith("\\")) {
      ((CommonToken) first).setText(before.get(last).getText() + first.getText());
      before.remove(last);
    }
  }

  /** Refuses words that are not for anything, as the reader would only see that they are in vain */
  static void checkInMusic(Token use, List<Token> before, Token first) {
    int last = before.isEmpty() ? Token.EOF : before.get(before.size() - 1).getType();
    if (isWords(first) && !BEFORE_WORDS.contains(last)) {
      String name = use.getText();
      throw CompileError.at(
          use,
          name
              + " has only words: write c4^"
              + name
              + " or c4_"
              + name
              + " for words over or under a note, or \\mark "
              + name
              + " or \\tempo "
              + name);
    }
  }

  static void checkInMarkup(Token use, Token first, boolean isInBraces) {
    String name = use.getText();
    if (!isWords(first)) {
      throw CompileError.at(use, name + " has no words, which is all that a \\markup can have");
    }
    if (!isInBraces) {
      throw CompileError.at(
          use, "write braces around the " + name + " here, as in \\markup { \\bold " + name + " }");
    }
  }
}
