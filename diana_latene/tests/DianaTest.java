package diana;

import static compiler.Cases.each;
import static org.junit.jupiter.api.Assertions.assertEquals;

import compiler.Cases;
import java.util.List;
import org.junit.jupiter.api.DynamicTest;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestFactory;

/** What Diana programs become in Rust, and the mistakes the translator finds in them */
class DianaTest {

  private static final String WORDS =
      "is not allowed: only lowercase a-z, digits 0-9 and '_' are allowed, plus ':' and ',' in call"
          + " arguments and '-' right before a number";
  private static final String NO_SUFFIX =
      "a number needs a type suffix, like 10_i32, -1_250_i64 or 30d5_f32 (d is the decimal point)";
  private static final String BAD_END =
      "a string must end with \"_str, and cannot have a \" inside";

  private static String translate(String source) {
    return Cases.translate(Main::translate, source);
  }

  /** The Rust of statements in a main, or the mistake in them; the first is on line 3 */
  private static String inMain(String statements) {
    String rust = translate("main\ndi\n" + statements + "\ndo main\n");
    return rust.startsWith("pub fn main() {\n")
        ? rust.substring("pub fn main() {\n".length(), rust.length() - "}\n".length())
            .replaceAll("(?m)^    ", "")
            .strip()
        : rust;
  }

  /** The mistake in a gfx program with these functions before its gfx_main, or "" */
  private static String inGfx(String functions) {
    String rust =
        translate(functions + "\ngfx_main as g\ndi\ncall gfx_close_after with ms: 1_u32\ndo main");
    return rust.contains("fn gfx_main()") ? "" : rust;
  }

  @TestFactory
  List<DynamicTest> numbers() {
    return each(
        DianaTest::inMain,
        "val a to 1_000_000_i32",
        "let a = 1000000i32;",
        "val a to -1_000_i32",
        "let a = -1000i32;",
        "val a to 0_u8",
        "let a = 0u8;",
        "val a to 2_f64",
        "let a = 2.0f64;",
        "val a to -0d5_f32",
        "let a = -0.5f32;",
        "val a to 0d001_f64",
        "let a = 0.001f64;",
        "val a to 12_345d555_666_f64",
        "let a = 12345.555666f64;",
        // The ends of a type
        "val a to -2_147_483_648_i32",
        "let a = -2147483648i32;",
        "val a to 18_446_744_073_709_551_615_u64",
        "let a = 18446744073709551615u64;",
        "val a to -128_i8",
        "let a = -128i8;",
        "val a to 255_u8",
        "let a = 255u8;");
  }

  @TestFactory
  List<DynamicTest> numbersWrittenWrong() {
    return each(
        DianaTest::inMain,
        "val a to 1000000_i32",
        "3:10: '1000000_i32' is written 1_000_000_i32",
        "val a to 007_i32",
        "3:10: '007_i32' is written 7_i32",
        "val a to 1_0000_i32",
        "3:10: '1_0000_i32' is written 10_000_i32",
        "val a to 1__000_i32",
        "3:10: '1__000_i32' is written 1_000_i32",
        "val a to 1.5_f64",
        "3:10: '1.5_f64' is written 1d5_f64",
        "val a to 1d5555_f64",
        "3:10: '1d5555_f64' is written 1d555_5_f64",
        "val a to 1d50_f64",
        "3:10: '1d50_f64' is written 1d5_f64",
        "val a to 2d0_f64",
        "3:10: '2d0_f64' is written 2_f64",
        "val a to -0_i32",
        "3:10: '-0_i32' is written 0_i32",
        "val a to -0d0_f64",
        "3:10: '-0d0_f64' is written 0_f64",
        "val a to 1d5_i32",
        "3:10: '1d5_i32' is not a number of type i32",
        "val a to 1d5d5_f64",
        "3:10: '1d5d5_f64' is not a number of type f64",
        "val a to 1d_f64",
        "3:10: '1d_f64' is not a number of type f64",
        "val a to .5_f64",
        "3:10: character '.' " + WORDS,
        "val a to - 5_i32",
        "3:10: character '-' " + WORDS,
        "val a to 5",
        "3:10: " + NO_SUFFIX,
        "val a to 5_x32",
        "3:10: " + NO_SUFFIX,
        "val a to 1_bool",
        "3:10: " + NO_SUFFIX,
        "val a to -1_u32",
        "3:10: '-1_u32' does not fit in u32",
        "val a to 2_147_483_648_i32",
        "3:10: '2_147_483_648_i32' does not fit in i32",
        "val a to -129_i8",
        "3:10: '-129_i8' does not fit in i8",
        "val a to 256_u8",
        "3:10: '256_u8' does not fit in u8",
        "val a to 1" + "_000".repeat(13) + "_f32",
        "3:10: '1" + "_000".repeat(13) + "_f32' does not fit in f32");
  }

