package luna;

import java.math.BigInteger;
import java.util.Iterator;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * What may be written but changes nothing: \tweak Slur.positions #'(2 . 2) in front of a note,
 * which is no slur, and a \set Timing.measurePosition = \musicLength 4*0 where a bar starts anyway;
 * also the older \set beatLength = \musicLength 4 after a \time 3/4, whose beats are quarters
 * anyway
 */
final class WithoutEffect {
  /** The length, how often it is and the part of that, as in 4, 16*4 or 4*2/3 */
  private static final Pattern LENGTH =
      Pattern.compile("musicLength\\s+([0-9]+)[*]?([0-9]*)/?([0-9]*)$");

  private WithoutEffect() {}

  /** Takes each such \tweak out, and makes a | of each such \set, which checks the same */
  static void replaceAll(List<Token> tokens) {
    // Of the last time signature
    int beat = 4;
    for (int i = 0; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      if (token.getType() == LunaLexer.BAR_START) {
        ((CommonToken) token).setType(LunaLexer.BAR_CHECK);
      }
      if (token.getType() == LunaLexer.FRACTION && isAfterTime(tokens, i)) {
        beat = Integer.parseInt(token.getText().split("/")[1]);
      }
      if (token.getType() == LunaLexer.SET_OLD_BEAT_BASE && isBeat(token, beat)) {
        tokens.remove(i);
        i--;
        continue;
      }
      if (isForNote(tokens, i)) {
        tokens.subList(i, i + 2).clear();
        i--;
      }
    }
    int index = 0;
    for (Iterator<Token> all = tokens.iterator(); all.hasNext(); index++) {
      ((CommonToken) all.next()).setTokenIndex(index);
    }
  }

  /** What is wrong with a \set for the place in the bar where no bar starts, if it is one */
  static Optional<String> barStartError(Token barCheck) {
    if (!barCheck.getText().startsWith("\\set")) {
      return Optional.empty();
    }
    return Optional.of(
        "this \\set Timing.measurePosition is only supported where a bar starts anyway: write"
            + " \\partial 4 before the last quarter of a shorter bar");
  }

  /** Whether this is the 3/4 of a \time 3/4, or of a \time 2,1 3/4 */
  private static boolean isAfterTime(List<Token> tokens, int place) {
    int before = place - 1;
    while (before > 0
        && (tokens.get(before).getType() == LunaLexer.NUMBER
            || tokens.get(before).getType() == LunaLexer.OCTAVE_DOWN)) {
      before--;
    }
    return before >= 0 && tokens.get(before).getType() == LunaLexer.TIME;
  }

  /** Whether the length of this \set beatLength is one of those beats, as in \musicLength 16*4 */
  private static boolean isBeat(Token setting, int beat) {
    Matcher length = LENGTH.matcher(setting.getText());
    if (!length.find()) {
      return false;
    }
    BigInteger times = number(length.group(2)).multiply(BigInteger.valueOf(beat));
    return times.equals(number(length.group(1)).multiply(number(length.group(3))));
  }

  private static BigInteger number(String digits) {
    return digits.isEmpty() ? BigInteger.ONE : new BigInteger(digits);
  }

  private static boolean isForNote(List<Token> tokens, int place) {
    if (place + 2 >= tokens.size() || !SignColor.isCurvePlace(tokens.get(place))) {
      return false;
    }
    int next = tokens.get(place + 2).getType();
    return tokens.get(place + 1).getText().startsWith("#'(")
        && (next == LunaLexer.NOTE_NAME || next == LunaLexer.CHORD_START);
  }
}
