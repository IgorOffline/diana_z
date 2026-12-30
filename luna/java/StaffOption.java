package luna;

import compiler.CompileError;
import org.antlr.v4.runtime.Token;

/**
 * Reads what a \with says about a staff besides its names: its lines, which drums it is for, and
 * whether it is left out where it is empty
 */
final class StaffOption {
  static final int MOST_LINES = 5;

  private static final String DRUM_STYLE = "drumStyleTable";
  private static final String LINE_COUNT = "StaffSymbol.line-count";
  private static final String REMOVE_EMPTY = "\\RemoveEmptyStaves";
  private static final String REMOVE_ALL_EMPTY = "\\RemoveAllEmptyStaves";

  /** Whether this is not one of the words of a staff, such as its instrumentName */
  static boolean isOption(LunaParser.FieldContext field) {
    return field.FIELD_OVERRIDE() != null || field.name.getText().equals(DRUM_STYLE);
  }

  /** Whether this is a \RemoveEmptyStaves or \RemoveAllEmptyStaves */
  static boolean isWhenEmpty(LunaParser.FieldContext field) {
    String name = field.name.getText();
    return name.equals(REMOVE_EMPTY) || name.equals(REMOVE_ALL_EMPTY);
  }

  /**
   * \with { \RemoveEmptyStaves } -> LeftOut, a diana_music WhenEmpty; Kept without one. Where a
   * staff and a group around it have one each, that for all systems counts, which is the later of
   * them
   */
  static String whenEmpty(LunaParser.WithContext ctx, String around) {
    String found = around;
    if (ctx == null) {
      return found;
    }
    for (LunaParser.FieldContext field : ctx.field()) {
      if (!isWhenEmpty(field)) {
        continue;
      }
      String name = field.name.getText();
      if (field.EQUALS() != null) {
        throw CompileError.at(field, name + " has nothing after it: write it without the =");
      }
      if (name.equals(REMOVE_ALL_EMPTY)) {
        found = "LeftOutAtStartToo";
      } else if (found.equals("Kept")) {
        found = "LeftOut";
      }
    }
    return found;
  }

  /** A \new Dynamics has no name, no lines and no clef, and does not sound */
  static void checkDynamics(LunaParser.StaffContext staff) {
    if (staff.with() == null) {
      return;
    }
    Token token = staff.with().looks.isEmpty() ? null : staff.with().looks.get(0);
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (!isWhenEmpty(field)) {
        token = field.name;
      }
    }
    if (token != null) {
      throw CompileError.at(
          token,
          "a \\new Dynamics has only \\RemoveEmptyStaves or \\RemoveAllEmptyStaves in its \\with");
    }
  }

  /** Whether a # is after the = of this */
  static boolean isName(String name) {
    return name.equals(DRUM_STYLE) || name.equals(LINE_COUNT);
  }

  /** Only a staff has these, and not a piano or a group */
  static void refuse(LunaParser.WithContext ctx) {
    if (ctx == null) {
      return;
    }
    for (LunaParser.FieldContext field : ctx.field()) {
      if (isOption(field)) {
        throw CompileError.at(
            field, name(field) + " is for a single staff: write it in the \\with of that one");
      }
    }
  }

  /**
   * \with { drumStyleTable = #timbales-style } -> Timbales, and Set for a drum set without one: a
   * diana_music DrumStyle; refuses it on other staves
   */
  static String drumStyle(LunaParser.StaffContext staff) {
    LunaParser.FieldContext field = find(staff, false);
    if (field == null) {
      return "Set";
    }
    if (!StaffReader.isForDrums(staff)) {
      throw CompileError.at(field, "only a \\new DrumStaff has a " + DRUM_STYLE);
    }
    String style = field.code == null ? null : DrumReader.style(field.code.getText());
    if (style == null) {
      throw CompileError.at(
          field,
          DRUM_STYLE
              + " needs the name of a style, as in "
              + DRUM_STYLE
              + " = #timbales-style: there are also #congas-style, #bongos-style, #percussion-style"
              + " and #drums-style");
    }
    return style;
  }

  /**
   * \with { \override StaffSymbol.line-count = #2 } -> 2, and null without one; refuses it where
   * the notes have pitches
   */
  static Integer lineCount(LunaParser.StaffContext staff) {
    LunaParser.FieldContext field = find(staff, true);
    if (field == null) {
      return null;
    }
    if (!field.name.getText().equals(LINE_COUNT)) {
      throw CompileError.at(
          field,
          "an \\override of "
              + field.name.getText()
              + " is not supported: only that of "
              + LINE_COUNT
              + " is");
    }
    if (!StaffReader.isForDrums(staff) && !StaffReader.isRhythmic(staff)) {
      throw CompileError.at(
          field, "only a \\new DrumStaff or a \\new RhythmicStaff can have fewer lines than 5");
    }
    String count = field.code == null ? "" : field.code.getText().replace("#", "");
    if (!count.matches("[1-" + MOST_LINES + "]")) {
      throw CompileError.at(
          field,
          LINE_COUNT
              + " needs a number from 1 to "
              + MOST_LINES
              + ", as in \\override "
              + LINE_COUNT
              + " = #2");
    }
    return Integer.valueOf(count);
  }

  /** The only \override of a staff, or its only drumStyleTable; null without one */
  private static LunaParser.FieldContext find(LunaParser.StaffContext staff, boolean isOverride) {
    if (staff.with() == null) {
      return null;
    }
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (isOption(field) && (field.FIELD_OVERRIDE() != null) == isOverride) {
        return field;
      }
    }
    return null;
  }

  private static String name(LunaParser.FieldContext field) {
    return field.FIELD_OVERRIDE() == null ? field.name.getText() : "an \\override";
  }
}
