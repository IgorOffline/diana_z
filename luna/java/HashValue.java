package luna;

import compiler.CompileError;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * The longer ways to write what comes after a command, with a #: \ottava #1 is \ottava 1, \tag
 * #'part is \tag "part", and \scaleDurations #'(2 . 3) is \scaleDurations 2/3. CommandAlias.java
 * makes them the short ones
 */
final class HashValue {
  private static final Pattern PAIR =
      Pattern.compile("#'\\(\\s*([0-9]+)\\s+\\.\\s+([0-9]+)\\s*\\)");

  private static final Pattern NAME = Pattern.compile("#'([a-zA-Z][a-zA-Z0-9_-]*)");

  private static final Pattern NAMES =
      Pattern.compile("#'\\(\\s*([a-zA-Z][a-zA-Z0-9_-]*(?:\\s+[a-zA-Z][a-zA-Z0-9_-]*)*)\\s*\\)");

  private HashValue() {}

  static void replaceAll(List<Token> tokens) {
    for (int i = 1; i < tokens.size(); i++) {
      replace(tokens.get(i - 1), (CommonToken) tokens.get(i));
    }
  }

  /**
   * Makes this token the short one that means the same after the one before it, and leaves any
   * other one as it is
   */
  private static void replace(Token before, CommonToken token) {
    boolean isNumber =
        token.getType() == LunaLexer.FRET || token.getType() == LunaLexer.HASH_BELOW_ZERO;
    if (isNumber && takesNumber(before)) {
      boolean isBelow = token.getType() == LunaLexer.HASH_BELOW_ZERO;
      token.setType(isBelow ? LunaLexer.FINGER : LunaLexer.NUMBER);
      token.setText(token.getText().substring(1));
    }
    if (token.getType() != LunaLexer.HASH_CODE) {
      return;
    }
    if (isScale(before)) {
      Matcher pair = PAIR.matcher(token.getText());
      if (pair.matches()) {
        token.setType(LunaLexer.FRACTION);
        token.setText(pair.group(1) + "/" + pair.group(2));
        return;
      }
    }
    if (isTag(before)) {
      Matcher name = NAME.matcher(token.getText());
      Matcher names = NAMES.matcher(token.getText());
      if (name.matches()) {
        token.setType(LunaLexer.STRING);
        token.setText("\"" + name.group(1) + "\"");
        return;
      }
      if (names.matches()) {
        token.setType(LunaLexer.TAG_LIST);
        token.setText(names.group(1));
        return;
      }
    }
    if (before.getText().equals("\\shape")) {
      throw CompileError.at(
          before,
          "a \\shape is not supported: leave it out, as Luna finds the shape of each slur and tie"
              + " by itself");
    }
  }

  private static boolean takesNumber(Token before) {
    switch (before.getType()) {
      case LunaLexer.OTTAVA:
      case LunaLexer.BAR_NUMBER_CHECK:
      case LunaLexer.MARK:
      case LunaLexer.SEGNO:
      case LunaLexer.CODA:
      case LunaLexer.UNFOLD:
      case LunaLexer.VOLTA:
      case LunaLexer.SEGNO_REPEAT:
      case LunaLexer.PERCENT:
      case LunaLexer.TREMOLO_REPEAT:
      case LunaLexer.IN_PASSES:
        return true;
      default:
        return isScale(before);
    }
  }

  private static boolean isScale(Token before) {
    return before.getType() == LunaLexer.SCALED || before.getType() == LunaLexer.FEATHERED;
  }

  private static boolean isTag(Token before) {
    return before.getType() == LunaLexer.TAG
        || before.getType() == LunaLexer.KEEP_TAG
        || before.getType() == LunaLexer.REMOVE_TAG;
  }

  /** Stops at one that is not after a command that takes it */
  static void check(Optional<Token> before, Token token) {
    int type = token.getType();
    boolean isNumber = type == LunaLexer.FRET || type == LunaLexer.HASH_BELOW_ZERO;
    // The = of a \set that takes a number
    boolean isAfterEquals = before.isPresent() && before.get().getType() == LunaLexer.EQUALS;
    if (type != LunaLexer.HASH_CODE && !(isNumber && !isAfterEquals)) {
      return;
    }
    String text = token.getText();
    if (text.startsWith("#(") || text.startsWith("##")) {
      throw CompileError.at(
          token,
          "a program after a # is not supported: write out the music that it makes, or leave it"
              + " out");
    }
    throw CompileError.at(
        token,
        "this "
            + String.join(" ", text.split("\\s+"))
            + " is not supported: in music a # is only for a value after a command that takes one,"
            + " as in \\tag #'part c4, \\ottava #1 or \\scaleDurations #'(2 . 3) { c4 d }");
  }

  static String[] names(Token list) {
    return list.getText().split("\\s+");
  }
}
