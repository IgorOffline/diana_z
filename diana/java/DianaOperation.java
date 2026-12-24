package diana;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import org.antlr.v4.runtime.Token;

/** What Diana can calculate, and the function of the diana_math crate that does it */
final class DianaOperation {

  private DianaOperation() {}

  /**
   * A value and its type, once it is Rust; at is where to point when it is wrong
   *
   * @param rust gives the value away, so a str or an array that is read again is a clone
   * @param place where the value is, to look at it without a clone; a str that is written is a &str
   * @param isWritten in the program, unlike the answer of an operation
   */
  record Typed(String type, String rust, String place, Token at, boolean isWritten) {

    static Typed answer(String type, String rust, Token at) {
      return new Typed(type, rust, rust, at, false);
    }

    /** For a method to come after it: (*READY).then_some(...) */
    String receiver() {
      return rust.startsWith("*") ? "(" + rust + ")" : rust;
    }

    /** Whether it is there, or how long it is, is asked without a clone */
    String asked(String method) {
      return place.replaceFirst("^\\*", "") + "." + method + "()";
    }

    /** A &str: Rust gets there by itself from a String or a shared val */
    String ref() {
      return place.startsWith("\"") ? place : "&" + place.replaceFirst("^\\*", "");
    }
  }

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
        case NUMBERS -> DianaLiteral.isNumber(type);
        case DECIMALS -> DianaLiteral.isDecimal(type);
        case BOOLS -> type.equals("bool");
        case EXACT -> type.equals("bool") || DianaLiteral.isWhole(type);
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

  /** The ones for arrays, for what may be missing, and for text */
  private static final Set<String> OTHERS =
      Set.of("ara_new", "ara_get", "ara_get_so", "ara_len", "so", "so_if", "str_add", "str_len");

  static boolean exists(String name) {
    return OPERATIONS.containsKey(name) || OTHERS.contains(name) || castTo(name) != null;
  }

  /**
   * math_add 1_i32 2_i32 -> diana_math::add(&1i32, &[&2i32]).to_i32(); as_f32 count_u32 ->
   * diana_math::number(&count).to_f32()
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

    if (OTHERS.contains(name)) {
      if (soFar != null && !name.startsWith("str_")) {
        throw CompileError.at(op, name + " cannot come after then, it starts a val of its own");
      }
      return name.startsWith("str_")
          ? str(op, first, others)
          : name.startsWith("ara_") ? ara(op, first, others) : so(op, first, others);
    }

    Operation operation = OPERATIONS.get(name);
    checkCount(op, operation.count, soFar != null, others.size());
    if (!operation.takes.allows(first.type)) {
      throw CompileError.at(
          first.at,
          name + " takes " + operation.takes.words + ", not " + first.type + hint(first.type));
    }
    checkOneType(name, first, others);

    boolean isNumber = DianaLiteral.isNumber(first.type);
    String by = isNumber ? "&" : "";
    String rest = others.stream().map(other -> by + other.rust).collect(Collectors.joining(", "));
    String values =
        switch (operation.count) {
          case ONE -> by + first.rust;
          case THREE -> by + first.rust + ", " + rest;
          case ANY, COMPARED -> by + first.rust + ", &[" + rest + "]";
        };
    boolean isCompared = operation.count == Count.COMPARED;
    String function =
        operation.takes == Takes.EXACT && !isNumber ? operation.rust + "_bool" : operation.rust;
    String answer = "diana_math::" + function + "(" + values + ")";
    return Typed.answer(
        isCompared ? "bool" : first.type, isCompared ? answer : answer + to(first.type), op);
  }

  private static String to(String type) {
    return ".to_" + type + "()";
  }

  /** How to get at a value that may be missing */
  static String hint(String type) {
    return DianaType.isOptional(type)
        ? " (it may be missing: open it with else or with if so first)"
        : "";
  }

