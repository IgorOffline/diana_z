using NUnit.Framework;

/// <summary>Functions of your own, and the vals that a file shares</summary>
[TestFixture]
public class DianaFunctionTest : DianaTranslatorTest
{
    [TestCase("""call print_line with s: "a {b} \"_str""", """println!("a {{b}} \\");""")]
    [TestCase("call print_line with s: empty_str", "println!();")]
    [TestCase("call print_line with s: -5_i32", """println!("{}", -5i32);""")]
    [TestCase(
        """
        val a to 0d5_f32
        call print_line with s: a_f32
        """,
        """
        let a = 0.5f32;
        println!("{}", a);
        """)]
    [TestCase(
        """call print_line with s: "CBA6F7"_hex""",
        "3:25: a color cannot be printed, it is only for gfx_draw_*")]
    [TestCase("call print_line", "3:1: print_line is missing argument 's'")]
    [TestCase("call print_line with t: 1_i32", "3:22: print_line expects s, got 't'")]
    [TestCase("call print_line with s: 1_i32, s: 2_i32", "3:32: print_line expects s, got 's'")]
    [TestCase("call nope", "3:6: unknown function 'nope'")]
    [TestCase(
        "call print_line with s: 1_i32 with di do print_line",
        "3:36: only gfx_close_after takes a 'with di ... do' block")]
    [TestCase(
        "call gfx_draw_line with x1: 1_f32, y1: 1_f32, x2: 1_f32, y2: 1_f32, thickness:"
        + """ 1_f32, color: "CBA6F7"_hex""",
        "3:1: gfx_draw_line is only allowed in gfx_render or a gfx_slide")]
    [TestCase(
        "call gfx_close_after with ms: 1_u32",
        "3:1: gfx_close_after must be the last statement of gfx_main")]
    [TestCase("if gfx_key is key_w di do if", "3:4: gfx_key is only allowed in gfx_key_down")]
    public void Calls(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Calling functions of your own
    [TestCase(
        "main di val a to double_fn: 1_i32 then math_add 1_i32 do main",
        """
        pub fn main() {
            let a = diana_math::add(&double_fn(1i32), &[&1i32]).to_i32();
        }
        """)]
    // By name they can come in any order
    [TestCase(
        "main di val a, b to divide_fn: divisor: 2_i32, dividend: 7_i32 do main",
        """
        pub fn main() {
            let (a, b) = divide_fn(7i32, 2i32);
        }
        """)]
    [TestCase(
        "main di val a, loop to divide_fn: 7_i32, divisor: 2_i32 val b to loop_i32 do main",
        """
        pub fn main() {
            let (a, _loop) = divide_fn(7i32, 2i32);
            let b = _loop;
        }
        """)]
    [TestCase(
        "main di var a, b to divide_fn: 7_i32, 2_i32 set b, a to divide_fn: a_i32, b_i32 do main",
        """
        pub fn main() {
            let (mut a, mut b) = divide_fn(7i32, 2i32);
            (b, a) = divide_fn(a, b);
        }
        """)]
    [TestCase(
        "main di check_fn: 1_i32 check_fn: 2_i32 do main",
        """
        pub fn main() {
            check_fn(1i32);
            check_fn(2i32);
        }
        """)]
    public void CallingFunctionsOfYourOwn(string code, string expected)
    {
        Assert.That(TranslateWithFunctions(code), Is.EqualTo(expected));
    }

    // Mistakes in calling them
    [TestCase("main di val a to missing_fn: 1_i32 do main", "2:18: unknown function 'missing_fn'")]
    [TestCase(
        "main di val a to double_fn: 1_i32, 2_i32 do main",
        "2:18: double_fn takes 1 value (number), got 2")]
    [TestCase(
        "main di val a to double_fn: 1_i64 do main",
        "2:29: number must be i32, got i64 '1_i64' (cast it in a val first, with as_i32)")]
    [TestCase(
        "main di val a, b to divide_fn: low: 1_i32, divisor: 2_i32 do main",
        "2:32: divide_fn takes 2 values (dividend, divisor), not 'low'")]
    [TestCase(
        "main di val a, b to divide_fn: 1_i32, dividend: 2_i32 do main",
        "2:39: 'dividend' already has a value")]
    [TestCase(
        "main di val a, b to divide_fn: dividend: 1_i32, 2_i32 do main",
        "2:49: after a value with a name, the others need theirs too")]
    [TestCase(
        "main di val a to divide_fn: 7_i32, 2_i32 do main",
        "2:18: divide_fn gives back 2 values (quotient, remainder), and there is 1 name for that")]
    [TestCase(
        "main di val a, b to double_fn: 7_i32 do main",
        "2:21: double_fn gives back 1 value (doubled), and there are 2 names for that")]
    [TestCase(
        "main di val a to check_fn: 1_i32 do main",
        "2:18: check_fn gives back nothing, and there is 1 name for that")]
    [TestCase(
        "main di double_fn: 1_i32 do main",
        "2:9: double_fn gives back 1 value (doubled), which needs a val,"
            + " like val doubled to double_fn:")]
    [TestCase(
        "main di val a, b to divide_fn: 7_i32, 2_i32 then math_add 1_i32 do main",
        "2:45: then goes on with one value, and divide_fn gives back 2")]
    [TestCase(
        "main di val a, b to 1_i32 do main", "2:16: only a function can give more than one value")]
    [TestCase("main di val a, a to divide_fn: 7_i32, 2_i32 do main", "2:16: 'a' is there twice")]
    [TestCase(
        "main di var a to 1_i32 set a, a to divide_fn: 7_i32, 2_i32 do main",
        "2:31: 'a' is there twice")]
    [TestCase(
        "main di var a to 1_i64 set a to double_fn: 1_i32 do main",
        "2:33: 'a' is i64, so it cannot be set to i32")]
    [TestCase(
        "main di call double_fn do main",
        "2:9: a function of your own is called without call: double_fn:")]
    // A file is read from top to bottom
    [TestCase(
        "main di late_fn: do main def late_fn: di do def",
        "2:9: late_fn is written further down, so it cannot be used yet")]
    [TestCase(
        "def a_fn: di b_fn: do def main di a_fn: do main def b_fn: di do def",
        "2:35: a_fn uses b_fn, which is written further down, so it cannot be used yet")]
    [TestCase(
        "val a to b_fn: def b_fn: ret b_i32 di val b to 1_i32 ret b do def",
        "2:10: b_fn is written further down, so it cannot be used yet")]
    public void MistakesInCallingThem(string code, string expected)
    {
        Assert.That(TranslateWithFunctions(code), Is.EqualTo(expected));
    }

    // Defining functions
    [TestCase(
        "def a_fn: di do def",
        """
        fn a_fn() {
        }

        """)]
    [TestCase(
        "def a_fn: loop_u8, b_str, c_hex ret d_bool, e_str di val d to true_bool ret d,"
            + " e: b do def",
        """
        fn a_fn(_loop: u8, b: String, c: diana_program_spi::Color) -> (bool, String) {
            let d = true;
            return (d, b.clone());
        }

        """)]
    [TestCase(
        "def a_fn: b_bool di if b_bool di ret do if do def",
        """
        fn a_fn(b: bool) {
            if b {
                return;
            }
        }

        """)]
    [TestCase(
        "def a_fn: b_bool ret c_bool di if b_bool di ret c: b do if else di ret c: b do else do"
            + " def",
        """
        fn a_fn(b: bool) -> bool {
            if b {
                return b;
            } else {
                return b;
            }
        }

        """)]
    [TestCase(
        "def a_fn: b_bool ret c_bool di if b_bool di ret c: b do if else if b_bool di ret c: b"
            + " do else if else di ret c: b do else do def",
        """
        fn a_fn(b: bool) -> bool {
            if b {
                return b;
            } else if b {
                return b;
            } else {
                return b;
            }
        }

        """)]
    // Functions can use each other in any order
    [TestCase(
        "def a_fn: di b_fn: do def def b_fn: di a_fn: do def main di a_fn: do main",
        """
        fn a_fn() {
            b_fn();
        }

        fn b_fn() {
            a_fn();
        }

        pub fn main() {
            a_fn();
        }

        """)]
    public void DefiningFunctions(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    [TestCase(
        "def a_fn: b_bool ret c_bool di if b_bool di ret c: b do if else if b_bool di do else if"
            + " else di ret c: b do else do def",
        "1:117: a_fn can get here without a ret, and it gives back 1 value (c)")]
    [TestCase("def a: di do def", "1:5: the name of a function ends with _fn, like divide_fn")]
    [TestCase("def gfx_a_fn: di do def", "1:5: names starting with gfx_ are kept for gfx")]
    [TestCase(
        """
        def a_fn: di do def
        def a_fn: di do def
        """,
        "2:1: function 'a_fn' already defined on line 1")]
    [TestCase(
        "def a_fn: b_i32 ret di do def",
        "1:17: ret needs what the function gives back, like doubled_i32;"
            + " leave ret out when that is nothing")]
    [TestCase("def a_fn: number di do def", "1:11: 'number' needs its type, like number_i32")]
    [TestCase("def a_fn: b_i32, b_u8 di do def", "1:18: 'b' is there twice")]
    [TestCase(
        "def a_fn: ret_i32 di do def",
        "1:11: 'ret' is a word of Diana, so nothing else can have that name")]
    [TestCase("def a_fn: b_fn_i32 di do def", "1:11: names ending with _fn are kept for functions")]
    [TestCase("def a_fn: b_i32 di val b to 1_i32 do def", "1:24: there already is a val 'b'")]
    [TestCase(
        "def a_fn: b_i32 di set b to 1_i32 do def",
        "1:24: 'b' always stays the same: only what starts as a var can be set")]
    [TestCase(
        "def a_fn: ret b_i32 di val b to 1_i32 do def",
        "1:42: a_fn can get here without a ret, and it gives back 1 value (b)")]
    [TestCase(
        "def a_fn: c_bool ret b_i32 di val b to 1_i32 if c_bool di ret b do if do def",
        "1:74: a_fn can get here without a ret, and it gives back 1 value (b)")]
    [TestCase("def a_fn: di ret val b to 1_i32 do def", "1:18: nothing can come after a ret")]
    [TestCase("def a_fn: b_i32 di ret b do def", "1:24: a_fn gives back nothing, not 'b'")]
    [TestCase(
        "def a_fn: ret b_i32 di val b to 1_i32 ret b_i32 do def",
        "1:43: a_fn gives back 1 value (b), not 'b_i32' (ret leaves the type out)")]
    [TestCase(
        "def a_fn: ret b_i32 di val b to 1_i32 ret b, b do def", "1:46: 'b' is given back twice")]
    [TestCase("def a_fn: ret b_i32 di val b to 1_i32 ret b: b do def", "1:43: 'b: b' is written b")]
    [TestCase("def a_fn: c_i32 ret b_i32, c_i32 di ret c do def", "1:37: ret is missing 'b'")]
    [TestCase("def a_fn: ret b_i32 di ret b do def", "1:28: unknown val 'b'")]
    [TestCase(
        "def a_fn: c_i64 ret b_i32 di ret b: c do def",
        "1:37: 'c' is i64, and ret needs i32 here")]
    [TestCase("main di ret do main", "1:9: ret is only allowed in a def")]
    [TestCase(
        "def a_fn: di if gfx_key is key_w di do if do def",
        "1:17: gfx_key is only allowed in gfx_key_down")]
    public void MistakesInDefiningThem(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    // Vals a file shares
    // A program calculates what is above it first, and what is below it last
    [TestCase(
        """
        val a to 1_i32
        val b to math_add a_i32 1_i32
        main di val d to b_i32 do main
        val c to math_add b_i32 1_i32
        """,
        """
        use std::sync::LazyLock;

        static A: LazyLock<i32> = LazyLock::new(|| 1i32);
        static B: LazyLock<i32> = LazyLock::new(|| diana_math::add(&*A, &[&1i32]).to_i32());

        pub fn main() {
            LazyLock::force(&B);
            let d = *B;
            LazyLock::force(&C);
        }

        static C: LazyLock<i32> = LazyLock::new(|| diana_math::add(&*B, &[&1i32]).to_i32());

        """)]
    // More than one is calculated once, and what main holds is of main alone
    [TestCase(
        "def a_fn: b_str ret c_str, d_str di ret c: b, d: b do def val e, f to a_fn:"
        + """ "g"_str main di val h to f_str do main val h to e_str""",
        """
        use std::sync::LazyLock;

        fn a_fn(b: String) -> (String, String) {
            return (b.clone(), b.clone());
        }

        static E: LazyLock<(String, String)> = LazyLock::new(|| a_fn(String::from("g")));

        pub fn main() {
            LazyLock::force(&E);
            let h = E.1.clone();
        }

        static H: LazyLock<String> = LazyLock::new(|| E.0.clone());

        """)]
    [TestCase(
        "var a to 1_i32", "1:1: a var is only allowed in a function, what a file shares is a val")]
    [TestCase("val a to 1_i32 val a to 2_i32", "1:20: there already is a val 'a'")]
    [TestCase("val a to 1_i32 main di val a to 2_i32 do main", "1:28: there already is a val 'a'")]
    [TestCase("val a to 1_i32 def b_fn: a_i32 di do def", "1:26: there already is a val 'a'")]
    [TestCase(
        "val a to 1_i32 main di set a to 2_i32 do main",
        "1:28: 'a' always stays the same: only what starts as a var can be set")]
    [TestCase(
        "main di val b to a_i32 do main val a to 1_i32",
        "1:18: 'a' is written further down, so it cannot be read yet")]
    [TestCase(
        "val a to 1_i32 then math_add 1_i64",
        "1:30: math_add needs values of one type, got i32 and then i64 '1_i64' (cast it in a val"
            + " first, with as_i32)")]
    public void ValsThatAFileShares(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    // Values that may be missing, in functions and between them
    // A value that is there can go where one may be missing
    [TestCase(
        """
        def a_fn: b_i32?, c_ara_i32 ret d_i32?, e_ara_i32? di val f to 1_i32 ret d?: f, e_ara?: c_ara do def
        def g_fn: h_ara_i32 di val i?, j_ara? to a_fn: 1_i32, h_ara_i32 do def
        """,
        """
        fn a_fn(b: Option<i32>, c_ara: Vec<i32>) -> (Option<i32>, Option<Vec<i32>>) {
            let f = 1i32;
            return (Some(f), Some(c_ara.clone()));
        }

        fn g_fn(h_ara: Vec<i32>) {
            let (i, j_ara) = a_fn(Some(1i32), h_ara.clone());
        }

        """)]
    [TestCase(
        """
        def a_fn: b_i32? ret c_i32 di val d to 0_i32 val c to b_i32? else ret c: d ret c do def
        main di val e? to no_i32 val f to e_i32? else a_fn: 1_i32 do main
        """,
        """
        fn a_fn(b: Option<i32>) -> i32 {
            let d = 0i32;
            let c = match b { Some(value) => value, None => return d };
            return c;
        }

        pub fn main() {
            let e = None::<i32>;
            let f = e.unwrap_or_else(|| a_fn(Some(1i32)));
        }

        """)]
    // Shared ones are looked at where they are, and calculated when that can go wrong
    [TestCase(
        """
        val a to true_bool val b? to so_if a_bool 1_i32 val c to b_i32? else 0_i32
        main di val d to so b_i32? do main
        """,
        """
        use std::sync::LazyLock;

        static A: LazyLock<bool> = LazyLock::new(|| true);
        static B: LazyLock<Option<i32>> = LazyLock::new(|| (*A).then_some(1i32));
        static C: LazyLock<i32> = LazyLock::new(|| (*B).unwrap_or(0i32));

        pub fn main() {
            LazyLock::force(&B);
            LazyLock::force(&C);
            let d = B.is_some();
        }

        """)]
    [TestCase(
        "def a_fn: ret b_i32 di val b to 1_i32 ret b do def main di val c? to a_fn: do main",
        "1:64: names ending with ? are kept for what may be missing, and this i32 never is")]
    [TestCase("def a_fn: b_i32?, b_i32 di do def", "1:19: 'b' is there twice")]
    [TestCase("def a_fn: b?_i32 di do def", "1:11: 'b?_i32' needs its type, like number_i32")]
    [TestCase(
        "def a_fn: b_str? di do def",
        "1:11: 'b_str?' needs its type, like number_i32; a str is never missing, or in an array")]
    [TestCase(
        "def a_fn: b_i32 di do def main di val c? to 1_i32 a_fn: c_i32? do main",
        "1:57: b must be i32, got i32? 'c_i32?' (it may be missing: open it with else or with if"
            + " so first)")]
    [TestCase("def a_fn? : di do def", "1:5: only what may be missing has a name with ?")]
    [TestCase("main? di do main?", "1:1: only what may be missing has a name with ?")]
    public void ValuesThatMayBeMissingInFunctions(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }
}
