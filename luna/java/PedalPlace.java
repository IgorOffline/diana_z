package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Music.Event;
import org.antlr.v4.runtime.Token;

/**
 * Where the signs of the pedals are in a \new Dynamics: an \override SustainPedal.self-alignment-X
 * = #LEFT starts them at their note, and an outside-staff-priority says which pedal is over the
 * other one
 */
final class PedalPlace {
  static final String PRIORITY = "outside-staff-priority";

  private static final String SUSTAIN = "SustainPedal.";
  private static final String SOFT = "UnaCordaPedal.";
  private static final List<String> ALL =
      Arrays.asList(
          SUSTAIN + SignLook.ALIGNMENT,
          SOFT + SignLook.ALIGNMENT,
          SUSTAIN + PRIORITY,
          SOFT + PRIORITY);

  private PedalPlace() {}

  static boolean is(String name) {
    return ALL.contains(name);
  }

  /**
   * Whether it does nothing: in a staff with notes the pedals are those of the whole staff, and
   * this is only for one voice
   */
  static boolean isWithoutEffect(Token direction, StaffSetup staff) {
    boolean isPlace = direction.getType() == LunaLexer.SIGN_LOOK && is(SignLook.name(direction));
    return isPlace && !staff.isDynamics;
  }

  static void check(Token token) {
    String name = SignLook.name(token);
    String value = DirectionRule.value(token);
    if (name.endsWith(PRIORITY) && !SignLook.isNumber(value)) {
      throw CompileError.at(
          token,
          "the pedal with the lower number is under the other one: write a number, as in"
              + " \\override "
              + name
              + " = #1");
    }
    if (!name.endsWith(PRIORITY) && !SignLook.isShare(value)) {
      throw CompileError.at(
          token,
          "the sign of a pedal starts at its note with #LEFT, ends there with #RIGHT, or has its"
              + " middle there with #CENTER, as in \\override "
              + name
              + " = #LEFT; a number for it is from -10 to 10");
    }
  }

  /**
   * @param changes each \override that counts for the event
   */
  static void addTo(Event event, Map<String, Token> changes) {
    boolean hasSustain = moves(event, "Sustain");
    boolean hasSoft = moves(event, "Soft");
    if (!hasSustain && !hasSoft) {
      return;
    }
    checkOrder(changes);
    if (hasSustain) {
      event.sustainAlignment = alignment(changes, SUSTAIN);
    }
    if (hasSoft) {
      event.softAlignment = alignment(changes, SOFT);
    }
  }

  private static boolean moves(Event event, String pedal) {
    return event.marks.pressedPedals.contains(pedal) || event.marks.liftedPedals.contains(pedal);
  }

  private static Optional<Long> alignment(Map<String, Token> changes, String sign) {
    return Optional.ofNullable(changes.get(sign + SignLook.ALIGNMENT)).map(SignLook::share);
  }

  /** An una corda is always under a Ped., which is so when it has the lower number */
  private static void checkOrder(Map<String, Token> changes) {
    Optional<Token> soft = Optional.ofNullable(changes.get(SOFT + PRIORITY));
    Optional<Token> sustain = Optional.ofNullable(changes.get(SUSTAIN + PRIORITY));
    if (!soft.isPresent()) {
      return;
    }
    if (!sustain.isPresent()
        || SignLook.hundredths(soft.get()) >= SignLook.hundredths(sustain.get())) {
      throw CompileError.at(
          soft.get(),
          "an una corda over a Ped. is not supported: give it the lower number, as in \\override "
              + SOFT
              + PRIORITY
              + " = #1 and \\override "
              + SUSTAIN
              + PRIORITY
              + " = #2");
    }
  }
}
