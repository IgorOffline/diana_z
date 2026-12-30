package diana;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** What Diana can calculate, and the function of the diana_math crate that does it */
final class DianaOperation {

  private DianaOperation() {}

  /** A value and its type, once it is Rust */
  static class Typed {
    final String type;

    /** Gives the value away, so a str or an array that is read again is a clone */
    final String rust;

    /** Where the value is, to look at it without a clone; a str that is written is a &str */
    final String place;

    final Token at;

    /** Written in the program, unlike the answer of an operation */
    final boolean isWritten;

    private Typed(String type, String rust, String place, Token at, boolean isWritten) {
      this.type = type;
      this.rust = rust;
      this.place = place;
      this.at = at;
      this.isWritten = isWritten;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<String> type = Optional.empty();
      private Optional<String> rust = Optional.empty();
      private Optional<String> place = Optional.empty();
      private Optional<Token> at = Optional.empty();
      private Optional<Boolean> isWritten = Optional.empty();

      Builder type(String type) {
        this.type = Optional.of(type);
        return this;
      }

      Builder rust(String rust) {
        this.rust = Optional.of(rust);
        return this;
      }

      Builder place(String place) {
        this.place = Optional.of(place);
        return this;
      }

      Builder at(Token at) {
        this.at = Optional.of(at);
        return this;
      }

      Builder isWritten(boolean isWritten) {
        this.isWritten = Optional.of(isWritten);
        return this;
      }

      Typed build() {
        if (!type.isPresent()
            || !rust.isPresent()
            || !place.isPresent()
            || !at.isPresent()
            || !isWritten.isPresent()) {
          throw new IllegalStateException("a Typed needs its type, rust, place, at and isWritten");
        }
        return new Typed(type.get(), rust.get(), place.get(), at.get(), isWritten.get());
      }
    }

    static Typed answer(String type, String rust, Token at) {
      return new Typed.Builder().type(type).rust(rust).place(rust).at(at).isWritten(false).build();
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
    TWO,
    TWO_OR_MORE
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
      switch (this) {
        case NUMBERS:
          return DianaLiteral.isNumber(type);
        case DECIMALS:
          return DianaLiteral.isDecimal(type);
        case BOOLS:
          return type.equals("bool");
        case EXACT:
          return type.equals("bool") || DianaLiteral.isWhole(type);
        default:
          throw new IllegalStateException("unknown kind of value: " + this);
      }
    }
  }

  private static class Operation {
    /** The name of the function in diana_math */
    final String rust;

    final Count count;
    final Takes takes;

    Operation(String rust, Count count, Takes takes) {
      this.rust = rust;
      this.count = count;
      this.takes = takes;
    }
  }

  private static final Map<String, Operation> OPERATIONS = new HashMap<String, Operation>();

  private static void add(String name, String rust, Count count, Takes takes) {
    OPERATIONS.put(name, new Operation(rust, count, takes));
  }

