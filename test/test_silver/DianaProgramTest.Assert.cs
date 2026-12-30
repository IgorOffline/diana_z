using NUnit.Framework;

/// <summary>
/// Mistakes in assert and expect fail, the tests in Rust they become, gfx, and slideshows
/// </summary>
public partial class DianaProgramTest
{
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
