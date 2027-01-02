package luna;

import compiler.CompileError;
import compiler.Tree;
import java.math.BigDecimal;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Sheet.PianoStaff;
import luna.Sheet.StaffDistance;
import luna.Sheet.StaffGroup;

/**
 * How far apart the staves of a piano or a group are, by each \override
 * StaffGrouper.staff-staff-spacing.basic-distance = #12 in its \with, and how far the next staff
 * after them is, by those of its staffgroup-staff-spacing
 */
final class GroupDistance {
  private static final String START = "StaffGrouper.";
  private static final String IN_GROUP = "staff-staff-spacing.";
  private static final String AFTER_GROUP = "staffgroup-staff-spacing.";
  private static final String BASIC = "basic-distance";
  private static final String MINIMUM = "minimum-distance";
  private static final String PADDING = "padding";

  /** How much a page may stretch the room between staves to fill itself; Luna does not */
  private static final String STRETCH = "stretchability";

  private static final List<String> PARTS = Arrays.asList(BASIC, MINIMUM, PADDING, STRETCH);

  /** In hundredths of the distance between two staff lines, as all others here */
  private static final Map<String, Integer> USUAL = new HashMap<String, Integer>();

  static {
    USUAL.put(IN_GROUP + BASIC, 900);
    USUAL.put(IN_GROUP + MINIMUM, 700);
    USUAL.put(IN_GROUP + PADDING, 100);
    USUAL.put(AFTER_GROUP + BASIC, 1050);
    USUAL.put(AFTER_GROUP + MINIMUM, 800);
    USUAL.put(AFTER_GROUP + PADDING, 100);
  }

  private GroupDistance() {}

  static boolean isField(LunaParser.FieldContext field) {
    return Tree.has(field.FIELD_OVERRIDE()) && field.name.getText().startsWith(START);
  }

  /** Those that the \with of a group gives, by their names without the StaffGrouper */
  static Map<String, Integer> read(Optional<LunaParser.WithContext> with) {
    Map<String, Integer> given = new HashMap<String, Integer>();
    if (!with.isPresent()) {
      return given;
    }
    for (LunaParser.FieldContext field : with.get().field()) {
      if (!isField(field)) {
        continue;
      }
      String name = field.name.getText().substring(START.length());
      String part = name.substring(name.indexOf('.') + 1);
      boolean isKnown =
          (name.startsWith(IN_GROUP) || name.startsWith(AFTER_GROUP)) && PARTS.contains(part);
      if (!isKnown) {
        throw CompileError.at(
            field,
            START
                + name
                + " is not supported: a group has a basic-distance, a minimum-distance and a"
                + " padding in its staff-staff-spacing and its staffgroup-staff-spacing, as in"
                + " \\override StaffGrouper.staff-staff-spacing.basic-distance = #12");
      }
      String value = Tree.has(field.code) ? field.code.getText().replaceFirst("^#", "") : "";
      String number =
          part.equals(PADDING) ? "[-+]?(\\d{1,3}(\\.\\d*)?|\\.\\d+)" : "\\d{1,3}(\\.\\d*)?|\\.\\d+";
      if (!value.matches(number)) {
        throw CompileError.at(
            field,
            "the "
                + part
                + " of a group is a number of staff spaces up to 999, as in \\override "
                + START
                + name
                + " = #4");
      }
      given.put(name, new BigDecimal(value).movePointRight(2).intValue());
    }
    return given;
  }

  /** For each staff that is in a group with such distances, or in one inside of it */
  static List<StaffDistance> ofStaves(
      List<PianoStaff> pianos, List<StaffGroup> groups, int staves) {
    List<StaffDistance> all = new ArrayList<StaffDistance>();
    for (int i = 0; i < staves; i++) {
      Map<String, Integer> given = new HashMap<String, Integer>();
      // From the outside in, as the last one counts
      for (StaffGroup group : groups) {
        if (group.first <= i && i <= group.last) {
          given.putAll(group.distances);
        }
      }
      for (PianoStaff piano : pianos) {
        if (piano.first <= i && i <= piano.last) {
          given.putAll(piano.distances);
        }
      }
      addTo(all, i, given, IN_GROUP);
      addTo(all, i, given, AFTER_GROUP);
    }
    return all;
  }

  private static void addTo(
      List<StaffDistance> all, int staff, Map<String, Integer> given, String kind) {
    if (!given.containsKey(kind + BASIC)
        && !given.containsKey(kind + MINIMUM)
        && !given.containsKey(kind + PADDING)) {
      return;
    }
    int basic = given.getOrDefault(kind + BASIC, USUAL.get(kind + BASIC));
    int minimum = given.getOrDefault(kind + MINIMUM, USUAL.get(kind + MINIMUM));
    int padding = given.getOrDefault(kind + PADDING, USUAL.get(kind + PADDING));
    boolean isAfterGroup = kind.equals(AFTER_GROUP);
    all.add(new StaffDistance(staff, isAfterGroup, Math.max(basic, minimum), padding));
  }
}
