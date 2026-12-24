package diana;

import compiler.CompileError;
import java.math.BigInteger;
import java.util.Arrays;
import java.util.HashSet;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** Numbers and strings: each has one way to be written, and these check it and give the Rust */
final class DianaLiteral {

  private DianaLiteral() {}

  private static final Set<String> WHOLE_TYPES =
      new HashSet<String>(
          Arrays.asList(
              "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128",
              "usize"));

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
    String allowed = isDecimal(type) ? "-?[0-9]+(\\.[0-9]+)?" : "-?[0-9]+";
    if (!plain.matches(allowed)) {
      throw CompileError.at(token, "'" + text + "' is not a number of type " + type);
    }

    boolean negative = plain.startsWith("-");
    String[] parts = plain.substring(negative ? 1 : 0).split("\\.");
    String whole = parts[0].replaceFirst("^0+(?=[0-9])", "");
    String fraction = parts.length > 1 ? parts[1].replaceFirst("0+$", "") : "";
    // Zero has no minus
    boolean isZero = whole.equals("0") && fraction.isEmpty();
    String sign = negative && !isZero ? "-" : "";
    // A _ between every three digits: from the right before the point, from the left after it
    String expected = sign + whole.replaceAll("(?<=[0-9])(?=([0-9]{3})+$)", "_");
    if (!fraction.isEmpty()) {
      expected += "d" + fraction.replaceAll("([0-9]{3})(?=[0-9])", "$1_");
    }
    if (!written.equals(expected)) {
      throw CompileError.at(token, "'" + text + "' is written " + expected + "_" + type);
    }

    if (!fits(sign + whole, fraction, type)) {
      throw CompileError.at(token, "'" + text + "' does not fit in " + type);
    }
    if (!isDecimal(type)) {
      return sign + whole + type;
    }
    return sign + whole + "." + (fraction.isEmpty() ? "0" : fraction) + type;
  }

  /** 1_250_i32 -> 1250, for a whole number that number() finds nothing wrong with */
  static BigInteger whole(Token token) {
    String text = token.getText();
    return new BigInteger(text.substring(0, text.lastIndexOf('_')).replace("_", ""));
  }

  private static boolean fits(String whole, String fraction, String type) {
    if (type.equals("f32")) {
      return !Float.isInfinite(Float.parseFloat(whole + "." + fraction));
    }
    if (type.equals("f64")) {
      return !Double.isInfinite(Double.parseDouble(whole + "." + fraction));
    }
    BigInteger value = new BigInteger(whole);
    int bits = type.endsWith("size") ? 64 : Integer.parseInt(type.substring(1));
    // bitLength leaves the sign out: -128 to 127 have at most 7
    if (type.startsWith("i")) {
      return value.bitLength() <= bits - 1;
    }
    return value.signum() >= 0 && value.bitLength() <= bits;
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
    StringBuilder rust = new StringBuilder("\"");
    int i = 0;
    while (i < text.length()) {
      // An emoji is one code point, but two chars
      int c = text.codePointAt(i);
      i += Character.charCount(c);
      if (c == '\\' || c == '"') {
        rust.append('\\').appendCodePoint(c);
      } else if (Character.isISOControl(c) || Character.getType(c) == Character.FORMAT) {
        rust.append(String.format("\\u{%x}", c));
      } else {
        rust.appendCodePoint(c);
      }
    }
    return rust.append('"').toString();
  }
}
