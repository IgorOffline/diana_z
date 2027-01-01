package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Sheet.ChangeGroup;
import org.antlr.v4.runtime.Token;

/**
 * How far the brackets of each \ottava are from the notes, by an \override
 * Staff.OttavaBracket.padding = #2 for one staff or an \override Score.OttavaBracket.padding = #2
 * for all of them, in any voice
 */
final class OttavaPadding {
  private static final String PROPERTY = "OttavaBracket.padding";
  private static final String STAFF = "Staff." + PROPERTY;
  private static final String SCORE = "Score." + PROPERTY;

  /** An \ottava that starts a bracket, for when all staves are read */
  private static final class Bracket {
    final ChangeGroup changes;
    final int position;
    final StaffSetup staff;

    Bracket(ChangeGroup changes, int position, StaffSetup staff) {
      this.changes = changes;
      this.position = position;
      this.staff = staff;
    }
  }

  private final StaffProperty property = new StaffProperty(PROPERTY);

  private final List<Bracket> brackets = new ArrayList<Bracket>();

  static boolean has(String sign, String property) {
    return (sign + "." + property).endsWith(PROPERTY);
  }

  static boolean is(Token change) {
    return SignLook.name(change).endsWith(PROPERTY);
  }

  /** Stops at one that is only for a voice, or at a value that it cannot have */
  static void check(Token change) {
    String name = SignLook.name(change);
    if (!name.equals(STAFF) && !name.equals(SCORE)) {
      throw CompileError.at(
          change,
          "the bracket of an \\ottava is for all voices of a staff: write "
              + STAFF
              + ", or "
              + SCORE
              + " for all staves");
    }
    boolean isRevert = DirectionRule.name(change).equals("\\revert");
    if (!isRevert && !SignLook.isDistance(DirectionRule.value(change))) {
      throw CompileError.at(
          change,
          "this padding is how far the bracket of an \\ottava is from the staff and its notes, in"
              + " spaces between staff lines, as in \\override "
              + STAFF
              + " = #2, and at most 100 of them");
    }
  }

  void add(Token change, int position, StaffSetup staff) {
    property.add(change, position, staff);
  }

  void addBracket(ChangeGroup group, int position, StaffSetup staff) {
    brackets.add(new Bracket(group, position, staff));
  }

  /** When all staves are read */
  void addToBrackets() {
    for (Bracket bracket : brackets) {
      Optional<Token> padding = property.at(bracket.position, bracket.staff);
      if (padding.isPresent()) {
        bracket.changes.ottavaPadding = Optional.of(SignLook.padding(padding.get()));
      }
    }
  }
}
