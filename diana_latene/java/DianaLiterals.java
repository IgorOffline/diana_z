package diana;

import compiler.CompileError;
import java.math.BigInteger;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** Numbers and strings: each has one way to be written, and these check it and give the Rust */
final class DianaLiterals {

  private DianaLiterals() {}

  private static final Set<String> WHOLE_TYPES =
      Set.of(
          "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128", "usize");

  static boolean isDecimal(String type) {
    return type.equals("f32") || type.equals("f64");
  }

  static boolean isWhole(String type) {
    return WHOLE_TYPES.contains(type);
  }

  static boolean isNumber(String type) {
    return isWhole(type) || isDecimal(type);
  }

  /** 10_i32 -> i32, 0d5_f32 -> f32 */
  static String numberType(Token token) {
    String text = token.getText();
    if (text.contains("?")) {
      throw CompileError.at(token, "a number is never missing, so it has no ?");
    }
    String type = text.substring(text.lastIndexOf('_') + 1);
    if (!text.contains("_") || !isNumber(type)) {
      throw CompileError.at(
          token,
          "a number needs a type suffix, like 10_i32, -1_250_i64 or 30d5_f32 (d is the decimal"
              + " point)");
    }
    return type;
  }

  /** 1_250_u32 -> 1250u32, -0d5_f32 -> -0.5f32, 30_f32 -> 30.0f32 */
  static String number(Token token) {
    String type = numberType(token);
    String text = token.getText();
    String written = text.substring(0, text.lastIndexOf('_'));
    String plain = written.replace("_", "").replaceFirst("d", ".");
    if (!plain.matches(isDecimal(type) ? "-?[0-9]+(\\.[0-9]+)?" : "-?[0-9]+")) {
      throw CompileError.at(token, "'" + text + "' is not a number of type " + type);
    }

    boolean negative = plain.startsWith("-");
    String[] parts = plain.substring(negative ? 1 : 0).split("\\.");
    String whole = parts[0].replaceFirst("^0+(?=[0-9])", "");
    String fraction = parts.length > 1 ? parts[1].replaceFirst("0+$", "") : "";
    String sign = negative && !(whole.equals("0") && fraction.isEmpty()) ? "-" : "";
    String expected =
        sign
            + whole.replaceAll("(?<=[0-9])(?=([0-9]{3})+$)", "_")
            + (fraction.isEmpty() ? "" : "d" + fraction.replaceAll("([0-9]{3})(?=[0-9])", "$1_"));
    if (!written.equals(expected)) {
      throw CompileError.at(token, "'" + text + "' is written " + expected + "_" + type);
    }

    if (!fits(sign + whole, fraction, type)) {
      throw CompileError.at(token, "'" + text + "' does not fit in " + type);
    }
    String point = isDecimal(type) ? "." + (fraction.isEmpty() ? "0" : fraction) : "";
    return sign + whole + point + type;
  }

  private static boolean fits(String whole, String fraction, String type) {
    switch (type) {
      case "f32":
        return Float.isFinite(Float.parseFloat(whole + "." + fraction));
      case "f64":
        return Double.isFinite(Double.parseDouble(whole + "." + fraction));
      default:
        boolean signed = type.startsWith("i");
        int bits = type.endsWith("size") ? 64 : Integer.parseInt(type.substring(1));
        var value = new BigInteger(whole);
        // bitLength leaves the sign out: -128 to 127 have at most 7
        return (signed || value.signum() >= 0) && value.bitLength() <= (signed ? bits - 1 : bits);
    }
  }

  /** "Hello, Ana!"_str -> "Hello, Ana!", empty_str -> ""; both are a &str */
  static String str(Token token) {
    if (token.getType() == DianaLexer.EMPTY_STR) {
      return "\"\"";
    }
    String text = token.getText();
    String inside = text.substring(1, text.length() - "\"_str".length());
    if (inside.isEmpty()) {
      throw CompileError.at(token, "'" + text + "' is written empty_str");
    }
    return quote(inside);
  }

  /** The text as a Rust string, with its quotes */
  static String quote(String text) {
    var rust = new StringBuilder("\"");
    text.codePoints()
        .forEach(c -> {
          if (c == '\\' || c == '"') {
            rust.append('\\').appendCodePoint(c);
          } else if (Character.isISOControl(c) || Character.getType(c) == Character.FORMAT) {
            rust.append(String.format("\\u{%x}", c));
          } else {
            rust.appendCodePoint(c);
          }
        });
    return rust.append('"').toString();
  }
}
