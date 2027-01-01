package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
import org.antlr.v4.runtime.Token;

/**
 * How the right pedal of a piano is written, by a \set Staff.pedalSustainStyle = #'mixed: as the
 * text Ped. and a star, as a bracket, or mixed, which is a Ped. with a line up to where it ends
 */
final class PedalStyle {
  private static final String PROPERTY = "pedalSustainStyle";
  private static final String EXAMPLE = "\\set Staff." + PROPERTY + " = #'mixed";

  private final StaffProperty property = new StaffProperty(PROPERTY);

  /** An event where the pedal moves, for when all staves are read */
  private static final class Move {
    final Event event;
    final int position;
    final StaffSetup staff;

    Move(Event event, int position, StaffSetup staff) {
      this.event = event;
      this.position = position;
      this.staff = staff;
    }
  }

  private final List<Move> moves = new ArrayList<Move>();

  static boolean is(Token change) {
    return SignLook.name(change).endsWith(PROPERTY);
  }

  static void check(Token change) {
    if (!SignLook.name(change).matches("(Staff|Score)\\.[a-zA-Z]+")) {
      throw CompileError.at(
          change, "a pedal is for all voices of a staff: write " + EXAMPLE + ", or Score for all");
    }
    String start = DirectionRule.name(change);
    if (start.equals("\\once")) {
      throw CompileError.at(
          change,
          "a \\once would end before the pedal goes up again: write this without it, and \\unset "
              + SignLook.name(change)
              + " later");
    }
    boolean isValue = DirectionRule.value(change).matches("#'(text|bracket|mixed)");
    if (!start.equals("\\unset") && !isValue) {
      throw CompileError.at(
          change,
          "the signs of a pedal are #'text, which is a Ped. and a star, a #'bracket, or #'mixed,"
              + " which is a Ped. and a line, as in "
              + EXAMPLE);
    }
  }

  void add(Token change, int position, StaffSetup staff) {
    property.add(change, position, staff);
  }

  /** Every event, as only those where the pedal moves need the style */
  void addEvent(Event event, int position, StaffSetup staff) {
    if (event.marks.pressedPedals.contains("Sustain")
        || event.marks.liftedPedals.contains("Sustain")) {
      moves.add(new Move(event, position, staff));
    }
  }

  /** When all staves are read */
  void addToEvents() {
    for (Move move : moves) {
      String style = style(move.position, move.staff);
      if (!style.equals("Text")) {
        move.event.pedalStyle = Optional.of(style);
      }
      if (move.event.marks.liftedPedals.contains("Sustain")) {
        checkSame(move, style);
      }
    }
  }

  /** The \sustainOn that this one ends must have the same style */
  private void checkSame(Move end, String style) {
    int start = -1;
    for (Move move : moves) {
      boolean isBefore = move.staff == end.staff && move.position < end.position;
      if (isBefore && move.event.marks.pressedPedals.contains("Sustain")) {
        start = Math.max(start, move.position);
      }
    }
    Optional<Token> change = property.at(end.position, end.staff);
    if (start >= 0 && change.isPresent() && !style(start, end.staff).equals(style)) {
      throw CompileError.at(
          change.get(), "the pedal is down here: write this where it goes down the next time");
    }
  }

  /** A diana_music PedalStyle */
  private String style(int position, StaffSetup staff) {
    Optional<Token> change = property.at(position, staff);
    if (!change.isPresent() || DirectionRule.name(change.get()).equals("\\unset")) {
      return "Text";
    }
    String value = DirectionRule.value(change.get()).substring(2);
    return Character.toUpperCase(value.charAt(0)) + value.substring(1);
  }
}