  @TestFactory
  List<DynamicTest> otherValues() {
    return each(
        DianaTest::inMain,
        "val a to true_bool",
        "let a = true;",
        "val a to false_bool",
        "let a = false;",
        "val a to empty_str",
        "let a = \"\";",
        "val a to \"Hello,  {Ana}! // é\"_str",
        "let a = \"Hello,  {Ana}! // é\";",
        "val a to \"back\\slash\"_str",
        "let a = \"back\\\\slash\";",
        "val a to \"a\tb\"_str",
        "let a = \"a\\u{9}b\";",
        "val a to \"CBA6F7\"_hex",
        "let a = diana_ui_spi::Color::from_hex(0xCBA6F7);",
        "val a to \"\"_str",
        "3:10: '\"\"_str' is written empty_str",
        "val a to \"open",
        "3:10: unterminated string: strings are written \"...\"_str on one line",
        "val a to \"a\"",
        "3:12: " + BAD_END,
        "val a to \"a\"b\"_str",
        "3:12: " + BAD_END,
        "val a to \"cba6f7\"_hex",
        "3:10: a color is six digits 0-9 or uppercase A-F, like \"CBA6F7\"_hex");
  }

  @TestFactory
  List<DynamicTest> reads() {
    return each(
        DianaTest::inMain,
        "val a to 1_i32\nval b to a_i32",
        "let a = 1i32;\nlet b = a;",
        "val a to true_bool\nval b to a_bool",
        "let a = true;\nlet b = a;",
        "val a to \"x\"_str\nval b to a_str",
        "let a = \"x\";\nlet b = a;",
        "val a_val to 1_i32\nval b to a_val_i32",
        "let a_val = 1i32;\nlet b = a_val;",
        "val a to 1_i32\nval b to a",
        "4:10: 'a' is read with its type: a_i32",
        "val a to 1_i32\nval b to a_i64",
        "4:10: 'a' is i32, so it is not read as a_i64",
        "val b to a_i32",
        "3:10: unknown value 'a_i32'",
        "val a to a_i32",
        "3:10: unknown value 'a_i32'");
  }

  @TestFactory
  List<DynamicTest> casts() {
    return each(
        DianaTest::inMain,
        "val a to 3_u32\nval b to as_f32 a_u32",
        "let a = 3u32;\nlet b = diana_cast::cast::<f32>(a);",
        "val b to as_i32 -2d9_f64\nval c to b_i32",
        "let b = diana_cast::cast::<i32>(-2.9f64);\nlet c = b;",
        "val b to as_i32 3_i32",
        "3:10: '3_i32' already is i32",
        "val b to as_i32 true_bool",
        "3:17: cannot cast bool to i32",
        "val b to as_i32 \"a\"_str",
        "3:17: cannot cast str to i32",
        "val b to as_i32 \"CBA6F7\"_hex",
        "3:17: cannot cast hex to i32");
  }