  static {
    add("math_add", "add", Count.ANY, Takes.NUMBERS);
    add("math_sub", "sub", Count.ANY, Takes.NUMBERS);
    add("math_mul", "mul", Count.ANY, Takes.NUMBERS);
    add("math_div", "div", Count.ANY, Takes.NUMBERS);
    add("math_mod", "modulo", Count.ANY, Takes.NUMBERS);
    add("math_min", "min", Count.ANY, Takes.NUMBERS);
    add("math_max", "max", Count.ANY, Takes.NUMBERS);
    add("math_hypot", "hypot", Count.ANY, Takes.DECIMALS);

    add("math_abs", "abs", Count.ONE, Takes.NUMBERS);
    add("math_floor", "floor", Count.ONE, Takes.DECIMALS);
    add("math_ceil", "ceil", Count.ONE, Takes.DECIMALS);
    add("math_round", "round", Count.ONE, Takes.DECIMALS);
    add("math_sin", "sin", Count.ONE, Takes.DECIMALS);
    add("math_cos", "cos", Count.ONE, Takes.DECIMALS);

    add("math_clamp", "clamp", Count.THREE, Takes.NUMBERS);
    add("math_wrap", "wrap", Count.THREE, Takes.NUMBERS);

    add("less", "less", Count.TWO, Takes.NUMBERS);
    add("less_or_equal", "less_or_equal", Count.TWO, Takes.NUMBERS);
    add("greater", "greater", Count.TWO, Takes.NUMBERS);
    add("greater_or_equal", "greater_or_equal", Count.TWO, Takes.NUMBERS);
    add("equal", "equal", Count.TWO, Takes.EXACT);
    add("not_equal", "not_equal", Count.TWO, Takes.EXACT);

    add("not", "not", Count.ONE, Takes.BOOLS);
    add("and", "and", Count.TWO_OR_MORE, Takes.BOOLS);
    add("or", "or", Count.TWO_OR_MORE, Takes.BOOLS);
  }

  /** The ones for arrays, for what may be missing, and for text */
  private static final Set<String> OTHERS =
      new HashSet<String>(
          Arrays.asList(
              "ara_new",
              "ara_get",
              "ara_get_so",
              "ara_len",
              "so",
              "no",
              "so_if",
              "str_add",
              "str_len"));

  static boolean exists(String name) {
    return OPERATIONS.containsKey(name) || OTHERS.contains(name) || castTo(name).isPresent();
  }

