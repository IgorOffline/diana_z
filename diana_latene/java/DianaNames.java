package diana;

import compiler.CompileError;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** Which names a val, var or function can have */
final class DianaNames {

  private DianaNames() {}

  /**
   * Words with a meaning of their own in Diana as it is on codeberg.org/IgorOffline/diana; the ones
   * that are not in this grammar yet are kept free, so programs stay valid when they arrive
   */
  private static final Set<String> RESERVED =
      Set.of(
          ("main if else while for from di do def ret expect_fail val var set then to is assert"
                  + " true false no str empty_str so so_if call as with"
                  + " i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64 bool hex"
                  + " ara_new ara_get ara_get_so ara_len str_add str_len")
              .split(" "));

  static void checkFn(Token name) {
    checkStart(name, name.getText());
    if (!name.getText().endsWith("_fn")) {
      throw CompileError.at(name, "the name of a function ends with _fn, like divide_fn");
    }
  }

  /**
   * @param text the name, which can be just the first part of what is at the token
   */
  static void checkVal(Token name, String text) {
    checkStart(name, text);
    if (RESERVED.contains(text) || DianaOperations.exists(text)) {
      throw CompileError.at(
          name, "'" + text + "' is a word of Diana, so nothing else can have that name");
    }
    if (text.startsWith("no_")) {
      throw CompileError.at(name, "names starting with no_ are kept for missing values");
    }
    if (text.endsWith("_fn") || text.endsWith("_ara")) {
      throw CompileError.at(
          name, "names ending with _fn or _ara are kept for functions and arrays");
    }
  }

  private static void checkStart(Token name, String text) {
    if (text.startsWith("gfx_")) {
      throw CompileError.at(name, "names starting with gfx_ are kept for gfx");
    }
    if (text.startsWith("_")) {
      throw CompileError.at(name, "a name starts with a letter a-z");
    }
  }
}