  @TestFactory
  List<DynamicTest> names() {
    String word = "is a word of Diana, so no val can have that name";
    return each(
        DianaTest::inMain,
        // Rust has a meaning for these, Diana does not
        "val loop to 1_i32\nval b to loop_i32",
        "let _loop = 1i32;\nlet b = _loop;",
        "val self to 1_i32",
        "let _self = 1i32;",
        "val math_addition to 1_i32",
        "let math_addition = 1i32;",
        "val a to 1_i32\nval a to 2_i32",
        "4:5: there already is a val 'a'",
        "val math_add to 1_i32",
        "3:5: 'math_add' " + word,
        "val i32 to 1_i32",
        "3:5: 'i32' " + word,
        "val true to 1_i32",
        "3:5: 'true' " + word,
        "val no_left to 1_i32",
        "3:5: names starting with no_ are kept for missing values",
        "val gfx_a to 1_i32",
        "3:5: names starting with gfx_ are kept for gfx",
        "val double_fn to 1_i32",
        "3:5: names ending with _fn or _ara are kept for functions and arrays",
        "val first_ara to 1_i32",
        "3:5: names ending with _fn or _ara are kept for functions and arrays",
        "val _a to 1_i32",
        "3:5: a name starts with a letter a-z",
        "val A to 1_i32",
        "3:5: character 'A' " + WORDS);
  }

  @TestFactory
  List<DynamicTest> comments() {
    return each(
        DianaTest::inMain,
        "// a note, with 'any' \"text\" {\nval a to 1_i32",
        "let a = 1i32;",
        "\t  // indented",
        "",
        "val a to \"https://x\"_str",
        "let a = \"https://x\";",
        "val a to 1_i32 // note",
        "3:16: a comment goes on a line of its own");
  }

  @TestFactory
  List<DynamicTest> calls() {
    return each(
        DianaTest::inMain,
        "call print_line with s: \"a {b} \\\"_str",
        "println!(\"a {{b}} \\\\\");",
        "call print_line with s: empty_str",
        "println!();",
        "call print_line with s: -5_i32",
        "println!(\"{}\", -5i32);",
        "val a to 0d5_f32\ncall print_line with s: a_f32",
        "let a = 0.5f32;\nprintln!(\"{}\", a);",
        "call print_line with s: \"CBA6F7\"_hex",
        "3:25: a color cannot be printed, it is only for gfx_draw_*",
        "call print_line",
        "3:1: print_line is missing argument 's'",
        "call print_line with t: 1_i32",
        "3:22: print_line expects s, got 't'",
        "call print_line with s: 1_i32, s: 2_i32",
        "3:32: print_line expects s, got 's'",
        "call nope",
        "3:6: unknown function 'nope'",
        "call print_line with s: 1_i32 with di do print_line",
        "3:36: only gfx_close_after takes a 'with di ... do' block",
        "call gfx_draw_line with x1: 1_f32, y1: 1_f32, x2: 1_f32, y2: 1_f32, thickness: 1_f32,"
            + " color: \"CBA6F7\"_hex",
        "3:1: gfx_draw_line is only allowed in gfx_render or a gfx_slide",
        "call gfx_close_after with ms: 1_u32",
        "3:1: gfx_close_after must be the last statement of gfx_main",
        "if gfx_key eq key_w di do if",
        "3:4: gfx_key is only allowed in gfx_key_down");
  }

  @TestFactory
  List<DynamicTest> functions() {
    return each(
        DianaTest::translate,
        "main di do main",
        "pub fn main() {\n}\n",
        "loop di do loop",
        "pub fn _loop() {\n}\n",
        "main di do other",
        "1:12: function 'main' must be closed with 'do main', not 'do other'",
        "a di do a\na di do a",
        "2:1: function 'a' already defined on line 1",
        "gfx_render di do gfx_render",
        "1:1: gfx_render needs a gfx_main in the same file to run in",
        "gfx_slide as a di do a",
        "1:1: gfx_slide 'a' needs a gfx_main in the same file to run in",
        "gfx_other di do gfx_other",
        "1:1: unknown gfx hook 'gfx_other', expected gfx_key_down or gfx_render",
        "gfx_main as g di do main",
        "1:21: gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its"
            + " window",
        "gfx_main as g di call gfx_close_after with ms: 1_i32 do main",
        "1:48: ms must be u32, got i32 '1_i32' (cast it in a val first, with as_u32)");
  }