  private static void checkOneType(String name, Typed first, List<Typed> others) {
    for (Typed other : others) {
      if (!other.type.equals(first.type)) {
        boolean castable = DianaLiteral.isNumber(other.type) && DianaLiteral.isNumber(first.type);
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
                + (castable
                    ? " (cast it in a val first, with as_" + first.type + ")"
                    : hint(other.type)));
      }
    }
  }

  /**
   * ara_new 2_i32 3_i32 -> vec![2i32, 3i32]; ara_get primes_ara_i32 0_u32 ->
   * primes_ara[diana_math::ara_place(primes_ara.len(), 0u32)]; ara_get_so primes_ara_i32 0_u32 ->
   * primes_ara.get(0u32 as usize).copied()
   */
  private static Typed ara(Token op, Typed first, List<Typed> others) {
    String name = op.getText();
    if (name.equals("ara_new")) {
      if (!DianaType.isSingle(first.type)) {
        throw CompileError.at(
            first.at,
            "an array holds numbers, true and false, or colors, not "
                + first.type
                + hint(first.type));
      }
      checkOneType(name, first, others);
      String rest = others.stream().map(o -> ", " + o.rust).collect(Collectors.joining());
      return Typed.answer(DianaType.ara(first.type), "vec![" + first.rust + rest + "]", op);
    }
    if (!DianaType.isAra(first.type)) {
      throw CompileError.at(
          first.at, name + " takes an array, not " + first.type + hint(first.type));
    }
    boolean isLen = name.equals("ara_len");
    if (others.size() != (isLen ? 0 : 1)) {
      throw CompileError.at(
          op,
          name
              + (isLen ? " needs one array" : " needs an array and an index")
              + ", got "
              + (others.size() + 1));
    }
    if (isLen) {
      return Typed.answer("u32", "diana_math::ara_len(" + first.asked("len") + ")", op);
    }
    Typed index = others.get(0);
    if (!index.type.equals("u32")) {
      throw CompileError.at(
          index.at, "an index is u32, and the first one is 0_u32, got " + index.type);
    }
    String element = DianaType.element(first.type);
    // An array is always a val here, never an answer, so it can be named twice
    String ara = first.place.replaceFirst("^\\*", "");
    if (name.equals("ara_get")) {
      String place = "diana_math::ara_place(" + first.asked("len") + ", " + index.rust + ")";
      return Typed.answer(element, ara + "[" + place + "]", op);
    }
    return Typed.answer(element + "?", ara + ".get(" + index.rust + " as usize).copied()", op);
  }

  /**
   * so found_i32? -> found.is_some(); so_if ready_bool 2_u32 -> ready.then_some(2u32), so it is
   * missing when ready is false
   */
  private static Typed so(Token op, Typed first, List<Typed> others) {
    if (op.getText().equals("so")) {
      if (!others.isEmpty()) {
        throw CompileError.at(op, "so needs one value, got " + (others.size() + 1));
      }
      return Typed.answer("bool", checkOptional(first).asked("is_some"), op);
    }
    if (others.size() != 1) {
      throw CompileError.at(
          op, "so_if needs true or false, and then one value, got " + (others.size() + 1));
    }
    if (!first.type.equals("bool")) {
      throw CompileError.at(first.at, "so_if needs true or false first, got " + first.type);
    }
    Typed value = others.get(0);
    if (DianaType.isOptional(value.type)) {
      throw CompileError.at(value.at, "'" + value.at.getText() + "' may already be missing");
    }
    if (value.type.equals("str")) {
      throw CompileError.at(value.at, "a str is never missing, use empty_str for that");
    }
    return Typed.answer(value.type + "?", first.receiver() + ".then_some(" + value.rust + ")", op);
  }

  /** What `else`, `so` and `no` look at has to be something that may be missing */
  static Typed checkOptional(Typed value) {
    if (!DianaType.isOptional(value.type)) {
      throw CompileError.at(
          value.at,
          (value.isWritten
                  ? "'" + value.at.getText() + "'"
                  : "what " + value.at.getText() + " gives")
              + " is "
              + value.type
              + ", which is never missing");
    }
    return value;
  }

  /** str_add title_str 3_u32 -> diana_math::str_add(&title, &[&3u32]) */
  private static Typed str(Token op, Typed first, List<Typed> others) {
    String name = op.getText();
    if (!first.type.equals("str")) {
      throw CompileError.at(first.at, name + " starts with a str, not " + first.type);
    }
    if (name.equals("str_len")) {
      if (!others.isEmpty()) {
        throw CompileError.at(others.get(0).at, "str_len measures one str at a time");
      }
      return Typed.answer("u32", "diana_math::str_len(" + first.ref() + ")", op);
    }
    if (others.isEmpty()) {
      throw CompileError.at(op, "str_add needs something to add to the str");
    }
    for (Typed other : others) {
      if (!isPrintable(other.type)) {
        throw CompileError.at(
            other.at,
            "str_add adds a str, a number, or true or false, not " + other.type + hint(other.type));
      }
    }
    String rest = others.stream().map(other -> "&" + other.place).collect(Collectors.joining(", "));
    return Typed.answer("str", "diana_math::str_add(" + first.ref() + ", &[" + rest + "])", op);
  }

  /** What has one way to be shown as text */
  static boolean isPrintable(String type) {
    return type.equals("str") || type.equals("bool") || DianaLiteral.isNumber(type);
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
    if (!DianaLiteral.isNumber(value.type)) {
      throw CompileError.at(value.at, "cannot cast " + value.type + " to " + to + hint(value.type));
    }
    if (value.type.equals(to)) {
      String what = value.isWritten ? "'" + value.at.getText() + "'" : "what comes before then";
      throw CompileError.at(op, what + " already is " + to);
    }
    return Typed.answer(to, "diana_math::number(&" + value.rust + ")" + to(to), op);
  }

  /** as_f32 -> f32, and null for anything that is not a cast */
  private static String castTo(String name) {
    String to = name.startsWith("as_") ? name.substring("as_".length()) : "";
    return DianaLiteral.isNumber(to) ? to : null;
  }
}
