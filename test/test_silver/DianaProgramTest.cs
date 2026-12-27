using NUnit.Framework;

/// <summary>Programs, windows and slides, and the statements in them</summary>
[TestFixture]
public class DianaProgramTest : DianaTranslatorTest
{
    private const string Word = "is a word of Diana, so nothing else can have that name";

    // if, while and for
    [TestCase(
        "if true_bool di val a to 1_i32 do if else di val a to 2_i32 do else",
        """
        if true {
            let a = 1i32;
        } else {
            let a = 2i32;
        }
        """)]
    [TestCase(
        "if less 1_i32 2_i32 di do if",
        """
        if diana_math::less(&1i32, &2i32) {
        }
        """)]
    [TestCase(
        """
        var a to 0_i32
        while less a_i32 5_i32 di set a to math_add a_i32 1_i32 do while
        """,
        """
        let mut a = 0i32;
        while diana_math::less(&a, &5i32) {
            a = diana_math::add(&a, &[&1i32]).to_i32();
        }
        """)]
    [TestCase(
        "for x from 0_u32 to 3_u32 di call print_line with s: x_u32 do for",
        """
        for x in 0u32..3u32 {
            println!("{}", x);
        }
        """)]
    // The index is free again after its for
    [TestCase(
        """
        for x from 0_u8 to 3_u8 di do for
        val x to 1_i32
        """,
        """
        for x in 0u8..3u8 {
        }
        let x = 1i32;
        """)]
    [TestCase("if 1_i32 di do if", "3:4: if needs true or false, and '1_i32' is i32")]
    [TestCase(
        "while math_add 1_i32 2_i32 di do while",
        "3:7: while needs true or false, and 'math_add' is i32")]
    [TestCase(
        "for x from 0_f32 to 3_f32 di do for", "3:12: for counts in whole numbers, not in f32")]
    [TestCase(
        "for x from 0_u32 to 3_i32 di do for",
        "3:21: to must be u32, got i32 '3_i32' (cast it in a val first, with as_u32)")]
    [TestCase(
        "for x from 0_u32 to 3_u32 di set x to 1_u32 do for",
        "3:34: 'x' always stays the same: only what starts as a var can be set")]
    [TestCase(
        "for x from 0_u32 to 3_u32 di for x from 0_u32 to 3_u32 di do for do for",
        "3:34: there already is a val 'x'")]
    [TestCase(
        """
        for x from 0_u32 to 3_u32 di do for
        val a to x_u32
        """,
        "4:10: unknown value 'x_u32'")]
    [TestCase(
        """
        if true_bool di do if else di val a to 1_i32 do else
        val b to a_i32
        """,
        "4:10: unknown value 'a_i32'")]
    [TestCase("if true_bool di do while", "3:20: missing 'if' at 'while'")]
    [TestCase(
        "while gfx_key is key_w di do while",
        "3:7: mismatched input 'gfx_key' expecting {'so', 'no', 'true_bool', 'false_bool',"
            + " 'empty_str', STR, NUM, HEX, ID}")]
    public void IfWhileAndFor(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // else if, which only runs when nothing before it was true
    [TestCase(
        "var a? to 1_i32 if no a_i32? di do if else if so a_i32? to b di val c to b_i32 do else"
            + " if else if true_bool di do else if else di do else",
        """
        let mut a = Some(1i32);
        if a.is_none() {
        } else if let Some(b) = a {
            let c = b;
        } else if true {
        } else {
        }
        """)]
    // An if that comes after an else is one of its own
    [TestCase(
        "if true_bool di do if else di do else if true_bool di do if",
        """
        if true {
        } else {
        }
        if true {
        }
        """)]
    [TestCase(
        "if true_bool di do if else if 1_i32 di do else if",
        "3:31: if needs true or false, and '1_i32' is i32")]
    [TestCase("if true_bool di do if else if true_bool di do if", "3:47: missing 'else' at 'if'")]
    [TestCase(
        "if true_bool di do if else if true_bool di val a to 1_i32 do else if val b to a_i32",
        "3:79: unknown value 'a_i32'")]
    public void ElseIf(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // for: through every value of an array, or counting from one number up to another
    [TestCase(
        "val a_ara to ara_new 1_i32 2_i32 for b from a_ara_i32 di val c to b_i32 do for",
        """
        let a_ara = vec![1i32, 2i32];
        for b in a_ara.clone() {
            let c = b;
        }
        """)]
    [TestCase(
        "val a_ara? to no_ara_i32 for b from a_ara_i32? di do for",
        "3:37: for goes through an array, or counts from one number to another,"
            + " and this is only ara_i32? (it may be missing: open it with else or with if so"
            + " first)")]
    [TestCase(
        "for b from 5_i32 di do for",
        "3:12: for goes through an array, or counts from one number to another,"
            + " and this is only i32")]
    [TestCase(
        "val a_ara to ara_new 1_i32 for b from a_ara_i32 to 2_i32 di do for",
        "3:52: for goes through a whole array, so leave to out")]
    [TestCase(
        "val a_ara to ara_new 1_i32 for b_ara from a_ara_i32 di do for",
        "3:32: names ending with _ara are kept for arrays, and this is i32")]
    [TestCase(
        "val a_ara to ara_new 1_i32 for b from a_ara_i32 di set b to 2_i32 do for",
        "3:56: 'b' always stays the same: only what starts as a var can be set")]
    [TestCase(
        "for a from 5_i32 to 0_i32 di do for",
        "3:21: for only counts up, so it never gets from 5_i32 to 0_i32 (count down with a var"
            + " and a while)")]
    [TestCase(
        "for a from 1_000_i32 to -1_000_i32 di do for",
        "3:25: for only counts up, so it never gets from 1_000_i32 to -1_000_i32 (count down"
            + " with a var and a while)")]
    // The same number twice is no way down, and an end that is a val is only known later
    [TestCase(
        "for a from 5_i32 to 5_i32 di do for",
        """
        for a in 5i32..5i32 {
        }
        """)]
    [TestCase(
        "val a to 0_i32 for b from 5_i32 to a_i32 di do for",
        """
        let a = 0i32;
        for b in 5i32..a {
        }
        """)]
    public void For(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Names
    // Rust has a meaning for these, Diana does not
    [TestCase(
        """
        val loop to 1_i32
        val b to loop_i32
        """,
        """
        let _loop = 1i32;
        let b = _loop;
        """)]
    [TestCase("val self to 1_i32", "let _self = 1i32;")]
    [TestCase("val math_addition to 1_i32", "let math_addition = 1i32;")]
    [TestCase(
        """
        val a to 1_i32
        val a to 2_i32
        """,
        "4:5: there already is a val 'a'")]
    [TestCase("val math_add to 1_i32", "3:5: 'math_add' " + Word)]
    [TestCase("val i32 to 1_i32", "3:5: 'i32' " + Word)]
    [TestCase("val while to 1_i32", "3:5: 'while' " + Word)]
    [TestCase("var then to 1_i32", "3:5: 'then' " + Word)]
    [TestCase("val as_f32 to 1_i32", "3:5: 'as_f32' " + Word)]
    [TestCase("for less from 1_i32 to 2_i32 di do for", "3:5: 'less' " + Word)]
    [TestCase("val true to 1_i32", "3:5: 'true' " + Word)]
    [TestCase("val no_left to 1_i32", "3:5: names starting with no_ are kept for missing values")]
    [TestCase("val gfx_a to 1_i32", "3:5: names starting with gfx_ are kept for gfx")]
    [TestCase("val double_fn to 1_i32", "3:5: names ending with _fn are kept for functions")]
    [TestCase(
        "val first_ara to 1_i32",
        "3:5: names ending with _ara are kept for arrays, and this is i32")]
    [TestCase("val _a to 1_i32", "3:5: a name starts with a letter a-z")]
    [TestCase("val A to 1_i32", "3:5: character 'A' " + Words)]
    public void Names(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    [TestCase(
        """
        // a note, with 'any' "text" {
        val a to 1_i32
        """,
        "let a = 1i32;")]
    [TestCase("\t  // indented", "")]
    [TestCase("""val a to "https://x"_str""", """let a = String::from("https://x");""")]
    [TestCase("val a to 1_i32 // note", "3:16: a comment goes on a line of its own")]
    public void Comments(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Programs and windows
    [TestCase(
        "main di do main",
        """
        pub fn main() {
        }

        """)]
    [TestCase(
        "loop di do loop",
        """
        pub fn _loop() {
        }

        """)]
    [TestCase(
        "main di do other", "1:12: function 'main' must be closed with 'do main', not 'do other'")]
    [TestCase(
        """
        a di do a
        a di do a
        """,
        "2:1: function 'a' already defined on line 1")]
    [TestCase(
        "gfx_render di do gfx_render",
        "1:1: gfx_render needs a gfx_main in the same file to run in")]
    [TestCase(
        "gfx_slide as a di do a",
        "1:1: gfx_slide 'a' needs a gfx_main in the same file to run in")]
    [TestCase(
        "gfx_other di do gfx_other",
        "1:1: unknown gfx hook 'gfx_other', expected gfx_key_down or gfx_render")]
    [TestCase(
        "gfx_main as g di do main",
        "1:21: gfx_main must end with call gfx_close_after with ms: ..._u32,"
            + " which closes its window")]
    [TestCase(
        "gfx_main as g di call gfx_close_after with ms: 1_i32 do main",
        "1:48: ms must be u32, got i32 '1_i32' (cast it in a val first, with as_u32)")]
    public void ProgramsAndWindows(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    // assert
    [TestCase(
        "val a to 1_i32 assert a is 1_i32",
        """
        let a = 1i32;
        diana_math::assert_is("a", &a, &1i32);
        """)]
    [TestCase(
        "val a to 1_i32 val b to 1_i32 assert a is b_i32",
        """
        let a = 1i32;
        let b = 1i32;
        diana_math::assert_is("a", &a, &b);
        """)]
    [TestCase(
        """val a to "x"_str assert a is empty_str""",
        """
        let a = String::from("x");
        diana_math::assert_is("a", &a, &String::new());
        """)]
    [TestCase(
        "val a_ara to ara_new 1_i32 2_i32 assert a_ara is 1_i32 2_i32",
        """
        let a_ara = vec![1i32, 2i32];
        diana_math::assert_is("a_ara", &a_ara, &vec![1i32, 2i32]);
        """)]
    [TestCase(
        "val a? to 1_i32 assert a? is 1_i32",
        """
        let a = Some(1i32);
        diana_math::assert_is("a?", &a, &Some(1i32));
        """)]
    [TestCase(
        "val a? to 1_i32 assert a? is no_i32",
        """
        let a = Some(1i32);
        diana_math::assert_is("a?", &a, &None::<i32>);
        """)]
    [TestCase(
        "val a_ara? to no_ara_i32 assert a_ara? is 1_i32",
        """
        let a_ara = None::<Vec<i32>>;
        diana_math::assert_is("a_ara?", &a_ara, &Some(vec![1i32]));
        """)]
    [TestCase(
        "val a_ara? to no_ara_i32 assert a_ara? is no_ara_i32",
        """
        let a_ara = None::<Vec<i32>>;
        diana_math::assert_is("a_ara?", &a_ara, &None::<Vec<i32>>);
        """)]
    public void AssertStatement(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    [TestCase("assert a is 1_i32", "3:8: unknown val 'a'")]
    [TestCase("val a to 1_i32 assert a_i32 is 1_i32", "3:23: assert leaves the type out: assert a")]
    [TestCase(
        "val a? to 1_i32 assert a_i32? is 1_i32", "3:24: assert leaves the type out: assert a?")]
    [TestCase("val a? to 1_i32 assert a is 1_i32", "3:24: unknown val 'a', there only is 'a?'")]
    [TestCase("val a to 1_i32 assert a is 1_i64", "3:28: 'a' is i32, so assert needs i32, got i64")]
    [TestCase(
        "val a to 1_i32 assert a is no_i32", "3:28: 'a' is i32, so assert needs i32, got i32?")]
    [TestCase("val a to 1_i32 assert a is 1_i32 2_i32", "3:34: 'a' is one i32, got 2 values")]
    [TestCase(
        "val a? to 1_i32 assert a? is no_i64",
        "3:30: 'a?' is i32?, so assert needs i32?, got i64?")]
    [TestCase(
        "val a_ara to ara_new 1_i32 assert a_ara is 1_i32 2_u8",
        "3:50: 'a_ara' is ara_i32, so assert needs values of type i32, got u8")]
    [TestCase(
        "val a_ara to ara_new 1_i32 assert a_ara is a_ara_i32",
        "3:44: 'a_ara' is ara_i32, so assert needs values of type i32, got ara_i32")]
    [TestCase(
        """val c to "F38BA8"_hex assert c is c_hex""",
        "3:30: a color cannot be compared, it is only for gfx_draw_*")]
    [TestCase(
        "val assert to 1_i32",
        "3:5: 'assert' is a word of Diana, so nothing else can have that name")]
    [TestCase(
        "val is to 1_i32", "3:5: 'is' is a word of Diana, so nothing else can have that name")]
    [TestCase(
        "val expect_fail to 1_i32",
        "3:5: 'expect_fail' is a word of Diana, so nothing else can have that name")]
    public void MistakesInAssert(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // What an expect_fail in a file becomes: nothing when the translator finds the mistake itself
    [TestCase(
        """
        expect_fail "unknown value 'b_i32'"_str
        di main di val a to b_i32 do main do expect_fail
        """,
        "")]
    // Up to the last quote on the line
    [TestCase(
        """
        expect_fail "'""_str' is written empty_str"_str
        di main di val a to ""_str do main do expect_fail
        """,
        "")]
    [TestCase(
        """
        expect_fail "wrong"_str
        di main di val a to b_i32 do main do expect_fail
        """,
        "2:21: expected \"wrong\", got \"unknown value 'b_i32'\"")]
    // One inside another
    [TestCase(
        """
        expect_fail "expected "wrong", got "unknown value 'b_i32'""_str
        di
        expect_fail "wrong"_str
        di main di val a to b_i32 do main do expect_fail
        do expect_fail
        """,
        "")]
    // It uses what is above it, and what it has is gone after it
    [TestCase(
        """
        val a to 1_i32
        expect_fail "there already is a val 'a'"_str
        di val a to 2_i32 do expect_fail
        val b to 2_i32
        """,
        """
        use std::sync::LazyLock;

        static A: LazyLock<i32> = LazyLock::new(|| 1i32);
        static B: LazyLock<i32> = LazyLock::new(|| 2i32);

        """)]
    [TestCase(
        """
        def a_fn: di do def
        expect_fail "function 'a_fn' already defined on line 1"_str
        di def a_fn: di do def do expect_fail
        """,
        """
        fn a_fn() {
        }

        """)]
    [TestCase(
        """
        expect_fail "a_fn is written further down, so it cannot be used yet"_str
        di main di a_fn: do main do expect_fail
        def a_fn: di do def
        """,
        """
        fn a_fn() {
        }

        """)]
    [TestCase(
        """
        expect_fail "'b' is written further down, so it cannot be read yet"_str
        di main di val a to b_i32 do main do expect_fail
        val b to 1_i32
        """,
        """
        use std::sync::LazyLock;

        static B: LazyLock<i32> = LazyLock::new(|| 1i32);

        """)]
    [TestCase(
        """
        expect_fail "gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its window"_str
        di gfx_main as g di do main do expect_fail
        """,
        "")]
    [TestCase(
        """
        expect_fail "no"_str
        di gfx_main as g di call gfx_close_after with ms: 1_u32 do main do expect_fail
        """,
        "2:4: expect_fail does not open windows: here it only finds mistakes the translator sees")]
    [TestCase(
        "expect_fail_on_line_1 di do expect_fail_on_line_1",
        "1:1: names starting with expect_fail are kept for expect_fail")]
    public void WhatAnExpectFailInAFileBecomes(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    // The ones that have to run become tests in Rust
    [Test]
    public void ExpectFailsThatHaveToRunBecomeTestsInRust()
    {
        Assert.That(
            TranslateFile(
                """
                def one_fn: ret one_i32
                di
                  val one to 1_i32
                  ret one
                do def
                main
                di
                do main
                expect_fail "a is 1_i32, expected 2_i32"_str
                di
                  val a to one_fn:
                  main
                  di
                    assert a is 2_i32
                  do main
                do expect_fail
                expect_fail "nothing failed, expected "b""_str
                di
                  expect_fail "b"_str
                  di
                    val b to 1_i32
                  do expect_fail
                do expect_fail

                """),
            Is.EqualTo(
                """
                fn one_fn() -> i32 {
                    let one = 1i32;
                    return one;
                }

                pub fn main() {
                }

                #[cfg(test)]
                mod expect_fail_on_line_9 {
                    use super::*;

                    use std::sync::LazyLock;

                    static A: LazyLock<i32> = LazyLock::new(|| one_fn());

                    fn main() {
                        LazyLock::force(&A);
                        diana_math::assert_is("a", &*A, &2i32);
                    }

                    #[test]
                    pub fn expect_fail() {
                        diana_math::expect_fail("a is 1_i32, expected 2_i32", || {
                            main();
                        });
                    }
                }

                #[cfg(test)]
                mod expect_fail_on_line_17 {
                    use super::*;

                    #[cfg(test)]
                    mod expect_fail_on_line_19 {
                        use super::*;

                        use std::sync::LazyLock;

                        static B: LazyLock<i32> = LazyLock::new(|| 1i32);

                        pub fn expect_fail() {
                            diana_math::expect_fail("b", || {
                                LazyLock::force(&B);
                            });
                        }
                    }

                    #[test]
                    pub fn expect_fail() {
                        diana_math::expect_fail("nothing failed, expected \"b\"", || {
                            expect_fail_on_line_19::expect_fail();
                        });
                    }
                }

                """));
    }

    // Mistakes in gfx
    [TestCase("gfx_key_down di if gfx_key is key_up di do if do gfx_key_down", "")]
    [TestCase(
        "gfx_key_down di if gfx_key is key_f13 di do if do gfx_key_down",
        "1:31: unknown key 'key_f13', expected key_a to key_z, key_0 to key_9, key_space,"
            + " key_enter, key_escape, key_tab, key_up, key_down, key_left or key_right")]
    [TestCase(
        "gfx_key_down di if gfx_key is key_w di do if else if gfx_key is key_s di do else if do"
            + " gfx_key_down",
        "")]
    [TestCase(
        "gfx_key_down di if gfx_key eq key_w di do if do gfx_key_down",
        "1:28: missing 'is' at 'eq'")]
    // The vals of a block are gone when it ends
    [TestCase(
        """
        gfx_key_down di if gfx_key is key_w di val a to 1_i32 do if
        val a to 2_i32
        do gfx_key_down
        """,
        "")]
    [TestCase(
        """
        gfx_key_down di if gfx_key is key_w di val a to 1_i32 do if
        val b to a_i32
        do gfx_key_down
        """,
        "2:10: unknown value 'a_i32'")]
    [TestCase(
        """
        gfx_slide as a di
        call gfx_draw_circle with x: 1_i32, y: 1_f32, r: 1_f32, color: "CBA6F7"_hex
        do a
        """,
        "2:30: x must be f32, got i32 '1_i32' (cast it in a val first, with as_f32)")]
    [TestCase(
        """
        gfx_slide as a di
        call gfx_draw_circle with x: 1_f32, y: 1_f32, r: 1_f32, color: 1_f32
        do a
        """,
        "2:64: color must be hex, got f32 '1_f32'")]
    [TestCase(
        "gfx_slide as a di do a gfx_render di do gfx_render",
        "1:1: a file draws with either gfx_render or gfx_slide, not both")]
    [TestCase(
        "gfx_slide as a di do a gfx_slide as b di do b",
        "4:1: with more than one gfx_slide, gfx_main needs call gfx_next_slide_after with ms:"
            + " ..._u32 right before gfx_close_after")]
    public void MistakesInGfx(string functions, string expected)
    {
        Assert.That(TranslateGfx(functions), Is.EqualTo(expected));
    }

    // A slideshow
    [Test]
    public void Slideshow()
    {
        Assert.That(
            TranslateFile(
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
                  if gfx_key is key_0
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

                """),
            Is.EqualTo(
                """
                fn dot(gfx_painter: &mut dyn diana_program_spi::Painter) {
                    let c = diana_program_spi::Color::from_hex(0xF38BA8);
                    gfx_painter.circle(1.0f32, 2.0f32, 0.5f32, c);
                }

                fn loop_two(gfx_painter: &mut dyn diana_program_spi::Painter) {
                }

                fn gfx_key_down(gfx_keyboard: &dyn diana_program_spi::Keyboard) {
                    if gfx_keyboard.is_down(diana_program_spi::Key::Digit0) {
                        println!("zero");
                    }
                }

                pub fn gfx_main() -> diana_program_spi::Program {
                    let n = 10i32;
                    diana_program_spi::Program {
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

                """));
    }
}