  @TestFactory
  List<DynamicTest> gfxMistakes() {
    return each(
        DianaTest::inGfx,
        "gfx_key_down di if gfx_key eq key_up di do if do gfx_key_down",
        "",
        "gfx_key_down di if gfx_key eq key_f13 di do if do gfx_key_down",
        "1:31: unknown key 'key_f13', expected key_a to key_z, key_0 to key_9, key_space,"
            + " key_enter, key_escape, key_tab, key_up, key_down, key_left or key_right",
        // The vals of a block are gone when it ends
        "gfx_key_down di if gfx_key eq key_w di val a to 1_i32 do if\nval a to 2_i32\ndo"
            + " gfx_key_down",
        "",
        "gfx_key_down di if gfx_key eq key_w di val a to 1_i32 do if\nval b to a_i32\ndo"
            + " gfx_key_down",
        "2:10: unknown value 'a_i32'",
        "gfx_slide as a di\ncall gfx_draw_circle with x: 1_i32, y: 1_f32, r: 1_f32, color:"
            + " \"CBA6F7\"_hex\ndo a",
        "2:30: x must be f32, got i32 '1_i32' (cast it in a val first, with as_f32)",
        "gfx_slide as a di\n"
            + "call gfx_draw_circle with x: 1_f32, y: 1_f32, r: 1_f32, color: 1_f32\n"
            + "do a",
        "2:64: color must be hex, got f32 '1_f32'",
        "gfx_slide as a di do a gfx_render di do gfx_render",
        "1:1: a file draws with either gfx_render or gfx_slide, not both",
        "gfx_slide as a di do a gfx_slide as b di do b",
        "4:1: with more than one gfx_slide, gfx_main needs call gfx_next_slide_after with ms:"
            + " ..._u32 right before gfx_close_after");
  }

  @Test
  void aSlideshow() {
    assertEquals(
        """
        fn dot(gfx_painter: &mut dyn diana_ui_spi::Painter) {
            let c = diana_ui_spi::Color::from_hex(0xF38BA8);
            gfx_painter.circle(1.0f32, 2.0f32, 0.5f32, c);
        }

        fn loop_two(gfx_painter: &mut dyn diana_ui_spi::Painter) {
        }

        fn gfx_key_down(gfx_keyboard: &dyn diana_ui_spi::Keyboard) {
            if gfx_keyboard.is_down(diana_ui_spi::Key::Digit0) {
                println!("zero");
            }
        }

        pub fn gfx_main() -> diana_ui_spi::Program {
            let n = 10i32;
            diana_ui_spi::Program {
                title: "show",
                slides: &[dot, loop_two],
                next_slide_after_ms: 1450u32,
                close_after_ms: 3850u32,
                key_down: Some(gfx_key_down),
                on_close: Box::new(move || {
                    println!("{}", n);
                }),
            }
        }
        """,
        translate(
            """
            gfx_slide as dot
            di
              val c to "F38BA8"_hex
              call gfx_draw_circle with x: 1_f32, y: 2_f32, r: 0d5_f32, color: c_hex
            do dot
            gfx_slide as loop_two
            di
            do loop_two
            gfx_key_down
            di
              if gfx_key eq key_0
              di
                call print_line with s: "zero"_str
              do if
            do gfx_key_down
            gfx_main as show
            di
              val n to 10_i32
              call gfx_next_slide_after with ms: 1_450_u32
              call gfx_close_after with ms: 3_850_u32 with
              di
                call print_line with s: n_i32
              do gfx_close_after
            do main
            """));
  }
}
