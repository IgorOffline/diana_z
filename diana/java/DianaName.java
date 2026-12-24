package diana;

import compiler.CompileError;
import java.util.Arrays;
import java.util.HashSet;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** Which names a val, var or function can have */
final class DianaName {

  private DianaName() {}

  /**
   * Words with a meaning of their own in Diana; the ones that are not in this grammar yet are kept
   * free, so programs stay valid when they arrive
   */
  private static final Set<String> RESERVED =
      new HashSet<String>(
          Arrays.asList(
              ("main if else while for from di do def ret expect_fail val var set then to is assert"
                      + " true false no str empty_str so so_if call as with"
                      + " i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64 bool hex"
                      + " ara_new ara_get ara_get_so ara_len str_add str_len")
                  .split(" ")));

  static void checkFn(Token name) {
    checkStart(name, name.getText());
    checkTitle(name);
    if (!name.getText().endsWith("_fn")) {
      throw CompileError.at(name, "the name of a function ends with _fn, like divide_fn");
    }
  }

  /**
   * The name of a val, var or parameter
   *
   * @param written the name, which can be just the first part of what is at the token
   */
  static void checkVal(Token name, String written) {
    checkStart(name, written);
    String text = DianaType.base(written);
    if (text.contains("?")) {
      throw CompileError.at(name, "a name has at most one ?, and it goes last, like found?");
    }
    if (RESERVED.contains(text) || DianaOperation.exists(text)) {
      throw CompileError.at(
          name, "'" + text + "' is a word of Diana, so nothing else can have that name");
    }
    if (text.startsWith("no_")) {
      throw CompileError.at(name, "names starting with no_ are kept for missing values");
    }
    if (text.endsWith("_fn")) {
      throw CompileError.at(name, "names ending with _fn are kept for functions");
    }
  }

  /** What a val holds shows in its name: primes_ara, and found? when it may be missing */
  static void checkKind(Token at, String name, String type) {
    boolean araName = DianaType.base(name).endsWith("_ara");
    boolean optionalName = name.endsWith("?");
    if (DianaType.isAra(DianaType.inner(type)) != araName) {
      if (araName) {
        throw CompileError.at(
            at, "names ending with _ara are kept for arrays, and this is " + type);
      }
      throw CompileError.at(
          at, "'" + name + "' is an array, so its name ends with _ara" + (optionalName ? "?" : ""));
    }
    if (DianaType.isOptional(type) != optionalName) {
      if (optionalName) {
        throw CompileError.at(
            at,
            "names ending with ? are kept for what may be missing, and this " + type + " never is");
      }
      throw CompileError.at(
          at, "'" + name + "' may be missing, so its name ends with ?: " + name + "?");
    }
  }

  /** The name of a program, slide or window, which is never missing */
  static void checkTitle(Token title) {
    if (title.getText().contains("?")) {
      throw CompileError.at(title, "only what may be missing has a name with ?");
    }
    if (title.getText().startsWith("expect_fail")) {
      throw CompileError.at(title, "names starting with expect_fail are kept for expect_fail");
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
