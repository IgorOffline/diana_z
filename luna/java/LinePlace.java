package luna;

import compiler.CompileError;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Where beams and slurs are, where the line of a trill ends, where the number of a tuplet is and
 * how far the beams of a tremolo are from its stems, by an \override in front of them such as
 * Beam.positions = #'(2 . 1.5)
 */
final class LinePlace {
  private static final String POSITIONS = ".positions";
  static final String BEAM = "Beam" + POSITIONS;
  static final String TUPLET_NUMBER = "TupletNumber.Y-offset";

  /** How far the beams that do not touch the stems are from them, and how many of them there are */
  private static final String GAP = "Beam.gap";

  private static final String GAP_COUNT = "Beam.gap-count";
  private static final String LIMIT = ".height-limit";
  private static final String TRILL_END = "TrillSpanner.bound-details.right.padding";

  private static final double MOST_PLACE = 100;

  private LinePlace() {}

  static boolean is(String name) {
    return isInVoice(name) || name.equals(TextLine.SCORE + TRILL_END);
  }

  static boolean isInVoice(String name) {
    return name.equals(TRILL_END)
        || name.equals(BEAM)
        || name.equals(TUPLET_NUMBER)
        || name.equals(GAP)
        || name.equals(GAP_COUNT)
        || isForCurve(name, POSITIONS)
        || isForCurve(name, LIMIT);
  }

  private static boolean isForCurve(String name, String property) {
    return name.equals("Slur" + property) || name.equals("PhrasingSlur" + property);
  }

  /** The sign that it is for, such as Beam */
  static String sign(String name) {
    return name.substring(0, name.indexOf('.'));
  }

  static void addTo(Music.Event event, String name, Token direction) {
    if (name.endsWith(TRILL_END)) {
      event.trillPadding = event.marks.startsTrillLine ? hundredths(direction) : 0;
      return;
    }
    String sign = sign(name);
    if (!DirectionRule.canHave(event, sign)) {
      return;
    }
    if (name.equals(BEAM)) {
      if (!SignTweak.isBefore(direction) || startsOwnBeam(event)) {
        event.beamPlace = Optional.of(SignLook.pair(direction));
      }
    } else if (name.equals(TUPLET_NUMBER)) {
      addNumberPlace(event, direction);
    } else if (name.equals(GAP)) {
      event.beamGap =
          isTremolo(event) ? Optional.of(SignLook.padding(direction)) : Optional.<Long>empty();
    } else if (name.equals(GAP_COUNT)) {
      addGapCount(event, direction);
    } else if (name.endsWith(POSITIONS)) {
      event.curvePlaces.put(sign, SignLook.pair(direction));
    } else {
      event.curveLimits.put(sign, SignLook.padding(direction));
    }
  }

  /**
   * Whether a beam can start at it without a [ and outside of a tremolo: for those a \tweak in
   * front of the note does nothing, as the beam is not the note's own
   */
  private static boolean startsOwnBeam(Music.Event event) {
    return !event.marks.startsBeam && !isTremolo(event);
  }

  private static boolean isTremolo(Music.Event event) {
    return event.marks.tremoloPlace.isPresent();
  }

  private static void addNumberPlace(Music.Event event, Token direction) {
    if (SignTweak.isBefore(direction) && event.length.innerTuplet.isPresent()) {
      throw CompileError.at(
          direction,
          "this is not supported for a tuplet inside or around another one: write \\once"
              + " \\override "
              + TUPLET_NUMBER
              + " = "
              + DirectionRule.value(direction)
              + ", which is for the numbers of all that start there");
    }
    event.tupletNumberPlace = Optional.of(hundredths(direction));
  }

  private static void addGapCount(Music.Event event, Token direction) {
    int count = Integer.parseInt(DirectionRule.value(direction).substring(1));
    if (!isTremolo(event) && count > 0) {
      throw CompileError.at(
          direction,
          "only the beams of a \\repeat tremolo can stay away from their stems: write this right in"
              + " front of one, as in \\once \\override Beam.gap-count = #2 \\repeat tremolo 8"
              + " { c'32 e' }");
    }
    event.beamGapCount = count;
  }

  /** -250 for #-2.5 */
  private static long hundredths(Token direction) {
    return Math.round(100 * Double.parseDouble(DirectionRule.value(direction).substring(1)));
  }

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
    if (name.equals(TUPLET_NUMBER) && !SignLook.isNumberUpTo(value, MOST_PLACE)) {
      throw CompileError.at(
          token,
          "this is how far the middle of the number of a tuplet is over the middle line, in spaces"
              + " between staff lines, as in \\override "
              + name
              + " = #3.75, and at most 100 of them");
    }
    if (name.equals(GAP) && !SignLook.isDistance(value)) {
      throw CompileError.at(
          token,
          "this is how far the beams of a tremolo that do not touch the stems are from them, in"
              + " spaces between staff lines, as in \\override Beam.gap = #1, and at most 100 of"
              + " them");
    }
    if (name.equals(GAP_COUNT) && !value.matches("#[0-9]")) {
      throw CompileError.at(
          token,
          "this is how many beams of a tremolo do not touch the stems, from 0 to 9, as in"
              + " \\override Beam.gap-count = #2");
    }
    if (name.endsWith(LIMIT) && (!SignLook.isDistance(value) || SignLook.padding(token) == 0)) {
      throw CompileError.at(
          token,
          "this is how high a long slur can be, in spaces between staff lines, as in \\override "
              + name
              + " = #6: more than 0, usually 2, and at most 100");
    }
    if (name.endsWith(TRILL_END) && !SignLook.isDistance(value.replaceFirst("^#-", "#"))) {
      throw CompileError.at(
          token,
          "this is how much earlier the line of a trill ends, or later below 0, in spaces between"
              + " staff lines, as in \\override TrillSpanner.bound-details.right.padding = #-2, and"
              + " at most 100 of them");
    }
  }
}
