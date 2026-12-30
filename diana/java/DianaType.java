package diana;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * The types of Diana, as the messages write them: i32, str, an array ara_i32, and i32? or ara_i32?
 * for what may be missing
 */
final class DianaType {

  private DianaType() {}

  private static final String ARA = "ara_";

  /** A number, bool or hex: what an array holds, and what may be missing */
  static boolean isSingle(String type) {
    return DianaLiteral.isNumber(type) || type.equals("bool") || type.equals("hex");
  }

  static boolean isAra(String type) {
    return type.startsWith(ARA) && !isOptional(type);
  }

  static boolean isOptional(String type) {
    return type.endsWith("?");
  }

  static String ara(String element) {
    return ARA + element;
  }

  /** ara_i32 -> i32 */
  static String element(String ara) {
    return ara.substring(ARA.length());
  }

  /** i32? -> i32, and any other type stays the same */
  static String inner(String type) {
    return base(type);
  }

  /** found? -> found, and any other name stays the same */
  static String base(String name) {
    return name.endsWith("?") ? name.substring(0, name.length() - 1) : name;
  }

  /** A name with its type, as a val is read */
  static class Read {
    final String name;
    final String type;

    private Read(String name, String type) {
      this.name = name;
      this.type = type;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<String> name = Optional.empty();
      private Optional<String> type = Optional.empty();

      Builder name(String name) {
        this.name = Optional.of(name);
        return this;
      }

      Builder type(String type) {
        this.type = Optional.of(type);
        return this;
      }

      Read build() {
        if (!name.isPresent() || !type.isPresent()) {
          throw new IllegalStateException("a Read needs its name and type");
        }
        return new Read(name.get(), type.get());
      }
    }
  }

  /**
   * number_i32 -> number and i32, primes_ara_i32 -> primes_ara and ara_i32, found_i32? -> found?
   * and i32?; empty when there is no type at its end
   */
  static Optional<Read> read(String text) {
    String missing = isOptional(text) ? "?" : "";
    String plain = base(text);
    int split = plain.lastIndexOf('_');
    if (split < 1 || plain.contains("?")) {
      return Optional.empty();
    }
    String name = plain.substring(0, split);
    String type = plain.substring(split + 1);
    boolean isAra = name.endsWith("_ara");
    if (isAra && !isSingle(type)) {
      return Optional.empty();
    }
    // A str is never missing
    boolean isStr = type.equals("str") && missing.isEmpty();
    if (!isSingle(type) && !isStr) {
      return Optional.empty();
    }
    return Optional.of(
        new Read.Builder().name(name + missing).type((isAra ? ara(type) : type) + missing).build());
  }

  /** found? and i32? -> found_i32? */
  static String write(String name, String type) {
    String inner = inner(type);
    return base(name)
        + "_"
        + (isAra(inner) ? element(inner) : inner)
        + (isOptional(type) ? "?" : "");
  }

  /** no_i32 -> i32?, no_ara_i32 -> ara_i32?, and empty for anything else */
  static Optional<String> missing(String text) {
    if (!text.startsWith("no_")) {
      return Optional.empty();
    }
    String type = text.substring("no_".length());
    String single = isAra(type) ? element(type) : type;
    return isSingle(single) ? Optional.of(type + "?") : Optional.<String>empty();
  }

  /** Whether the Rust copies it by itself; a str or an array is cloned to be read again */
  static boolean isCopy(String type) {
    return isSingle(inner(type));
  }

  /** i32 -> i32, str -> String, ara_i32 -> Vec<i32>, i32? -> Option<i32> */
  static String rust(String type) {
    if (isOptional(type)) {
      return "Option<" + rust(inner(type)) + ">";
    }
    if (isAra(type)) {
      return "Vec<" + rust(element(type)) + ">";
    }
    if (type.equals("str")) {
      return "String";
    }
    if (type.equals("hex")) {
      return "diana_program_spi::Color";
    }
    return type;
  }

  /** More than one is a tuple: i32 and str -> (i32, String) */
  static String rust(List<String> types) {
    List<String> all = new ArrayList<String>();
    for (String type : types) {
      all.add(rust(type));
    }
    return tuple(all);
  }

  /** a and b -> (a, b), and one alone stays the same */
  static String tuple(List<String> parts) {
    return parts.size() == 1 ? parts.get(0) : "(" + String.join(", ", parts) + ")";
  }

  /** Whether a value of this type can go where the other one is wanted: i32 also as an i32? */
  static boolean fits(String given, String wanted) {
    return given.equals(wanted) || (given + "?").equals(wanted);
  }

  static String as(String wanted, String given, String rust) {
    return given.equals(wanted) ? rust : "Some(" + rust + ")";
  }
}
