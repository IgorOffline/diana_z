package luna;

import compiler.CompileError;
import java.math.BigDecimal;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import luna.FretDiagram.Barre;
import luna.FretDiagram.Dot;
import org.antlr.v4.runtime.Token;

/**
 * Reads where the fingers go in \markup \fret-diagram "6-x;5-3;4-2;3-o;2-1;1-o;", where each part
 * has the number of a string and a fret, or in the shorter \fret-diagram-terse "x;3;2;o;1;o;",
 * which has all strings from the lowest one on
 */
final class DiagramReader {
  private static final String EXAMPLE = "\\fret-diagram \"6-x;5-3;4-2;3-o;2-1;1-o;\"";
  private static final String TERSE_EXAMPLE = "\\fret-diagram-terse \"x;3;2;o;1;o;\"";

  private static final int USUAL_STRINGS = 6;
  private static final int MOST_STRINGS = Tuning.MOST_STRINGS;
  private static final int MOST_FRETS = 24;

  /** In percent */
  private static final int SMALLEST = 50;

  private static final int LARGEST = 400;

  private static final String FINGER = "[1-4T]";

  private final Token token;
  private FretDiagram diagram;

  /** Where a barre of the short form starts, by its fret, and all that there were */
  private final Map<Integer, Integer> openBarres = new HashMap<Integer, Integer>();

  private final Map<Integer, Integer> allBarres = new HashMap<Integer, Integer>();

  private DiagramReader(Token token, int strings) {
    this.token = token;
    this.diagram = new FretDiagram(strings);
  }

  /** Whether it is \fret-diagram or one of its other forms, which need a string after them */
  static boolean isCommand(String command) {
    return command.startsWith("\\fret-diagram");
  }

  /** One that has nothing that can be read after it */
  static CompileError withoutString(String command, Token token) {
    if (command.equals("\\fret-diagram") || command.equals("\\fret-diagram-terse")) {
      return CompileError.at(
          token,
          "a "
              + command
              + " needs its strings and frets in quotes, as in "
              + (command.endsWith("terse") ? TERSE_EXAMPLE : EXAMPLE));
    }
    return CompileError.at(
        token, command + " is not supported: write " + EXAMPLE + " or " + TERSE_EXAMPLE);
  }

  /** The grid of a whole \fret-diagram "..." or \fret-diagram-terse "..." */
  static FretDiagram read(Token token) {
    String text = token.getText();
    boolean isTerse = text.startsWith("\\fret-diagram-terse");
    String places = text.substring(text.indexOf('"') + 1, text.length() - 1);
    if (!isTerse) {
      places = places.replaceAll("\\s", "");
    }
    if (!places.endsWith(";")) {
      throw CompileError.at(
          token,
          "each string of this grid has a ; after it, also the last one, as in "
              + (isTerse ? TERSE_EXAMPLE : EXAMPLE));
    }
    String[] parts = places.substring(0, places.length() - 1).split(";", -1);
    DiagramReader reader = new DiagramReader(token, isTerse ? parts.length : USUAL_STRINGS);
    if (isTerse) {
      reader.readTerse(parts);
    } else {
      reader.readLong(parts);
    }
    if (!reader.diagram.showsBarres()) {
      throw reader.error(
          "a barre is at a fret that this grid does not show: it goes as far as its dots do, so"
              + " write those that the barre is for too");
    }
    return reader.diagram;
  }

  /** The grid of x;3-3;2-2;o;1-1;o; with a ; at its end, and with its mistakes at this token */
  static FretDiagram readTerse(String places, Token token) {
    String[] parts = places.substring(0, places.length() - 1).split(";", -1);
    DiagramReader reader = new DiagramReader(token, parts.length);
    reader.readTerse(parts);
    return reader.diagram;
  }

  private CompileError error(String message) {
    return CompileError.at(token, message);
  }

  private void readLong(String[] parts) {
    for (String part : parts) {
      if (part.matches("[a-z]:.*")) {
        readSetting(part, part.substring(2));
      } else {
        readPlace(part);
      }
    }
  }

  /** w:4 for four strings, h:5 for five frets, s:1.5 for its size, f:2 or c:6-1-3 */
  private void readSetting(String part, String value) {
    switch (part.charAt(0)) {
      case 'w':
        setStrings(value);
        return;
      case 'h':
        diagram.leastFrets = number(part, value, MOST_FRETS, "how many frets it shows, as in h:5");
        return;
      case 's':
        diagram.percent = percent(value);
        return;
      case 'f':
        diagram.fingers = fingers(value);
        return;
      case 'c':
        addBarre(part, value.split("-", -1));
        return;
      default:
        throw error(
            "'"
                + part
                + "' is not supported in a \\fret-diagram: there are w:4 for four strings, h:5 for"
                + " five frets, s:1.5 for its size, f:1 or f:2 for its fingers and c:6-1-3 for a"
                + " barre");
    }
  }

  private void setStrings(String value) {
    boolean isFirst =
        diagram.dots.isEmpty()
            && diagram.open.isEmpty()
            && diagram.muted.isEmpty()
            && diagram.barres.isEmpty();
    if (!isFirst) {
      throw error("the w: with how many strings there are is before all strings: w:4;4-2;3-o;");
    }
    FretDiagram before = diagram;
    diagram = new FretDiagram(number("w:" + value, value, MOST_STRINGS, "how many strings it has"));
    diagram.leastFrets = before.leastFrets;
    diagram.percent = before.percent;
    diagram.fingers = before.fingers;
  }

