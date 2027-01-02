package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;
import luna.Music.Event;
import luna.Music.Note;
import org.antlr.v4.runtime.Token;

/**
 * How long the stems under a beam are, by an \override Stem.details.beamed-lengths = #'(5 3.5), and
 * how far the notes of a voice stand to the side of those of the others, by an \override
 * NoteColumn.force-hshift = #1.5
 */
final class ForcedPlace {
  private static final String STEMS = "Stem.details.beamed-lengths";
  private static final String SHIFT = "NoteColumn.force-hshift";

  /** A slip for a \revert of STEMS, which ends nothing */
  private static final String IDLE = "Stem.beamed-lengths";

  private static final Pattern LENGTHS =
      Pattern.compile("#'\\(\\s*[0-9]*\\.?[0-9]+(\\s+[0-9]*\\.?[0-9]+)*\\s*\\)");

  private static final double MOST_HEADS = 20;

  private ForcedPlace() {}

  static boolean is(String name) {
    return name.equals(STEMS) || name.equals(SHIFT);
  }

  static boolean isStems(String name) {
    return name.equals(STEMS);
  }

  static boolean isIdleRevert(String name, boolean isRevert) {
    return isRevert && name.equals(IDLE);
  }

  static void addTo(Event event, String name, Token direction) {
    if (!(event instanceof Note)) {
      return;
    }
    if (name.equals(SHIFT)) {
      event.forcedShift = Optional.of(Math.round(100 * Double.parseDouble(heads(direction))));
    } else if (DirectionRule.canHave(event, "Beam")) {
      event.beamStems = lengths(direction);
    }
  }

  /** In hundredths of the space between two staff lines, for one beam, for two beams and so on */
  private static List<Long> lengths(Token direction) {
    String value = DirectionRule.value(direction);
    List<Long> lengths = new ArrayList<Long>();
    for (String length : value.replaceAll("[#'()]", "").trim().split("\\s+")) {
      lengths.add(Math.round(100 * Double.parseDouble(length)));
    }
    return lengths;
  }

  /** 1.5 for a #1.5, and for a #'1.5, which is the same */
  private static String heads(Token direction) {
    return DirectionRule.value(direction).replaceFirst("^#'?", "");
  }

  static void check(String name, Token token) {
    if (name.equals(STEMS) && !areLengths(token)) {
      throw CompileError.at(
          token,
          "these are the lengths of stems at one beam, at two beams and so on, in spaces between"
              + " staff lines, as in \\override Stem.details.beamed-lengths = #'(5 3.5), and at"
              + " most 100 of them");
    }
    if (name.equals(SHIFT) && !isShift(heads(token))) {
      throw CompileError.at(
          token,
          "this is how far a voice stands to the right of the others, or to the left below 0, in"
              + " widths of a head, as in \\override NoteColumn.force-hshift = #1.5, and at most 20"
              + " of them");
    }
  }

  private static boolean areLengths(Token token) {
    if (!LENGTHS.matcher(DirectionRule.value(token)).matches()) {
      return false;
    }
    for (long length : lengths(token)) {
      if (length > 10000) {
        return false;
      }
    }
    return true;
  }

  private static boolean isShift(String heads) {
    return SignLook.isNumber("#" + heads) && Math.abs(Double.parseDouble(heads)) <= MOST_HEADS;
  }
}
