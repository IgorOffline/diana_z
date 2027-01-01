package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** Refuses what cannot be in figured bass, for LunaError */
final class FigureError {
  private static final String PLACE =
      ": write it after a staff of a score, as in \\new Staff { c1 } \\new FiguredBass"
          + " \\figuremode { <6 4>1 }, or \\figures { <6 4>1 }";

  /** Refuses this token where no figured bass can be; `before` is the token before it, if any */
  static void check(Token token, Optional<Token> before) {
    int typeBefore = before.isPresent() ? before.get().getType() : Token.INVALID_TYPE;
    boolean isAfterName = typeBefore == LunaLexer.FIGURED_BASS;
    boolean isMode = token.getType() == LunaLexer.FIGURE_MODE;
    if (isAfterName && !isMode) {
      throw CompileError.at(
          token,
          "a \\new FiguredBass has its figures in a \\figuremode, as in \\new FiguredBass"
              + " \\figuremode { <6 4>4 <5+> }");
    }
    if (isMode && !isAfterName) {
      throw CompileError.at(token, "a \\figuremode is for a \\new FiguredBass" + PLACE);
    }
    if (token.getText().equals("\\figuremode") || token.getText().equals("\\figures")) {
      throw CompileError.at(
          token,
          token.getText()
              + " has its figures in braces, as in "
              + token.getText()
              + " { <6 4>4 <5+> }");
    }
    if (token.getType() == LunaLexer.FIGURES && !canEndPart(typeBefore)) {
      throw CompileError.at(token, "\\figures is not for the notes of a staff" + PLACE);
    }
    boolean isAtStart = typeBefore == LunaLexer.FIGURES || typeBefore == LunaLexer.FIGURE_MODE;
    if (isAtStart && token.getType() == LunaLexer.NUMBER) {
      throw CompileError.at(token, "figures are between < and >, as in <6>4 or <6 4>4");
    }
    if (isSign(token) && !isAfterFigure(typeBefore)) {
      throw CompileError.at(
          token,
          "a sign comes after its number, as in <6+>4, or after a _ without one, as in <_+>4");
    }
    if (token.getType() == LunaLexer.FIGURE_OTHER) {
      throw notAllowed(token);
    }
  }

  private static CompileError notAllowed(Token token) {
    return CompileError.at(
        token,
        "'"
            + token.getText()
            + "' is not allowed in figured bass: write figures like <6>4, <6 4>2. or <5+ _->,"
            + " with + - ! / \\\\ \\+ or \\! after a number, [ ] around some, words like"
            + " \"t.s.\", r and s for nothing, bar checks |,"
            + " \\repeat unfold 2 { <6>2 } and \\bassFigureExtendersOn or"
            + " \\bassFigureExtendersOff");
  }

  /** Refuses braces that are not those of a \repeat or an \alternative, and other commas */
  static void checkBraces(List<Token> tokens) {
    // For each brace that is open in figured bass, whether it is that of an \alternative
    List<Boolean> open = new ArrayList<Boolean>();
    for (int i = 0; i < tokens.size(); i++) {
      int type = tokens.get(i).getType();
      if (type == LunaLexer.FIGURES || type == LunaLexer.FIGURE_MODE) {
        open.add(false);
      } else if (!open.isEmpty() && type == LunaLexer.RBRACE) {
        open.remove(open.size() - 1);
      } else if (!open.isEmpty() && type == LunaLexer.MUSIC_LBRACE) {
        boolean isOfEndings = tokens.get(i - 1).getType() == LunaLexer.ALTERNATIVE;
        boolean isInEndings = open.get(open.size() - 1);
        if (!isOfEndings && !isInEndings && !isAfterPasses(tokens, i)) {
          throw notAllowed(tokens.get(i));
        }
        open.add(isOfEndings);
      } else if (!open.isEmpty() && type == LunaLexer.OCTAVE_DOWN && !isAfterPasses(tokens, i)) {
        throw notAllowed(tokens.get(i));
      }
    }
  }

  private static boolean isAfterPasses(List<Token> tokens, int index) {
    return tokens.get(index - 1).getType() == LunaLexer.NUMBER
        && isBeforePasses(tokens.get(index - 2).getType());
  }

  /** What is before the 2 of a \repeat unfold 2, or of a \volta 1,2 */
  private static boolean isBeforePasses(int type) {
    switch (type) {
      case LunaLexer.UNFOLD:
      case LunaLexer.VOLTA:
      case LunaLexer.SEGNO_REPEAT:
      case LunaLexer.PERCENT:
      case LunaLexer.TREMOLO_REPEAT:
      case LunaLexer.IN_PASSES:
      case LunaLexer.OCTAVE_DOWN:
        return true;
      default:
        return false;
    }
  }

  /** Whether a \figures of a score can come after it: what opens the score or ends a part of it */
  private static boolean canEndPart(int type) {
    switch (type) {
      case LunaLexer.SIM_START:
      case LunaLexer.SIM_END:
      case LunaLexer.RBRACE:
      case LunaLexer.LANGUAGE:
      case LunaLexer.MUSIC_NAME:
        return true;
      default:
        return false;
    }
  }

  private static boolean isSign(Token token) {
    switch (token.getType()) {
      case LunaLexer.FIGURE_ALTERATION:
      case LunaLexer.FIGURE_SLASH:
      case LunaLexer.FIGURE_BACKSLASH:
      case LunaLexer.FIGURE_PLUS:
      case LunaLexer.FIGURE_AGAIN:
        return true;
      default:
        return false;
    }
  }

  private static boolean isAfterFigure(int typeBefore) {
    return typeBefore != LunaLexer.FIGURES_OPEN && typeBefore != LunaLexer.FIGURE_LBRACKET;
  }
}
