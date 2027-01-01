package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * The \tweak X-offset #-2 in front of a dynamic: where that starts, next to the left of its note
 */
final class DynamicStart {
  private static final double MOST = 100;

  private DynamicStart() {}

  static Optional<Token> before(LunaParser.MarkContext mark) {
    boolean isSided = Tree.has(mark.sided());
    if (isSided && Tree.has(mark.sided().DYNAMIC_START())) {
      return Optional.of(mark.sided().DYNAMIC_START().getSymbol());
    }
    return !isSided && Tree.has(mark.DYNAMIC_START())
        ? Optional.of(mark.DYNAMIC_START().getSymbol())
        : Optional.<Token>empty();
  }

  static long hundredths(Token start) {
    String number = start.getText().replaceFirst("^[\\s\\S]*X-offset[\\s#]*", "");
    double spaces = Double.parseDouble(number);
    if (Math.abs(spaces) > MOST) {
      throw CompileError.at(
          start,
          "a dynamic starts at most 100 spaces between staff lines away from its note, as in"
              + " c4-\\tweak X-offset #-2 \\mf");
    }
    return Math.round(100 * spaces);
  }
}
