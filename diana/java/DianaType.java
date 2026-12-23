package diana;

import java.util.List;
import java.util.stream.Collectors;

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
  record Read(String name, String type) {}

  /**
   * number_i32 -> number and i32, primes_ara_i32 -> primes_ara and ara_i32, found_i32? -> found?
   * and i32?; null when there is no type at its end
   */
  static Read read(String text) {
    String missing = isOptional(text) ? "?" : "";
    String plain = base(text);
    int split = plain.lastIndexOf('_');
    if (split < 1 || plain.contains("?")) {
      return null;
    }
    String name = plain.substring(0, split);
    String type = plain.substring(split + 1);
    boolean isAra = name.endsWith("_ara");
    if (!isSingle(type) && (!type.equals("str") || isAra || !missing.isEmpty())) {
      return null;
    }
    return new Read(name + missing, (isAra ? ara(type) : type) + missing);
  }

  /** found? and i32? -> found_i32? */
  static String write(String name, String type) {
    String inner = inner(type);
    return base(name)
        + "_"
        + (isAra(inner) ? element(inner) : inner)
        + (isOptional(type) ? "?" : "");
  }

  /** no_i32 -> i32?, no_ara_i32 -> ara_i32?, and null for anything else */
  static String missing(String text) {
    String type = text.startsWith("no_") ? text.substring("no_".length()) : "";
    return isSingle(isAra(type) ? element(type) : type) ? type + "?" : null;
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
    return switch (type) {
      case "str" -> "String";
      case "hex" -> "diana_program_spi::Color";
      default -> type;
    };
  }

  /** More than one is a tuple: i32 and str -> (i32, String) */
  static String rust(List<String> types) {
    String all = types.stream().map(DianaType::rust).collect(Collectors.joining(", "));
    return types.size() == 1 ? all : "(" + all + ")";
  }

  /** Whether a value of this type can go where the other one is wanted: i32 also as an i32? */
  static boolean fits(String given, String wanted) {
    return given.equals(wanted) || (given + "?").equals(wanted);
  }

  /** The Rust of a value that fits, as the wanted type */
  static String as(String wanted, String given, String rust) {
    return given.equals(wanted) ? rust : "Some(" + rust + ")";
  }
}
