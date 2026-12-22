package diana;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;
import org.antlr.v4.runtime.Token;

/** What Diana can calculate, and the function of the diana_math crate that does it */
final class DianaOperations {

  private DianaOperations() {}

  /**
   * A value and its type, once it is Rust; at is where to point when it is wrong
   *
   * @param isWritten in the program, unlike the answer of an operation
   */
  record Typed(String type, String rust, Token at, boolean isWritten) {}

  /** How many values an operation takes */
  private enum Count {
    ANY,
    ONE,
    /** The value, and the low and high end of its range */
    THREE,
    /** At least two, and the answer is true or false */
    COMPARED
  }

  private enum Takes {
    NUMBERS("numbers"),
    DECIMALS("decimal numbers (f32 or f64)"),
    BOOLS("true or false"),
    /** Not decimal numbers, as those are seldom exactly the same */
    EXACT("whole numbers, or true and false");

    private final String words;

    Takes(String words) {
      this.words = words;
    }

    boolean allows(String type) {
      return switch (this) {
        case NUMBERS -> DianaLiterals.isNumber(type);
        case DECIMALS -> DianaLiterals.isDecimal(type);
        case BOOLS -> type.equals("bool");
        case EXACT -> type.equals("bool") || DianaLiterals.isWhole(type);
      };
    }
  }

  private record Operation(String rust, Count count, Takes takes) {}

  private static final Map<String, Operation> OPERATIONS = new HashMap<>();

  static {
    for (String name : List.of("add", "sub", "mul", "div", "min", "max")) {
      OPERATIONS.put("math_" + name, new Operation(name, Count.ANY, Takes.NUMBERS));
    }
    OPERATIONS.put("math_mod", new Operation("modulo", Count.ANY, Takes.NUMBERS));
    OPERATIONS.put("math_hypot", new Operation("hypot", Count.ANY, Takes.DECIMALS));
    OPERATIONS.put("math_abs", new Operation("abs", Count.ONE, Takes.NUMBERS));
    for (String name : List.of("floor", "ceil", "round", "sin", "cos")) {
      OPERATIONS.put("math_" + name, new Operation(name, Count.ONE, Takes.DECIMALS));
    }
    for (String name : List.of("clamp", "wrap")) {
      OPERATIONS.put("math_" + name, new Operation(name, Count.THREE, Takes.NUMBERS));
    }
    for (String name : List.of("less", "less_eq", "greater", "greater_eq")) {
      OPERATIONS.put(name, new Operation(name, Count.COMPARED, Takes.NUMBERS));
    }
    for (String name : List.of("eq", "not_eq")) {
      OPERATIONS.put(name, new Operation(name, Count.COMPARED, Takes.EXACT));
    }
    for (String name : List.of("and", "or")) {
      OPERATIONS.put(name, new Operation(name, Count.COMPARED, Takes.BOOLS));
    }
  }

  static boolean exists(String name) {
    return OPERATIONS.containsKey(name) || castTo(name) != null;
  }

  /**
   * math_add 1_i32 2_i32 -> diana_math::add(1i32, &[2i32]); as_f32 count_u32 ->
   * diana_math::cast::<f32>(count)
   *
   * @param soFar what comes before `then`, which is the first value; null when there is no `then`
   */
  static Typed apply(Token op, Typed soFar, List<Typed> written) {
    String name = op.getText();
    if (!exists(name)) {
      throw CompileError.at(op, "unknown operation '" + name + "'");
    }
    if (written.isEmpty() && soFar == null) {
      throw CompileError.at(op, name + " needs a value after it");
    }
    Typed first = soFar == null ? written.get(0) : soFar;
    List<Typed> others = soFar == null ? written.subList(1, written.size()) : written;
    String to = castTo(name);
    if (to != null) {
      return cast(op, to, first, others);
    }

    Operation operation = OPERATIONS.get(name);
    checkCount(op, operation.count, soFar != null, others.size());
    if (!operation.takes.allows(first.type)) {
      throw CompileError.at(
          first.at, name + " takes " + operation.takes.words + ", not " + first.type);
    }
    for (Typed other : others) {
      if (!other.type.equals(first.type)) {
        boolean castable = DianaLiterals.isNumber(other.type);
        throw CompileError.at(
            other.at,
            name
                + " needs values of one type, got "
                + first.type
                + " and then "
                + other.type
                + " '"
                + other.at.getText()
                + "'"
                + (castable ? " (cast it in a val first, with as_" + first.type + ")" : ""));
      }
    }

    String rest = others.stream().map(Typed::rust).collect(Collectors.joining(", "));
    String values =
        switch (operation.count) {
          case ONE -> first.rust;
          case THREE -> first.rust + ", " + rest;
          case ANY, COMPARED -> first.rust + ", &[" + rest + "]";
        };
    return new Typed(
        operation.count == Count.COMPARED ? "bool" : first.type,
        "diana_math::" + operation.rust + "(" + values + ")",
        op,
        false);
  }

  /** others is how many values there are apart from the first */
  private static void checkCount(Token op, Count count, boolean then, int others) {
    String needed =
        switch (count) {
          case ANY -> then && others == 0 ? "a value after it" : null;
          case ONE -> others != 0 ? (then ? "nothing after it" : "one value") : null;
          case THREE ->
              others == 2 ? null : (then ? "" : "a value, and then ") + "a low and a high end";
          case COMPARED -> others != 0 ? null : then ? "a value after it" : "at least two values";
        };
    if (needed != null) {
      throw CompileError.at(
          op, op.getText() + " needs " + needed + ", got " + (then ? others : others + 1));
    }
  }

  private static Typed cast(Token op, String to, Typed value, List<Typed> others) {
    if (!others.isEmpty()) {
      throw CompileError.at(others.get(0).at, op.getText() + " casts one value at a time");
    }
    if (!DianaLiterals.isNumber(value.type)) {
      throw CompileError.at(value.at, "cannot cast " + value.type + " to " + to);
    }
    if (value.type.equals(to)) {
      String what = value.isWritten ? "'" + value.at.getText() + "'" : "what comes before then";
      throw CompileError.at(op, what + " already is " + to);
    }
    return new Typed(to, "diana_math::cast::<" + to + ">(" + value.rust + ")", op, false);
  }

  /** as_f32 -> f32, and null for anything that is not a cast */
  private static String castTo(String name) {
    String to = name.startsWith("as_") ? name.substring("as_".length()) : "";
    return DianaLiterals.isNumber(to) ? to : null;
  }
}