  private int percent(String value) {
    if (value.matches("[0-9]{1,2}(\\.[0-9]{1,2})?")) {
      int percent = new BigDecimal(value).movePointRight(2).intValueExact();
      if (percent >= SMALLEST && percent <= LARGEST) {
        return percent;
      }
    }
    throw error("the s: of a \\fret-diagram is its size, from s:0.5 to s:4, as in s:1.25");
  }

  private String fingers(String value) {
    switch (value) {
      case "0":
        return "Hidden";
      case "1":
        return "InDot";
      case "2":
        return "UnderString";
      default:
        throw error(
            "the f: of a \\fret-diagram is where its fingers are: f:0 for nowhere, f:1 for in the"
                + " dots, or f:2 for under the strings");
    }
  }

  private void addBarre(String part, String[] values) {
    if (values.length != 3) {
      throw error(
          "'" + part + "' needs two strings and a fret, as in c:6-1-3 for a barre from string 6");
    }
    int from = string(part, values[0]);
    int to = string(part, values[1]);
    if (from <= to) {
      throw error("'" + part + "' goes from a lower string to a higher one, as in c:6-1-3");
    }
    diagram.barres.add(new Barre.Builder().from(from).to(to).fret(fret(part, values[2])).build());
  }

  /** 6-x, 1-o, 5-3, or 5-3-2 with a finger */
  private void readPlace(String part) {
    String[] values = part.split("-", -1);
    if (values.length < 2 || values.length > 3) {
      throw error(
          "'"
              + part
              + "' is not a string and its fret, as in 5-3, 5-3-2 with a finger, 6-x or 1-o");
    }
    int string = string(part, values[0]);
    boolean isSign = values[1].equals("x") || values[1].equals("o");
    if (isSign && values.length > 2) {
      throw error("'" + part + "' has a finger, but none is on this string: leave it out");
    }
    if (isSign) {
      addSign(string, values[1]);
      return;
    }
    Optional<String> finger = Optional.empty();
    if (values.length > 2) {
      finger = Optional.of(finger(part, values[2]));
    }
    addDot(string, fret(part, values[1]), finger);
  }

  private void addSign(int string, String sign) {
    if (diagram.hasSign(string)) {
      throw error("string " + string + " has an x or o already");
    }
    if (sign.equals("x")) {
      diagram.muted.add(string);
    } else {
      diagram.open.add(string);
    }
  }

  private void addDot(int string, int fret, Optional<String> finger) {
    diagram.dots.add(new Dot.Builder().string(string).fret(fret).finger(finger).build());
  }

  /** x, o, 3, 3-2 with a finger, and 1-( up to 1-) for a barre; 1 3 for two on one string */
  private void readTerse(String[] parts) {
    if (parts.length > MOST_STRINGS) {
      throw error("a grid has " + MOST_STRINGS + " strings at most");
    }
    for (int i = 0; i < parts.length; i++) {
      for (String each : parts[i].split(" ", -1)) {
        readTersePlace(each, parts.length - i);
      }
    }
    if (!openBarres.isEmpty()) {
      int fret = openBarres.keySet().iterator().next();
      throw error(
          "the barre at fret " + fret + " has no end: write " + fret + "-) at its last string");
    }
  }

  private void readTersePlace(String part, int string) {
    if (part.equals("x") || part.equals("o")) {
      addSign(string, part);
      return;
    }
    if (!part.matches("[0-9]+(-" + FINGER + ")?(-[()])?")) {
      throw error(
          "'"
              + part
              + "' is not for a string of a \\fret-diagram-terse: write x, o, a fret such as 3, 3-2"
              + " with a finger from 1 to 4 or T, 1-( and 1-) for a barre, and one space between"
              + " two frets");
    }
    String[] values = part.split("-");
    int fret = fret(part, values[0]);
    String last = values[values.length - 1];
    if (last.equals("(")) {
      if (allBarres.containsKey(fret)) {
        throw error("there is a barre at fret " + fret + " already");
      }
      openBarres.put(fret, string);
      allBarres.put(fret, string);
    } else if (last.equals(")")) {
      if (!openBarres.containsKey(fret) || openBarres.get(fret) == string) {
        throw error("this barre has no start: write " + fret + "-( at a string before it");
      }
      int from = openBarres.remove(fret);
      diagram.barres.add(new Barre.Builder().from(from).to(string).fret(fret).build());
    }
    boolean hasFinger = values.length > 1 && values[1].matches(FINGER);
    addDot(string, fret, hasFinger ? Optional.of(values[1]) : Optional.<String>empty());
  }

  private int string(String part, String value) {
    if (value.matches("[1-9][0-9]?") && Integer.parseInt(value) <= diagram.strings) {
      return Integer.parseInt(value);
    }
    throw error(
        "'"
            + part
            + "' needs a string from 1 to "
            + diagram.strings
            + ": another number of them is first, as in w:7;");
  }

  private int fret(String part, String value) {
    return number(part, value, MOST_FRETS, "a fret, where o is for an open string");
  }

  private String finger(String part, String value) {
    if (!value.matches(FINGER)) {
      throw error("'" + part + "' needs a finger from 1 to 4, or T for the thumb, as in 5-3-2");
    }
    return value;
  }

  private int number(String part, String value, int most, String what) {
    if (value.matches("[1-9][0-9]?") && Integer.parseInt(value) <= most) {
      return Integer.parseInt(value);
    }
    throw error("'" + part + "' needs a number from 1 to " + most + " for " + what);
  }
}
