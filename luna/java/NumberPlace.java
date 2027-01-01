package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.StaffSignChange;
import org.antlr.v4.runtime.Token;

/**
 * Where the numbers of bars are, by \override Score.BarNumber.break-visibility =
 * #end-of-line-invisible: at the end of each line, over the barlines inside it and at its start;
 * usually they are only at the start
 */
final class NumberPlace {
  static final String PROPERTY = "Score.BarNumber.break-visibility";

  /** Each is a diana_music StaffSign, in the order of the three values */
  private static final List<String> SIGNS =
      Arrays.asList("LineEndNumber", "InnerNumber", "LineStartNumber");

  private static final String USUAL = "fft";
  private static final String NOWHERE = "fff";

  private static final Pattern VALUES =
      Pattern.compile("##\\(\\s*#([tf])\\s+#([tf])\\s+#([tf])\\s*\\)");

  /** The three values of each name */
  private static final Map<String, String> NAMES = new HashMap<String, String>();

  static {
    NAMES.put("#all-visible", "ttt");
    NAMES.put("#all-invisible", NOWHERE);
    NAMES.put("#begin-of-line-visible", USUAL);
    NAMES.put("#begin-of-line-invisible", "ttf");
    NAMES.put("#center-visible", "ftf");
    NAMES.put("#center-invisible", "tft");
    NAMES.put("#end-of-line-visible", "tff");
    NAMES.put("#end-of-line-invisible", "ftt");
  }

  private NumberPlace() {}

  /** What an \override or a \revert of it changes: one for each of the three places */
  static List<StaffSignChange> changes(Token token) {
    String places = places(token);
    boolean isOnce = DirectionRule.name(token).equals("\\once");
    if (isOnce && !places.equals(NOWHERE)) {
      throw CompileError.at(
          token,
          "a \\once is only supported for a number that is left out, as in \\once \\override "
              + PROPERTY
              + " = #all-invisible: write this one without it, and \\revert "
              + PROPERTY
              + " in the next bar");
    }
    List<StaffSignChange> changes = new ArrayList<StaffSignChange>();
    for (int i = 0; i < SIGNS.size(); i++) {
      String span = places.charAt(i) == 't' ? "UntilHere" : "FromHere";
      changes.add(
          new StaffSignChange.Builder()
              .sign(SIGNS.get(i))
              .look("Omitted")
              .span(isOnce ? "Here" : span)
              .build());
    }
    return changes;
  }

  private static String places(Token token) {
    if (DirectionRule.name(token).equals("\\revert")) {
      return USUAL;
    }
    String value = DirectionRule.value(token);
    if (NAMES.containsKey(value)) {
      return NAMES.get(value);
    }
    Matcher values = VALUES.matcher(value);
    if (!values.matches()) {
      throw CompileError.at(
          token,
          "this says where the numbers of bars are: #end-of-line-invisible for every bar,"
              + " #all-invisible for none or #begin-of-line-visible for the first one of each line,"
              + " as in \\override "
              + PROPERTY
              + " = #end-of-line-invisible");
    }
    return values.group(1) + values.group(2) + values.group(3);
  }
}
