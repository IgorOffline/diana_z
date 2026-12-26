using System;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>What Diana programs become in Rust, and the mistakes the translator finds in
/// them</summary>
[TestFixture]
public class DianaTranslatorTests : BatchedTests
{
    private const string Words =
        "is not allowed: only lowercase a-z, digits 0-9 and '_' are allowed, plus ':' and ',' in"
        + " functions and calls, '-' right before a number, and '?' at the end of a name";

    private const string NoSuffix =
        "a number needs a type suffix, like 10_i32, -1_250_i64 or 30d5_f32 (d is the decimal"
        + " point)";

    private const string BadEnd = """a string must end with "_str, and cannot have a " inside""";

    private const string Word = "is a word of Diana, so nothing else can have that name";

    private const string Thousands13 = "_000_000_000_000_000_000_000_000_000_000_000_000_000";

    // Numbers
    [TestCase("val a to 1_000_000_i32", "let a = 1000000i32;")]
    [TestCase("val a to -1_000_i32", "let a = -1000i32;")]
    [TestCase("val a to 0_u8", "let a = 0u8;")]
    [TestCase("val a to 2_f64", "let a = 2.0f64;")]
    [TestCase("val a to -0d5_f32", "let a = -0.5f32;")]
    [TestCase("val a to 0d001_f64", "let a = 0.001f64;")]
    [TestCase("val a to 12_345d555_666_f64", "let a = 12345.555666f64;")]
    // The ends of a type
    [TestCase("val a to -2_147_483_648_i32", "let a = -2147483648i32;")]
    [TestCase("val a to 18_446_744_073_709_551_615_u64", "let a = 18446744073709551615u64;")]
    [TestCase("val a to -128_i8", "let a = -128i8;")]
    [TestCase("val a to 255_u8", "let a = 255u8;")]
    public void Numbers(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Numbers written wrong
    [TestCase("val a to 1000000_i32", "3:10: '1000000_i32' is written 1_000_000_i32")]
    [TestCase("val a to 007_i32", "3:10: '007_i32' is written 7_i32")]
    [TestCase("val a to 1_0000_i32", "3:10: '1_0000_i32' is written 10_000_i32")]
    [TestCase("val a to 1__000_i32", "3:10: '1__000_i32' is written 1_000_i32")]
    [TestCase("val a to 1.5_f64", "3:10: '1.5_f64' is written 1d5_f64")]
    [TestCase("val a to 1d5555_f64", "3:10: '1d5555_f64' is written 1d555_5_f64")]
    [TestCase("val a to 1d50_f64", "3:10: '1d50_f64' is written 1d5_f64")]
    [TestCase("val a to 2d0_f64", "3:10: '2d0_f64' is written 2_f64")]
    [TestCase("val a to -0_i32", "3:10: '-0_i32' is written 0_i32")]
    [TestCase("val a to -0d0_f64", "3:10: '-0d0_f64' is written 0_f64")]
    [TestCase("val a to 1d5_i32", "3:10: '1d5_i32' is not a number of type i32")]
    [TestCase("val a to 1d5d5_f64", "3:10: '1d5d5_f64' is not a number of type f64")]
    [TestCase("val a to 1d_f64", "3:10: '1d_f64' is not a number of type f64")]
    [TestCase("val a to .5_f64", "3:10: character '.' " + Words)]
    [TestCase("val a to - 5_i32", "3:10: character '-' " + Words)]
    [TestCase("val a to 5", "3:10: " + NoSuffix)]
    [TestCase("val a to 5_x32", "3:10: " + NoSuffix)]
    [TestCase("val a to 1_bool", "3:10: " + NoSuffix)]
    [TestCase("val a to -1_u32", "3:10: '-1_u32' does not fit in u32")]
    [TestCase("val a to 2_147_483_648_i32", "3:10: '2_147_483_648_i32' does not fit in i32")]
    [TestCase("val a to -129_i8", "3:10: '-129_i8' does not fit in i8")]
    [TestCase("val a to 256_u8", "3:10: '256_u8' does not fit in u8")]
    [TestCase(
        "val a to 1" + Thousands13 + "_f32",
        "3:10: '1" + Thousands13 + "_f32' does not fit in f32")]
    public void NumbersWrittenWrong(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Other values
    [TestCase("val a to true_bool", "let a = true;")]
    [TestCase("val a to false_bool", "let a = false;")]
    [TestCase("val a to empty_str", "let a = String::new();")]
    [TestCase(
        """val a to "Hello,  {Ana}! // é"_str""",
        """let a = String::from("Hello,  {Ana}! // é");""")]
    [TestCase("""val a to "back\slash"_str""", """let a = String::from("back\\slash");""")]
    [TestCase("val a to \"a\tb\"_str", """let a = String::from("a\u{9}b");""")]
    [TestCase("""val a to "CBA6F7"_hex""", "let a = diana_program_spi::Color::from_hex(0xCBA6F7);")]
    [TestCase("""val a to ""_str""", """3:10: '""_str' is written empty_str""")]
    [TestCase(
        """val a to "open""",
        """3:10: unterminated string: strings are written "..."_str on one line""")]
    [TestCase("val a to \"a\"", "3:12: " + BadEnd)]
    [TestCase("""val a to "a"b"_str""", "3:12: " + BadEnd)]
    [TestCase(
        """val a to "cba6f7"_hex""",
        """3:10: a color is six digits 0-9 or uppercase A-F, like "CBA6F7"_hex""")]
    public void OtherValues(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Reading a val
    [TestCase(
        """
        val a to 1_i32
        val b to a_i32
        """,
        """
        let a = 1i32;
        let b = a;
        """)]
    [TestCase(
        """
        val a to true_bool
        val b to a_bool
        """,
        """
        let a = true;
        let b = a;
        """)]
    [TestCase(
        """
        val a to "x"_str
        val b to a_str
        """,
        """
        let a = String::from("x");
        let b = a.clone();
        """)]
    [TestCase(
        """
        val a_val to 1_i32
        val b to a_val_i32
        """,
        """
        let a_val = 1i32;
        let b = a_val;
        """)]
    [TestCase(
        """
        val a to 1_i32
        val b to a
        """,
        "4:10: 'a' is read with its type: a_i32")]
    [TestCase(
        """
        val a to 1_i32
        val b to a_i64
        """,
        "4:10: 'a' is i32, so it is not read as a_i64")]
    [TestCase("val b to a_i32", "3:10: unknown value 'a_i32'")]
    [TestCase("val a to a_i32", "3:10: unknown value 'a_i32'")]
    public void ReadingAVal(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Casts
    [TestCase(
        """
        val a to 3_u32
        val b to as_f32 a_u32
        """,
        """
        let a = 3u32;
        let b = diana_math::number(&a).to_f32();
        """)]
    [TestCase(
        """
        val b to as_i32 -2d9_f64
        val c to b_i32
        """,
        """
        let b = diana_math::number(&-2.9f64).to_i32();
        let c = b;
        """)]
    [TestCase("val b to as_i32 3_i32", "3:10: '3_i32' already is i32")]
    [TestCase("val b to as_i32 true_bool", "3:17: cannot cast bool to i32")]
    [TestCase("""val b to as_i32 "a"_str""", "3:17: cannot cast str to i32")]
    [TestCase("""val b to as_i32 "CBA6F7"_hex""", "3:17: cannot cast hex to i32")]
    public void Casts(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Operations
    [TestCase(
        "val a to math_add 1_i32 2_i32 3_i32",
        "let a = diana_math::add(&1i32, &[&2i32, &3i32]).to_i32();")]
    [TestCase(
        "val a to math_mod 7d5_f64 2_f64",
        "let a = diana_math::modulo(&7.5f64, &[&2.0f64]).to_f64();")]
    [TestCase("val a to math_abs -5_i32", "let a = diana_math::abs(&-5i32).to_i32();")]
    [TestCase(
        "val a to math_wrap 370_f32 0_f32 360_f32",
        "let a = diana_math::wrap(&370.0f32, &0.0f32, &360.0f32).to_f32();")]
    [TestCase(
        """
        val a to 2_u8
        val b to less a_u8 3_u8
        val c to b_bool
        """,
        """
        let a = 2u8;
        let b = diana_math::less(&a, &3u8);
        let c = b;
        """)]
    [TestCase(
        "val a to equal true_bool false_bool", "let a = diana_math::equal_bool(true, false);")]
    [TestCase("val a to or true_bool false_bool", "let a = diana_math::or(true, &[false]);")]
    [TestCase(
        "val a to not true_bool val b to not a_bool",
        """
        let a = diana_math::not(true);
        let b = diana_math::not(a);
        """)]
    [TestCase(
        "val a to less_or_equal 1_i32 2_i32 then not",
        "let a = diana_math::not(diana_math::less_or_equal(&1i32, &2i32));")]
    // Each then goes on with the answer so far
    [TestCase(
        """
        val a to 7_i32
          then as_f64
          then math_div 2_f64
          then math_floor
          then less 4_f64
          then and true_bool
        val b to a_bool
        """,
        """
        let a = diana_math::and(diana_math::less(&diana_math::floor(&diana_math::div(&diana_math::number(&7i32).to_f64(), &[&2.0f64]).to_f64()).to_f64(), &4.0f64), &[true]);
        let b = a;
        """)]
    public void Operations(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Mistakes in operations
    [TestCase("val a to math_pow 1_i32", "3:10: unknown operation 'math_pow'")]
    [TestCase("val a to math_add", "3:10: math_add needs a value after it")]
    [TestCase("val a to 1_i32 then math_add", "3:21: math_add needs a value after it, got 0")]
    [TestCase("val a to math_abs 1_i32 2_i32", "3:10: math_abs needs one value, got 2")]
    [TestCase("val a to 1_i32 then math_abs 2_i32", "3:21: math_abs needs nothing after it, got 1")]
    [TestCase(
        "val a to math_clamp 3_i32 5_i32",
        "3:10: math_clamp needs a value, and then a low and a high end, got 2")]
    [TestCase(
        "val a to 3_i32 then math_clamp 5_i32",
        "3:21: math_clamp needs a low and a high end, got 1")]
    [TestCase("val a to equal 3_i32", "3:10: equal needs two values, got 1")]
    [TestCase(
        "val a to less 1_i32 2_i32 3_i32",
        "3:10: less needs two values, got 3 (join more questions with and)")]
    [TestCase("val a to 1_i32 then less", "3:21: less needs one value after it, got 0")]
    [TestCase(
        "val a to 1_i32 then less 2_i32 3_i32",
        "3:21: less needs one value after it, got 2 (join more questions with and)")]
    [TestCase("val a to and true_bool", "3:10: and needs at least two values, got 1")]
    [TestCase("val a to not true_bool false_bool", "3:10: not needs one value, got 2")]
    [TestCase("val a to not 1_i32", "3:14: not takes true or false, not i32")]
    [TestCase("val a to eq 1_i32 1_i32", "3:10: unknown operation 'eq'")]
    [TestCase("val a to as_f32 3_u32 4_u32", "3:23: as_f32 casts one value at a time")]
    [TestCase("val a to 1_i32 then as_i32", "3:21: '1_i32' already is i32")]
    [TestCase("val a to math_abs 1_i32 then as_i32", "3:30: what comes before then already is i32")]
    [TestCase(
        "val a to math_add 1_i32 2_i64",
        "3:25: math_add needs values of one type, got i32 and then i64 '2_i64' (cast it in a val"
            + " first, with as_i32)")]
    [TestCase(
        "val a to less 1_i32 true_bool",
        "3:21: less needs values of one type, got i32 and then bool 'true_bool'")]
    [TestCase("""val a to math_add "a"_str "b"_str""", "3:19: math_add takes numbers, not str")]
    [TestCase(
        "val a to math_round 3_i32",
        "3:21: math_round takes decimal numbers (f32 or f64), not i32")]
    [TestCase(
        "val a to equal 1_f64 1_f64",
        "3:16: equal takes whole numbers, or true and false, not f64")]
    [TestCase("val a to and 1_i32 1_i32", "3:14: and takes true or false, not i32")]
    public void MistakesInOperations(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Vars
    [TestCase(
        """
        var loop to 1_i32
        set loop to math_add loop_i32 1_i32
        """,
        """
        let mut _loop = 1i32;
        _loop = diana_math::add(&_loop, &[&1i32]).to_i32();
        """)]
    [TestCase(
        """
        val a to 1_i32
        set a to 2_i32
        """,
        "4:5: 'a' always stays the same: only what starts as a var can be set")]
    [TestCase("set a to 2_i32", "3:5: unknown var 'a'")]
    [TestCase(
        """
        var a to 1_i32
        set a to 2_i64
        """,
        "4:10: 'a' is i32, so it cannot be set to i64")]
    [TestCase(
        """
        var a to 1_i32
        val a to 2_i32
        """,
        "4:5: there already is a var 'a'")]
    // A var that is gone leaves nothing behind for the val that takes its name
    [TestCase(
        """
        if true_bool di var a to 1_i32 do if
        val a to 1_i32
        set a to 2_i32
        """,
        "5:5: 'a' always stays the same: only what starts as a var can be set")]
    public void Vars(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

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

    // Comments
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

    // Calls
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

    // Mistakes in defining them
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

    // Arrays
    [TestCase(
        "val a_ara to ara_new 2_i32 3_i32 val b_ara to a_ara_i32 val c to ara_len b_ara_i32",
        """
        let a_ara = vec![2i32, 3i32];
        let b_ara = a_ara.clone();
        let c = diana_math::ara_len(b_ara.len());
        """)]
    [TestCase(
        """val a_ara to ara_new "CBA6F7"_hex val b to ara_get a_ara_hex 0_u32""",
        """
        let a_ara = vec![diana_program_spi::Color::from_hex(0xCBA6F7)];
        let b = a_ara[diana_math::ara_place(a_ara.len(), 0u32)];
        """)]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b to ara_get a_ara_i32 0_u32 then math_add 1_i32",
        """
        let a_ara = vec![1i32];
        let b = diana_math::add(&a_ara[diana_math::ara_place(a_ara.len(), 0u32)], &[&1i32]).to_i32();
        """)]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b? to ara_get_so a_ara_i32 0_u32",
        """
        let a_ara = vec![1i32];
        let b = a_ara.get(0u32 as usize).copied();
        """)]
    [TestCase(
        "var a_ara to ara_new 1_i32 set a_ara to ara_new 2_i32 3_i32",
        """
        let mut a_ara = vec![1i32];
        a_ara = vec![2i32, 3i32];
        """)]
    public void Arrays(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Mistakes in arrays
    [TestCase("val a to ara_new 1_i32", "3:5: 'a' is an array, so its name ends with _ara")]
    [TestCase("val a_ara to ara_new", "3:14: ara_new needs a value after it")]
    [TestCase(
        "val a_ara to ara_new 1_i32 2_i64",
        "3:28: ara_new needs values of one type, got i32 and then i64 '2_i64' (cast it in a val"
            + " first, with as_i32)")]
    [TestCase(
        """val a_ara to ara_new "b"_str""",
        "3:22: an array holds numbers, true and false, or colors, not str")]
    [TestCase(
        "val a_ara to ara_new 1_i32 then math_add 1_i32",
        "3:33: then goes on with one value, and what comes before it is ara_i32")]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b to ara_get a_ara_i32 0_i32",
        "3:55: an index is u32, and the first one is 0_u32, got i32")]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b to ara_get a_ara_i32",
        "3:37: ara_get needs an array and an index, got 1")]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b to ara_len a_ara_i32 a_ara_i32",
        "3:37: ara_len needs one array, got 2")]
    [TestCase("val b to ara_len 1_i32", "3:18: ara_len takes an array, not i32")]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b to ara_get a_ara_i64 0_u32",
        "3:45: 'a_ara' is ara_i32, so it is not read as a_ara_i64")]
    [TestCase(
        "val a_ara to ara_new 1_i32 val b_ara to a_ara",
        "3:41: 'a_ara' is read with its type: a_ara_i32")]
    [TestCase(
        "val a to 0_u32 then ara_get 1_u32",
        "3:21: ara_get cannot come after then, it starts a val of its own")]
    [TestCase(
        "val a_ara to ara_new 1_i32 call print_line with s: a_ara_i32",
        "3:52: print_line prints a str, a number, or true or false, not ara_i32")]
    public void MistakesInArrays(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Values that may be missing
    [TestCase(
        "val a? to 1_i32 then math_add 2_i32 val b? to a_i32? val c? to no_i32",
        """
        let a = Some(diana_math::add(&1i32, &[&2i32]).to_i32());
        let b = a;
        let c = None::<i32>;
        """)]
    [TestCase(
        "val a_ara? to no_ara_i32 val b_ara? to a_ara_i32?",
        """
        let a_ara = None::<Vec<i32>>;
        let b_ara = a_ara.clone();
        """)]
    [TestCase(
        "val a? to so_if true_bool 1_i32 val b to so a_i32?",
        """
        let a = true.then_some(1i32);
        let b = a.is_some();
        """)]
    [TestCase(
        "val a? to 1_i32 val b to no a_i32?",
        """
        let a = Some(1i32);
        let b = a.is_none();
        """)]
    [TestCase(
        "val a? to 1_i32 val b to a_i32? else 0_i32 then math_add 1_i32",
        """
        let a = Some(1i32);
        let b = diana_math::add(&a.unwrap_or(0i32), &[&1i32]).to_i32();
        """)]
    [TestCase(
        "var a? to 1_i32 set a? to 2_i32 set a? to no_i32",
        """
        let mut a = Some(1i32);
        a = Some(2i32);
        a = None::<i32>;
        """)]
    [TestCase(
        "val a? to 1_i32 if so a_i32? to b di val c to b_i32 do if else di do else",
        """
        let a = Some(1i32);
        if let Some(b) = a {
            let c = b;
        } else {
        }
        """)]
    [TestCase(
        "val a_ara? to no_ara_i32 if so a_ara_i32? to b_ara di do if if no a_ara_i32? di do if",
        """
        let a_ara = None::<Vec<i32>>;
        if let Some(b_ara) = a_ara.clone() {
        }
        if a_ara.is_none() {
        }
        """)]
    [TestCase(
        "val a_ara to ara_new 1_i32 while so ara_get_so a_ara_i32 5_u32 to b di do while",
        """
        let a_ara = vec![1i32];
        while let Some(b) = a_ara.get(5u32 as usize).copied() {
        }
        """)]
    public void ValuesThatMayBeMissing(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Mistakes in those
    [TestCase("val a to no_i32", "3:5: 'a' may be missing, so its name ends with ?: a?")]
    [TestCase(
        """val a? to "b"_str""",
        "3:5: names ending with ? are kept for what may be missing, and this str never is")]
    [TestCase(
        "val a? to no_x32",
        "3:11: 'no_x32' has no type that can be missing, like no_i32 or no_ara_i32")]
    [TestCase("val a?? to 1_i32", "3:5: a name has at most one ?, and it goes last, like found?")]
    [TestCase("val a to 1_i32?", "3:10: a number is never missing, so it has no ?")]
    [TestCase("val a to 1_i32 val a? to 1_i32", "3:20: there already is a val 'a'")]
    [TestCase("val a? to 1_i32 val b to a_i32", "3:26: 'a?' is i32?, so it is not read as a_i32")]
    [TestCase(
        "val a? to 1_i32 val b to math_add a_i32?",
        "3:35: math_add takes numbers, not i32? (it may be missing: open it with else or with if"
            + " so first)")]
    [TestCase(
        "val a? to 1_i32 val b to math_add 1_i32 a_i32?",
        "3:41: math_add needs values of one type, got i32 and then i32? 'a_i32?' (it may be"
            + " missing: open it with else or with if so first)")]
    [TestCase(
        "val a to 1_i32 val b to a_i32 else 0_i32",
        "3:25: 'a_i32' is i32, which is never missing")]
    [TestCase(
        "val a? to 1_i32 val b to a_i32? else 0_i64",
        "3:38: else needs i32 like the value before it, got i64")]
    [TestCase("val a? to 1_i32 val b to a_i32? else ret", "3:38: ret is only allowed in a def")]
    [TestCase(
        "val a? to 1_i32 then so", "3:22: so cannot come after then, it starts a val of its own")]
    [TestCase(
        "val a? to no_i32 then math_add 1_i32",
        "3:23: then goes on with one value, and what comes before it is i32?")]
    [TestCase("val a? to so_if 1_i32 1_i32", "3:17: so_if needs true or false first, got i32")]
    [TestCase("val a? to so_if true_bool no_i32", "3:27: 'no_i32' may already be missing")]
    [TestCase(
        """val a? to so_if true_bool "b"_str""",
        "3:27: a str is never missing, use empty_str for that")]
    [TestCase(
        "val a? to 1_i32 if so a_i32? di do if",
        "3:20: so needs a name for what is there, like so found_i32? to number")]
    [TestCase("val a? to 1_i32 if so a_i32? to a di do if", "3:33: there already is a val 'a?'")]
    [TestCase(
        "val a? to 1_i32 if so a_i32? to b di do if val c to b_i32",
        "3:53: unknown value 'b_i32'")]
    [TestCase(
        "val a to 1_i32 if no a_i32 di do if", "3:22: 'a_i32' is i32, which is never missing")]
    [TestCase("val a to no true_bool", "3:13: 'true_bool' is bool, which is never missing")]
    [TestCase("val a? to 1_i32 val b to no a_i32? a_i32?", "3:26: no needs one value, got 2")]
    [TestCase(
        "val a? to 1_i32 then no", "3:22: no cannot come after then, it starts a val of its own")]
    [TestCase("var a? to 1_i32 set a to 2_i32", "3:21: unknown var 'a', there only is 'a?'")]
    [TestCase(
        "for a? from 0_i32 to 1_i32 di do for",
        "3:5: names ending with ? are kept for what may be missing, and this i32 never is")]
    public void MistakesInValuesThatMayBeMissing(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // Text
    [TestCase(
        """val a to "b"_str then str_add "c"_str 1_i32 then str_add true_bool""",
        """let a = diana_math::str_add(&diana_math::str_add("b", &[&"c", &1i32]), &[&true]);""")]
    [TestCase(
        "val a to empty_str val b to str_add a_str a_str val c to str_len b_str",
        """
        let a = String::new();
        let b = diana_math::str_add(&a, &[&a]);
        let c = diana_math::str_len(&b);
        """)]
    [TestCase("""val a to str_add "b"_str""", "3:10: str_add needs something to add to the str")]
    [TestCase("""val a to str_add 1_i32 "b"_str""", "3:18: str_add starts with a str, not i32")]
    [TestCase(
        """val a to str_add "b"_str "CBA6F7"_hex""",
        "3:26: str_add adds a str, a number, or true or false, not hex")]
    [TestCase("""val a to str_len "b"_str "c"_str""", "3:26: str_len measures one str at a time")]
    [TestCase("""val a to "b"_str then math_add 1_i32""", "3:10: math_add takes numbers, not str")]
    public void Text(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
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

    // Mistakes in assert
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

    /// <summary>The Rust of statements in a main, or the mistake in them; the first is on line 3
    /// </summary>
    private string TranslateMain(string statements)
    {
        const string Start = "pub fn main() {\n";
        const string End = "}\n";

        string rust = Answer("main\ndi\n" + statements + "\ndo main\n");
        if (!rust.StartsWith(Start, StringComparison.Ordinal)) return rust;
        string inside = rust.Substring(Start.Length, rust.Length - Start.Length - End.Length);
        // Every line loses the four spaces it is indented by inside main
        return Regex.Replace(inside, "^    ", "", RegexOptions.Multiline).Trim();
    }

    /// <summary>The Rust of code below double_fn, divide_fn and check_fn, which it can call, or the
    /// mistake in the file; those three are together on line 1</summary>
    private string TranslateWithFunctions(string code)
    {
        const string Functions =
            "def double_fn: number_i32 ret doubled_i32 di val doubled to math_add number_i32 number_i32"
            + " ret doubled do def"
            + " def divide_fn: dividend_i32, divisor_i32 ret quotient_i32, remainder_i32 di"
            + " val quotient to math_div dividend_i32 divisor_i32"
            + " val left to math_mod dividend_i32 divisor_i32"
            + " ret remainder: left, quotient do def"
            + " def check_fn: number_i32 di do def\n";
        // The Rust of the last of the three
        const string Last = "fn check_fn(number: i32) {\n}\n";

        string rust = Answer(Functions + code);
        int at = rust.IndexOf(Last, StringComparison.Ordinal);
        if (at < 0) return rust;
        return rust.Substring(at + Last.Length).Trim();
    }

    /// <summary>The mistake in a gfx program with these functions before its gfx_main, or nothing
    /// </summary>
    private string TranslateGfx(string functions)
    {
        string rust = Answer(
            functions + "\ngfx_main as g\ndi\ncall gfx_close_after with ms: 1_u32\ndo main");
        return rust.Contains("fn gfx_main()") ? "" : rust;
    }

    private string TranslateFile(string file)
    {
        return Answer(file);
    }

    protected override string[] AnswerAll(string[] questions)
    {
        return Translator.Translate("diana", questions);
    }
}
