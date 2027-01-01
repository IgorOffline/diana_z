package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Music.Event;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Another shape for the next slur, phrasing slur or ties, by \shape #'((0 . 0) (0 . 1) (0 . 1) (0 .
 * 0)) Slur: how far to the right and up each of the four points of the curve moves, in spaces
 * between staff lines
 */
final class CurveShape {
  private static final List<String> CURVES = Arrays.asList("Slur", "PhrasingSlur", "Tie");

  private static final String PROPERTY = ".shape";

  private static final String NUMBER = "([-+]?(?:[0-9]+\\.?[0-9]*|\\.[0-9]+))";

  private static final String POINT = "\\(\\s*" + NUMBER + "\\s+\\.\\s+" + NUMBER + "\\s*\\)";

  private static final Pattern POINTS =
      Pattern.compile(
          "#?['`]\\(\\s*" + POINT + "\\s*" + POINT + "\\s*" + POINT + "\\s*" + POINT + "\\s*\\)");

  private static final Pattern SHAPE =
      Pattern.compile("\\\\shape\\s+(.*\\))\\s+(?:Voice\\.)?([a-zA-Z.]+)", Pattern.DOTALL);

  /** Farther than any page is wide */
  private static final double MOST = 1000;

  private CurveShape() {}

  /** Makes it a \once \override that only counts for what starts at the next note */
  static void replace(CommonToken token) {
    Matcher shape = SHAPE.matcher(token.getText());
    if (!shape.matches() || !POINTS.matcher(shape.group(1)).matches()) {
      throw CompileError.at(
          token, "a \\shape needs four points and the name of a curve" + example());
    }
    if (!CURVES.contains(shape.group(2))) {
      throw CompileError.at(
          token,
          "a \\shape is only supported for a Slur, a PhrasingSlur or a Tie, not for "
              + shape.group(2));
    }
    String points = String.join(" ", shape.group(1).split("\\s+"));
    token.setType(LunaLexer.SIGN_LOOK);
    token.setText("\\once \\override " + shape.group(2) + PROPERTY + " = " + points);
    for (int i = 1; i <= 8; i++) {
      if (Math.abs(number(token, i)) > MOST) {
        throw CompileError.at(token, "each point moves at most 1000 spaces" + example());
      }
    }
  }

  private static String example() {
    return ", as in \\shape #'((0 . 0) (0 . 1) (0 . 1) (0 . 0)) Slur: how far to the right and up"
        + " its start, the two points that pull it away from the notes and its end move, in spaces"
        + " between staff lines";
  }

  /** Whether this is the name that replace gives it, such as Slur.shape */
  static boolean is(String name) {
    return name.endsWith(PROPERTY);
  }

  /** Only when such a curve starts there */
  static void addTo(Event event, Token direction) {
    String sign = SignLook.name(direction).replace(PROPERTY, "");
    if (!DirectionRule.canHave(event, sign)) {
      return;
    }
    StringBuilder points = new StringBuilder();
    for (int i = 1; i < 8; i += 2) {
      points.append(i == 1 ? "" : ", ");
      points.append("(" + hundredths(direction, i) + ", " + hundredths(direction, i + 1) + ")");
    }
    event.curveShapes.put(sign, "CurveShape::of([" + points + "])");
  }

  private static long hundredths(Token direction, int index) {
    return Math.round(100 * number(direction, index));
  }

  private static double number(Token direction, int index) {
    Matcher points = POINTS.matcher(DirectionRule.value(direction));
    points.matches();
    return Double.parseDouble(points.group(index));
  }
}
