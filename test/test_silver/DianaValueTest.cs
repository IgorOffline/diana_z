using NUnit.Framework;

/// <summary>Numbers, text, arrays and what may be missing, and calculating with them</summary>
[TestFixture]
public class DianaValueTest : DianaTranslatorTest
{
    private const string NoSuffix =
        "a number needs a type suffix, like 10_i32, -1_250_i64 or 30d5_f32 (d is the decimal"
        + " point)";

    private const string BadEnd = """a string must end with "_str, and cannot have a " inside""";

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
}
