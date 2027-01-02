package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;

/**
 * Reads how small a staff is from its \with: fontSize = #-4 is for its notes and signs, and
 * \override StaffSymbol.staff-space = #(magstep -4) for its lines; both are for the same size
 */
final class StaffSize {
  private static final String SIGNS = "fontSize";
  private static final String LINES = "StaffSymbol.staff-space";

  /** Six steps down are half as large, and nobody can read much less than that */
  private static final int SMALLEST = -6;

  private static final String BOTH =
      "a smaller staff needs both fontSize = #-4 and \\override StaffSymbol.staff-space ="
          + " #(magstep -4), with the same number from -1 to -6";

  static boolean isField(LunaParser.FieldContext field) {
    String name = field.name.getText();
    return Tree.has(field.FIELD_OVERRIDE()) ? name.equals(LINES) : name.equals(SIGNS);
  }

  /** -4 for a staff whose notes and lines are four steps smaller, and 0 for a usual one */
  static int of(Optional<LunaParser.WithContext> with) {
    Optional<LunaParser.FieldContext> signs = Optional.empty();
    Optional<LunaParser.FieldContext> lines = Optional.empty();
    if (with.isPresent()) {
      for (LunaParser.FieldContext field : with.get().field()) {
        if (isField(field) && Tree.has(field.FIELD_OVERRIDE())) {
          lines = Optional.of(field);
        } else if (isField(field)) {
          signs = Optional.of(field);
        }
      }
    }
    if (!signs.isPresent() && !lines.isPresent()) {
      return 0;
    }
    if (!signs.isPresent() || !lines.isPresent()) {
      throw CompileError.at(signs.isPresent() ? signs.get() : lines.get(), BOTH);
    }
    int size = steps(signs.get(), "#?(-?[0-9]+)");
    if (steps(lines.get(), "#\\(\\s*magstep\\s+(-?[0-9]+)\\s*\\)") != size) {
      throw CompileError.at(lines.get(), BOTH);
    }
    return size;
  }

  private static int steps(LunaParser.FieldContext field, String form) {
    String value = Tree.has(field.code) ? field.code.getText() : "";
    String number = value.replaceFirst("^" + form + "$", "$1");
    if (!value.matches(form) || !number.matches("-[1-9]") || Integer.parseInt(number) < SMALLEST) {
      throw CompileError.at(field, BOTH);
    }
    return Integer.parseInt(number);
  }
}
