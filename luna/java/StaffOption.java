package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import java.util.Optional;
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

  /** The same two as an \override; the second one is only for the first system */
  private static final String REMOVES_EMPTY = "VerticalAxisGroup.remove-empty";

  private static final String REMOVES_FIRST = "VerticalAxisGroup.remove-first";

  /** Whether this is not one of the words of a staff, such as its instrumentName */
  static boolean isOption(LunaParser.FieldContext field) {
    return Tree.has(field.FIELD_OVERRIDE()) && !isWhenEmpty(field) || isPlain(field);
  }

  private static boolean isPlain(LunaParser.FieldContext field) {
    String name = field.name.getText();
    return name.equals(DRUM_STYLE) || isOfVoices(name);
  }

  /** Whether it says how all voices of the staff look; FingerDirection and so on read these */
  private static boolean isOfVoices(String name) {
    return FingerDirection.isName(name)
        || ArpeggioReader.isName(name)
        || SwitchGroup.isName(name)
        || SignLook.canBeForStaff(name);
  }

  static boolean isWhenEmpty(LunaParser.FieldContext field) {
    String name = field.name.getText();
    boolean isOverride = Tree.has(field.FIELD_OVERRIDE());
    return isOverride
        ? name.equals(REMOVES_EMPTY) || name.equals(REMOVES_FIRST)
        : name.equals(REMOVE_EMPTY) || name.equals(REMOVE_ALL_EMPTY);
  }

  /**
   * \with { \RemoveEmptyStaves } -> LeftOut, a diana_music WhenEmpty; Kept without one
   *
   * @param all those of the groups around the staff, from the outside in, and then its own: the
   *     last one that says something counts
   */
  static String whenEmpty(List<LunaParser.WithContext> all) {
    boolean isLeftOut = false;
    boolean isLeftOutAtStart = false;
    for (LunaParser.WithContext with : all) {
      for (LunaParser.FieldContext field : with.field()) {
        if (!isWhenEmpty(field)) {
          continue;
        }
        String name = field.name.getText();
        if (Tree.has(field.FIELD_OVERRIDE())) {
          boolean isOn = isOn(field);
          isLeftOut = name.equals(REMOVES_EMPTY) ? isOn : isLeftOut;
          isLeftOutAtStart = name.equals(REMOVES_FIRST) ? isOn : isLeftOutAtStart;
          continue;
        }
        if (Tree.has(field.EQUALS())) {
          throw CompileError.at(field, name + " has nothing after it: write it without the =");
        }
        isLeftOut = true;
        isLeftOutAtStart = isLeftOutAtStart || name.equals(REMOVE_ALL_EMPTY);
      }
    }
    if (!isLeftOut) {
      return "Kept";
    }
    return isLeftOutAtStart ? "LeftOutAtStartToo" : "LeftOut";
  }

  private static boolean isOn(LunaParser.FieldContext field) {
    String value = Tree.has(field.code) ? field.code.getText() : "";
    if (!value.matches("##?[tf]")) {
      throw CompileError.at(
          field,
          field.name.getText()
              + " is ##t or ##f, as in \\override "
              + field.name.getText()
              + " = ##t");
    }
    return value.endsWith("t");
  }

  /** A \new Dynamics has no name, no lines and no clef, and does not sound */
  static void checkDynamics(LunaParser.StaffContext staff) {
    if (!Tree.has(staff.with())) {
      return;
    }
    Optional<Token> token =
        staff.with().looks.isEmpty()
            ? Optional.<Token>empty()
            : Optional.of(staff.with().looks.get(0));
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (!isWhenEmpty(field)) {
        token = Optional.ofNullable(field.name);
      }
    }
    if (token.isPresent()) {
      throw CompileError.at(
          token.get(),
          "a \\new Dynamics has only \\RemoveEmptyStaves or \\RemoveAllEmptyStaves in its \\with");
    }
  }

  /** Whether a # is after the = of this */
  static boolean isName(String name) {
    boolean isOwn = name.equals(DRUM_STYLE) || name.equals(LINE_COUNT);
    return isOwn || isOfVoices(name) || TabOption.isName(name) || GroupSign.isName(name);
  }

  /** Only a staff has these, and not a piano or a group */
  static void refuse(Optional<LunaParser.WithContext> with) {
    if (!with.isPresent()) {
      return;
    }
    for (LunaParser.FieldContext field : with.get().field()) {
      boolean isOfStaff = isOption(field) && !GroupDistance.isField(field);
      if (isOfStaff || TabOption.isName(field.name.getText())) {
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
    Optional<LunaParser.FieldContext> found = find(staff, false);
    if (!found.isPresent()) {
      return "Set";
    }
    LunaParser.FieldContext field = found.get();
    if (!StaffReader.isForDrums(staff)) {
      throw CompileError.at(field, "only a \\new DrumStaff has a " + DRUM_STYLE);
    }
    Optional<String> style =
        Tree.has(field.code) ? DrumReader.style(field.code.getText()) : Optional.<String>empty();
    if (!style.isPresent()) {
      throw CompileError.at(
          field,
          DRUM_STYLE
              + " needs the name of a style, as in "
              + DRUM_STYLE
              + " = #timbales-style: there are also #congas-style, #bongos-style, #percussion-style"
              + " and #drums-style");
    }
    return style.get();
  }

  /** \with { fingeringOrientations = #'(left) }, and the same for strings and plucking fingers */
  static FingerDirection fingers(LunaParser.StaffContext staff) {
    FingerDirection fingers = new FingerDirection();
    if (!Tree.has(staff.with())) {
      return fingers;
    }
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (FingerDirection.isName(field.name.getText())) {
        fingers.startWith(field, Tree.has(field.code) ? field.code.getText() : "");
      }
    }
    return fingers;
  }

  /** \with { doubleSlurs = ##t } */
  static SwitchGroup switches(LunaParser.StaffContext staff) {
    SwitchGroup switches = new SwitchGroup();
    if (!Tree.has(staff.with())) {
      return switches;
    }
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (SwitchGroup.isName(field.name.getText())) {
        switches.startWith(field);
      }
    }
    return switches;
  }

  /** \with { \override Fingering.padding = #0.2 } */
  static SignLook looks(LunaParser.StaffContext staff) {
    SignLook looks = new SignLook();
    if (!Tree.has(staff.with())) {
      return looks;
    }
    for (LunaParser.FieldContext field : staff.with().field()) {
      if (Tree.has(field.FIELD_OVERRIDE()) && SignLook.canBeForStaff(field.name.getText())) {
        looks.startWith(field);
      }
    }
    return looks;
  }

  /** \with { \override StaffSymbol.line-count = #2 } -> 2, or empty; refused with pitches */
  static Optional<Integer> lineCount(LunaParser.StaffContext staff) {
    Optional<LunaParser.FieldContext> found = find(staff, true);
    if (!found.isPresent()) {
      return Optional.empty();
    }
    LunaParser.FieldContext field = found.get();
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
    String count = Tree.has(field.code) ? field.code.getText().replace("#", "") : "";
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
    return Optional.of(Integer.valueOf(count));
  }

  /** The only \override of a staff, or its only drumStyleTable; empty without one */
  private static Optional<LunaParser.FieldContext> find(
      LunaParser.StaffContext staff, boolean isOverride) {
    if (!Tree.has(staff.with())) {
      return Optional.empty();
    }
    for (LunaParser.FieldContext field : staff.with().field()) {
      boolean isSought = isOption(field) && !isOfVoices(field.name.getText());
      // One for its whole size is read elsewhere
      isSought &= !PassingStaff.isOne(staff) || !StaffSize.isField(field);
      if (isSought && Tree.has(field.FIELD_OVERRIDE()) == isOverride) {
        return Optional.of(field);
      }
    }
    return Optional.empty();
  }

  private static String name(LunaParser.FieldContext field) {
    return !Tree.has(field.FIELD_OVERRIDE()) ? field.name.getText() : "an \\override";
  }
}
