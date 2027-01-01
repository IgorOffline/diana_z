package luna;

import static compiler.CompileError.charAt;

import compiler.CompileError;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.misc.Interval;

/** The names of the blocks and variables in a file, to check each use of one, such as \melody */
final class NameIndex {

  /** The line that each music block starts on, by its name */
  private final Map<String, Integer> musicLines = new HashMap<String, Integer>();

  /** The line of the first variable with each name */
  private final Map<String, Integer> variableLines = new HashMap<String, Integer>();

  private final Set<String> scores = new HashSet<String>();

  /** What is defined before the block or variable that the last token was in */
  private final Set<String> finished = new HashSet<String>();

  /** The name of the one that the last token was in; empty before the first one */
  private Optional<String> current = Optional.empty();

  NameIndex(List<Token> tokens) {
    for (int i = 0; i < tokens.size(); i++) {
      Token name = tokens.get(i);
      if (name.getType() == LunaLexer.VARIABLE) {
        String variable = VariableTable.name(name);
        if (!variableLines.containsKey(variable)) {
          variableLines.put(variable, name.getLine());
        }
      }
      if (name.getType() != LunaLexer.ID || i == 0) {
        continue;
      }
      int before = tokens.get(i - 1).getType();
      if (before == LunaLexer.MUSIC) {
        musicLines.put(name.getText(), name.getLine());
      } else if (before == LunaLexer.SCORE) {
        scores.add(name.getText());
      }
    }
  }

  void check(Token token) {
    boolean isVariable = token.getType() == LunaLexer.VARIABLE;
    if (token.getType() == LunaLexer.ID || isVariable) {
      if (current.isPresent()) {
        finished.add(current.get());
      }
      current = Optional.of(isVariable ? VariableTable.name(token) : token.getText());
    } else if (token.getType() == LunaLexer.MUSIC_NAME) {
      checkUse(token);
    }
  }

  private void checkUse(Token token) {
    String written = writtenName(token);
    String name = token.getText().substring(1);
    if (!written.equals(name) && musicLines.containsKey(written)) {
      throw CompileError.at(
          token,
          "music '"
              + written
              + "' cannot be used by its name, which must be of letters, with single '_'"
              + " between them, like \\slow_part");
    }
    if (name.equals("header") || finished.contains(name) && !scores.contains(name)) {
      return;
    }
    if (scores.contains(name) && !variableLines.containsKey(name)) {
      throw CompileError.at(token, "'" + name + "' is a score: only music can be used by its name");
    }
    if (!musicLines.containsKey(name) && !variableLines.containsKey(name)) {
      throw CompileError.at(token, "'" + token.getText() + "'" + LunaError.NOT_IN_MUSIC);
    }
    if (current.isPresent() && name.equals(current.get())) {
      throw CompileError.at(token, "music '" + name + "' cannot be used inside itself");
    }
    if (!finished.contains(name)) {
      int line = musicLines.containsKey(name) ? musicLines.get(name) : variableLines.get(name);
      throw CompileError.at(
          token,
          "music '"
              + name
              + "' is defined only later, on line "
              + line
              + ": it must come before what uses it");
    }
  }

  /** \slow_part2 -> slow_part2, where the token is only the \slow_part */
  private static String writtenName(Token token) {
    CharStream in = token.getInputStream();
    int end = token.getStopIndex() + 1;
    while (end < in.size() && charAt(in, end).matches("[a-z0-9_]")) {
      end++;
    }
    return in.getText(Interval.of(token.getStartIndex() + 1, end - 1));
  }
}
