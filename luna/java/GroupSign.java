package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;

/**
 * What is in front of the staves of a group: the brace of a piano and the bracket of other players,
 * or what its \with { systemStartDelimiter = #'SystemStartBrace } says
 */
final class GroupSign {
  private static final String NAME = "systemStartDelimiter";
  private static final String REMOVED = "System_start_delimiter_engraver";

  private GroupSign() {}

  /** Whether this is for such a sign, or is a \remove, of which there is no other one */
  static boolean isField(LunaParser.FieldContext field) {
    return field.name.getText().equals(NAME) || isRemoval(field);
  }

  static boolean isName(String name) {
    return name.equals(NAME);
  }

  private static boolean isRemoval(LunaParser.FieldContext field) {
    return field.name.getText().startsWith("\\remove");
  }

  /** The GroupSign of diana_music for a group with this \with, which usually has this one */
  static String read(Optional<LunaParser.WithContext> with, String usual) {
    String sign = usual;
    if (!with.isPresent()) {
      return sign;
    }
    boolean isRemoved = false;
    for (LunaParser.FieldContext field : with.get().field()) {
      if (isRemoval(field)) {
        checkRemoval(field);
        isRemoved = true;
      } else if (isField(field)) {
        sign = sign(field);
      }
    }
    return isRemoved ? "Nothing" : sign;
  }

  private static void checkRemoval(LunaParser.FieldContext field) {
    String name = field.name.getText().replaceFirst("^\\\\remove\\s*", "").replace("\"", "");
    if (!name.equals(REMOVED) || Tree.has(field.EQUALS())) {
      throw CompileError.at(
          field,
          "only \\remove "
              + REMOVED
              + " is supported in a \\with, for a group without a brace or bracket");
    }
  }

  private static String sign(LunaParser.FieldContext field) {
    switch (Tree.has(field.code) ? field.code.getText() : "") {
      case "#'SystemStartBrace":
        return "Brace";
      case "#'SystemStartBracket":
        return "Bracket";
      case "#'SystemStartBar":
        // The line that is in front of all staves anyway
        return "Nothing";
      default:
        throw CompileError.at(
            field,
            "what is in front of a group is a brace with #'SystemStartBrace, a bracket with"
                + " #'SystemStartBracket or only a line with #'SystemStartBar, as in "
                + NAME
                + " = #'SystemStartBrace");
    }
  }

  /** A single staff has none of these */
  static void refuse(Optional<LunaParser.WithContext> with) {
    if (!with.isPresent()) {
      return;
    }
    for (LunaParser.FieldContext field : with.get().field()) {
      if (isField(field)) {
        throw CompileError.at(
            field,
            (isRemoval(field) ? "this \\remove" : NAME)
                + " is for a group of staves: write it in the \\with of a \\new StaffGroup or the"
                + " like");
      }
    }
  }
}
