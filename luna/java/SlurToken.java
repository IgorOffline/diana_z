package luna;

import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/** A (, ), \( or \) and what it means */
final class SlurToken {
  final Token token;
  final SlurPoint point;

  SlurToken(Token token, SlurPoint point) {
    this.token = token;
    this.point = point;
  }

  /** ( or \=1( */
  String text() {
    return withLabel(token.getText(), point.label);
  }

  static String withLabel(String sign, int label) {
    return label < 0 ? sign : "\\=" + label + sign;
  }
}
