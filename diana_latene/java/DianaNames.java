package diana;

import compiler.CompileError;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** Which names a val can have */
final class DianaNames {

  private DianaNames() {}

  /**
   * Words with a meaning of their own in Diana as it is on codeberg.org/IgorOffline/diana; the ones
   * that are not in this grammar yet are kept free, so programs stay valid when they arrive
   */
  private static final Set<String> RESERVED =
      Set.of(
          ("main if else while for from di do def ret expect_fail val var set then to is assert"
                  + " true false no str empty_str so so_if"
                  + " i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64 bool hex"
                  + " math_add math_sub math_mul math_div math_mod math_min math_max math_hypot"
                  + " math_clamp math_wrap math_abs math_floor math_ceil math_round math_sin"
                  + " math_cos eq not_eq less less_eq greater greater_eq and or"
                  + " ara_new ara_get ara_get_so ara_len str_add str_len")
              .split(" "));

  static void checkVal(Token name) {
    String text = name.getText();
    if (text.startsWith("gfx_")) {
      throw CompileError.at(name, "names starting with gfx_ are kept for gfx");
    }
    if (text.startsWith("_")) {
      throw CompileError.at(name, "a name starts with a letter a-z");
    }
    if (RESERVED.contains(text)) {
      throw CompileError.at(
          name, "'" + text + "' is a word of Diana, so no val can have that name");
    }
    if (text.startsWith("no_")) {
      throw CompileError.at(name, "names starting with no_ are kept for missing values");
    }
    if (text.endsWith("_fn") || text.endsWith("_ara")) {
      throw CompileError.at(
          name, "names ending with _fn or _ara are kept for functions and arrays");
    }
  }
}
