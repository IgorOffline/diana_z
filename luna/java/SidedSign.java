package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Joins a ^, _ or - with the sign after it where that has no part in the grammar, before the parser
 * sees them: c4^ 1 is c4^1, and c4^~ has a tie token with the text ^~, whose side is over the note.
 * What ends something has no side, so c4^) is c4), and neither has a pedal, which is always under
 */
final class SidedSign {

  private SidedSign() {}

  static void joinAll(List<Token> tokens) {
    List<Token> joined = new ArrayList<Token>();
    int i = 0;
    while (i < tokens.size()) {
      Token token = tokens.get(i);
      boolean isLast = i + 1 == tokens.size();
      if (isLast || !isSide(token) || isAfterNumber(joined)) {
        joined.add(token);
        i++;
        continue;
      }
      Token sign = tokens.get(i + 1);
      Optional<Token> both = joined(token, sign);
      if (both.isPresent()) {
        joined.add(both.get());
        i += 2;
        continue;
      }
      boolean isLabel = sign.getType() == LunaLexer.SLUR_LABEL && i + 2 < tokens.size();
      if (!hasNoSide(token, isLabel ? tokens.get(i + 2) : sign)) {
        joined.add(token);
      }
      i++;
    }
    if (joined.size() == tokens.size()) {
      return;
    }
    tokens.clear();
    for (Token token : joined) {
      ((CommonToken) token).setTokenIndex(tokens.size());
      tokens.add(token);
    }
  }

  private static boolean isSide(Token token) {
    return token.getType() == LunaLexer.OVER || token.getType() == LunaLexer.UNDER;
  }

  /** In \tempo 4 = 72 - 80 the - is for a range, and \ottava - 1 is not one of a finger */
  private static boolean isAfterNumber(List<Token> before) {
    int last = before.size() - 1;
    if (last < 0) {
      return false;
    }
    boolean isOctave = before.get(last).getType() == LunaLexer.OTTAVA;
    boolean isTempo =
        last > 0
            && before.get(last).getType() == LunaLexer.NUMBER
            && before.get(last - 1).getType() == LunaLexer.EQUALS;
    return isOctave || isTempo;
  }

  private static Optional<Token> joined(Token side, Token sign) {
    boolean isNeutral = side.getText().equals("-");
    Optional<Integer> type = joinedType(sign.getType(), sign.getText());
    boolean isTieOrBeam = type.isPresent() && type.get() == sign.getType();
    if (!type.isPresent() || isTieOrBeam && isNeutral) {
      return Optional.empty();
    }
    CommonToken both = SignTweak.like(side, sign);
    both.setType(type.get());
    both.setText(side.getText() + sign.getText());
    both.setStopIndex(sign.getStopIndex());
    return Optional.of(both);
  }

  /** What a side and a sign of this type are together; empty when they are not one token */
  private static Optional<Integer> joinedType(int type, String text) {
    switch (type) {
      case LunaLexer.TIE:
      case LunaLexer.BEAM_START:
        return Optional.of(type);
      case LunaLexer.NUMBER:
        return Optional.of(LunaLexer.FINGER);
      case LunaLexer.DOT:
        return Optional.of(LunaLexer.STACCATO);
      case LunaLexer.SHOWN:
        return Optional.of(LunaLexer.STACCATISSIMO);
      case LunaLexer.CHORD_END:
        return Optional.of(LunaLexer.ACCENT);
      case LunaLexer.OVER:
        return Optional.of(LunaLexer.MARCATO);
      case LunaLexer.UNDER:
        return Optional.of(text.equals("-") ? LunaLexer.TENUTO : LunaLexer.PORTATO);
      default:
        return Optional.empty();
    }
  }

  /** Whether the side does nothing there; a - never does, as it leaves the side open */
  private static boolean hasNoSide(Token side, Token sign) {
    boolean isNeutral = side.getText().equals("-");
    return isWithoutSide(sign) || isNeutral && canHaveDash(sign);
  }

  private static boolean isWithoutSide(Token sign) {
    switch (sign.getType()) {
      case LunaLexer.SLUR_END:
      case LunaLexer.PHRASE_END:
      case LunaLexer.BEAM_END:
      case LunaLexer.TRILL_END:
      case LunaLexer.LINE_END:
      case LunaLexer.HAIRPIN_END:
      case LunaLexer.NO_BEAM:
      case LunaLexer.PEDAL_DOWN:
      case LunaLexer.PEDAL_UP:
        return true;
      default:
        return false;
    }
  }

  private static boolean canHaveDash(Token sign) {
    switch (sign.getType()) {
      case LunaLexer.TIE:
      case LunaLexer.BEAM_START:
      case LunaLexer.BEND:
      case LunaLexer.OPEN_TIE_AFTER:
      case LunaLexer.OPEN_TIE_BEFORE:
      case LunaLexer.GLISSANDO:
      case LunaLexer.ARPEGGIO:
      case LunaLexer.HARMONIC:
      case LunaLexer.TREMOLO:
        return true;
      default:
        return false;
    }
  }
}