  /**
   * math_add 1_i32 2_i32 -> diana_math::add(&1i32, &[&2i32]).to_i32(); as_f32 count_u32 ->
   * diana_math::number(&count).to_f32()
   *
   * @param soFar what comes before `then`, which is the first value; empty when there is no `then`
   */
  static Typed apply(Token op, Optional<Typed> soFar, List<Typed> written) {
    String name = op.getText();
    if (!exists(name)) {
      throw CompileError.at(op, "unknown operation '" + name + "'");
    }
    if (written.isEmpty() && !soFar.isPresent()) {
      throw CompileError.at(op, name + " needs a value after it");
    }
    Typed first = soFar.isPresent() ? soFar.get() : written.get(0);
    List<Typed> others = soFar.isPresent() ? written : written.subList(1, written.size());
    Optional<String> to = castTo(name);
    if (to.isPresent()) {
      return cast(op, to.get(), first, others);
    }

    if (OTHERS.contains(name)) {
      if (soFar.isPresent() && !name.startsWith("str_")) {
        throw CompileError.at(op, name + " cannot come after then, it starts a val of its own");
      }
      if (name.startsWith("str_")) {
        return str(op, first, others);
      }
      if (name.startsWith("ara_")) {
        return ara(op, first, others);
      }
      return so(op, first, others);
    }

    Operation operation = OPERATIONS.get(name);
    checkCount(op, operation.count, soFar.isPresent(), others.size());
    if (!operation.takes.allows(first.type)) {
      throw CompileError.at(
          first.at,
          name + " takes " + operation.takes.words + ", not " + first.type + hint(first.type));
    }
    checkOneType(name, first, others);

    boolean isNumber = DianaLiteral.isNumber(first.type);
    String by = isNumber ? "&" : "";
    List<String> all = new ArrayList<String>();
    for (Typed other : others) {
      all.add(by + other.rust);
    }
    String rest = String.join(", ", all);
    String values = by + first.rust;
    if (operation.count == Count.TWO || operation.count == Count.THREE) {
      values += ", " + rest;
    } else if (operation.count != Count.ONE) {
      values += ", &[" + rest + "]";
    }

    String function = operation.rust;
    if (operation.takes == Takes.EXACT && !isNumber) {
      function += "_bool";
    }
    String answer = "diana_math::" + function + "(" + values + ")";
    if (operation.count == Count.TWO || operation.takes == Takes.BOOLS) {
      return Typed.answer("bool", answer, op);
    }
    return Typed.answer(first.type, answer + to(first.type), op);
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
                + wrongTypeHint(other.type, first.type));
      }
    }
  }

  /** What to do about a value of one type where another one is wanted */
  static String wrongTypeHint(String given, String wanted) {
    if (DianaLiteral.isNumber(given) && DianaLiteral.isNumber(wanted)) {
      return " (cast it in a val first, with as_" + wanted + ")";
    }
    return hint(given);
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
      List<String> all = new ArrayList<String>();
      all.add(first.rust);
      for (Typed other : others) {
        all.add(other.rust);
      }
      return Typed.answer(DianaType.ara(first.type), "vec![" + String.join(", ", all) + "]", op);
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
   * so found_i32? -> found.is_some(); no found_i32? -> found.is_none(); so_if ready_bool 2_u32 ->
   * ready.then_some(2u32), so it is missing when ready is false
   */
  private static Typed so(Token op, Typed first, List<Typed> others) {
    String name = op.getText();
    if (!name.equals("so_if")) {
      if (!others.isEmpty()) {
        throw CompileError.at(op, name + " needs one value, got " + (others.size() + 1));
      }
      String method = name.equals("so") ? "is_some" : "is_none";
      return Typed.answer("bool", checkOptional(first).asked(method), op);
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
      String text = value.at.getText();
      String what = value.isWritten ? "'" + text + "'" : "what " + text + " gives";
      throw CompileError.at(value.at, what + " is " + value.type + ", which is never missing");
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
    List<String> all = new ArrayList<String>();
    for (Typed other : others) {
      if (!isPrintable(other.type)) {
        throw CompileError.at(
            other.at,
            "str_add adds a str, a number, or true or false, not " + other.type + hint(other.type));
      }
      all.add("&" + other.place);
    }
    String rest = String.join(", ", all);
    return Typed.answer("str", "diana_math::str_add(" + first.ref() + ", &[" + rest + "])", op);
  }

  /** What has one way to be shown as text */
  static boolean isPrintable(String type) {
    return type.equals("str") || type.equals("bool") || DianaLiteral.isNumber(type);
  }

  /** others is how many values there are apart from the first */
  private static void checkCount(Token op, Count count, boolean then, int others) {
    Optional<String> needed = needed(count, then, others);
    if (needed.isPresent()) {
      boolean isMore = count == Count.TWO && others > 1;
      throw CompileError.at(
          op,
          op.getText()
              + " needs "
              + needed.get()
              + ", got "
              + (then ? others : others + 1)
              + (isMore ? " (join more questions with and)" : ""));
    }
  }

  /** What the operation needs when it got this many other values; empty when that is right */
  private static Optional<String> needed(Count count, boolean then, int others) {
    switch (count) {
      case ANY:
        return then && others == 0 ? Optional.of("a value after it") : Optional.<String>empty();
      case ONE:
        if (others == 0) {
          return Optional.empty();
        }
        return Optional.of(then ? "nothing after it" : "one value");
      case THREE:
        if (others == 2) {
          return Optional.empty();
        }
        return Optional.of(
            then ? "a low and a high end" : "a value, and then a low and a high end");
      case TWO:
        if (others == 1) {
          return Optional.empty();
        }
        return Optional.of(then ? "one value after it" : "two values");
      case TWO_OR_MORE:
        if (others > 0) {
          return Optional.empty();
        }
        return Optional.of(then ? "a value after it" : "at least two values");
      default:
        throw new IllegalStateException("unknown count: " + count);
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

  /** as_f32 -> f32, and empty for anything that is not a cast */
  private static Optional<String> castTo(String name) {
    if (!name.startsWith("as_")) {
      return Optional.empty();
    }
    String to = name.substring("as_".length());
    return DianaLiteral.isNumber(to) ? Optional.of(to) : Optional.<String>empty();
  }
}
