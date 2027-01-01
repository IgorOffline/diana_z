package luna;

import compiler.CompileError;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Where beams and slurs are, and where the line of a trill ends, by an \override in front of them
 * such as Beam.positions = #'(2 . 1.5)
 */
final class LinePlace {
  private static final String POSITIONS = ".positions";
  private static final String BEAM = "Beam" + POSITIONS;
  private static final String LIMIT = ".height-limit";
  private static final String TRILL_END = "TrillSpanner.bound-details.right.padding";

  private LinePlace() {}

  static boolean is(String name) {
    return name.equals(TRILL_END)
        || name.equals(BEAM)
        || isForCurve(name, POSITIONS)
        || isForCurve(name, LIMIT);
  }

  /** Whether it is this property of a slur or phrasing slur */
  private static boolean isForCurve(String name, String property) {
    return name.equals("Slur" + property) || name.equals("PhrasingSlur" + property);
  }

  /** The sign that it is for, such as Beam */
  static String sign(String name) {
    return name.substring(0, name.indexOf('.'));
  }

  static void addTo(Music.Event event, String name, Token direction) {
    if (name.equals(TRILL_END)) {
      event.trillPadding = event.marks.startsTrillLine ? hundredths(direction) : 0;
      return;
    }
    String sign = sign(name);
    if (!DirectionRule.canHave(event, sign)) {
      return;
    }
    if (name.equals(BEAM)) {
      event.beamPlace = Optional.of(SignLook.pair(direction));
    } else if (name.endsWith(POSITIONS)) {
      event.curvePlaces.put(sign, SignLook.pair(direction));
    } else {
      event.curveLimits.put(sign, SignLook.padding(direction));
    }
  }

  /** -250 for #-2.5 */
  private static long hundredths(Token direction) {
    return Math.round(100 * Double.parseDouble(DirectionRule.value(direction).substring(1)));
  }

  /** Stops at a value that it cannot have */
  static void check(String name, Token token) {
    String value = DirectionRule.value(token);
    if (name.endsWith(POSITIONS) && !SignLook.isPair(value)) {
      throw CompileError.at(
          token,
          "the positions of a beam or slur are how far its left and its right end are over the"
              + " middle line, in spaces between staff lines, as in \\override "
              + name
              + " = #'(3 . 2.5), and at most 1000 of them");
    }
    if (name.endsWith(LIMIT) && (!SignLook.isDistance(value) || SignLook.padding(token) == 0)) {
      throw CompileError.at(
          token,
          "this is how high a long slur can be, in spaces between staff lines, as in \\override "
              + name
              + " = #6: more than 0, usually 2, and at most 100");
    }
    if (name.equals(TRILL_END) && !SignLook.isDistance(value.replaceFirst("^#-", "#"))) {
      throw CompileError.at(
          token,
          "this is how much earlier the line of a trill ends, or later below 0, in spaces between"
              + " staff lines, as in \\override TrillSpanner.bound-details.right.padding = #-2, and"
              + " at most 100 of them");
    }
  }
}
