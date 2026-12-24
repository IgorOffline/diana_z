#:include common/DianaPrograms.cs

// What Diana's calculations, casts, questions, arrays and text answer, and when they stop the
// program because there is no right answer; each of these is a small program of its own

using System;
using System.Collections.Generic;

const string LargestF32 = "340_282_346_638_528_859_811_704_183_484_516_925_440";
string huge = "1" + Text.Repeat("_000", 100) + "_f64";
List<DianaCase> cases = new List<DianaCase>();

// The others follow one by one
Is(
    "math_add 0_i32 1_i32 2_i32 3_i32", "6_i32",
    "math_sub 2_u32 1_u32 1_u32", "0_u32",
    "math_mul 1d5_f32 2_f32", "3_f32",
    "math_div 1_000_u32 10_u32 4_u32", "25_u32",
    "math_div -17_i32 5_i32", "-3_i32",
    "math_mod 7d5_f64 2_f64", "1d5_f64",
    "math_mod -17_i32 5_i32", "-2_i32",
    "math_min 7_i32 3_i32 9_i32", "3_i32",
    "math_max -2_i64 -7_i64", "-2_i64",
    "math_hypot 3_f64 4_f64", "5_f64",
    "math_add 340_282_366_920_938_463_463_374_607_431_768_211_454_u128 1_u128",
    "340_282_366_920_938_463_463_374_607_431_768_211_455_u128",
    "math_add 5_i32", "5_i32",
    // The lowest number and -1 leave nothing
    "math_mod -2_147_483_648_i32 -1_i32", "0_i32");

// One value
Is(
    "math_abs -5_i32", "5_i32",
    "math_abs 5_u8", "5_u8",
    "math_abs -0d25_f64", "0d25_f64",
    "math_floor -2d1_f32", "-3_f32",
    "math_ceil 2d1_f32", "3_f32",
    "math_round -2d5_f64", "-3_f64",
    "math_sin 0_f64", "0_f64",
    "math_cos 0_f32", "1_f32");

// Keeping a value in a range
Is(
    "math_clamp 15_i32 0_i32 10_i32", "10_i32",
    "math_clamp -1_i32 0_i32 10_i32", "0_i32",
    "math_clamp 0d5_f32 0_f32 1_f32", "0d5_f32",
    "math_clamp 3_i32 7_i32 7_i32", "7_i32");

// Going around
Is(
    "math_wrap 12_i32 0_i32 10_i32", "2_i32",
    "math_wrap -1_i32 0_i32 10_i32", "9_i32",
    "math_wrap -10_i32 0_i32 10_i32", "0_i32",
    "math_wrap 10_u8 3_u8 10_u8", "3_u8",
    "math_wrap 1_u8 3_u8 10_u8", "8_u8",
    "math_wrap 370_f64 0_f64 360_f64", "10_f64",
    "math_wrap 360_f32 0_f32 360_f32", "0_f32",
    "math_wrap -0d000_000_000_000_000_000_01_f64 0_f64 360_f64", "0_f64");

// Every range of i8, against the same in numbers with room to spare
Runs("math_wrap in every range of i8", """
    main
    di
      for low from -128_i32 to 127_i32
      di
        val above to math_add low_i32 1_i32
        for high from above_i32 to 128_i32
        di
          val value_ara to ara_new -128_i32 -100_i32 -1_i32 0_i32 1_i32 77_i32 127_i32 low_i32 high_i32
          for i from 0_u32 to 9_u32
          di
            val value to ara_get value_ara_i32 i_u32
            val turn to math_sub high_i32 low_i32
            val past to math_sub value_i32 low_i32 then math_mod turn_i32
            val expected to math_add past_i32 turn_i32 then math_mod turn_i32 then math_add low_i32
            val small to as_i8 value_i32
            val from_low to as_i8 low_i32
            val to_high to as_i8 high_i32
            val wrapped to math_wrap small_i8 from_low_i8 to_high_i8
            val answer to as_i32 wrapped_i8
            assert answer is expected_i32
          do for
        do for
      do for
    do main
    """, "");

// No right answer
Stops(
    "math_sub 0_u32 1_u32", "0 math_sub 1 does not fit in u32",
    "math_abs -128_i8", "math_abs -128 does not fit in i8",
    "math_mul " + LargestF32 + "_f32 10_f32",
    "34028235" + Text.Repeat("0", 31) + " math_mul 10 does not fit in f32",
    "math_div 7_i32 0_i32", "7 math_div 0 has no answer",
    "math_mod 1d5_f64 0_f64", "1.5 math_mod 0 has no answer",
    "math_clamp 3_i32 5_i32 2_i32", "math_clamp needs its low end first, got 5 and 2",
    "math_wrap 3_i32 1_i32 1_i32", "math_wrap needs its low end first, got 1 and 1");

// Casts keep what fits, and a whole number drops what is after the point
Is(
    "as_i64 3_u32", "3_i64",
    "as_i8 -128_i128", "-128_i8",
    "as_u128 170_141_183_460_469_231_731_687_303_715_884_105_727_i128",
    "170_141_183_460_469_231_731_687_303_715_884_105_727_u128",
    "as_f32 0d5_f64", "0d5_f32",
    "as_f64 0d5_f32", "0d5_f64",
    "as_f32 3_u32", "3_f32",
    "as_u32 2d9_f32", "2_u32",
    "as_i32 -2d9_f64", "-2_i32",
    "as_u32 -0d9_f64", "0_u32");
Stops(
    "as_u32 -1_i32", "-1 does not fit in u32",
    "as_i32 2_147_483_648_f64", "2147483648 does not fit in i32",
    "as_i128 " + huge, "1" + Text.Repeat("0", 300) + " does not fit in i128",
    "as_f32 " + huge, "1" + Text.Repeat("0", 300) + " does not fit in f32");

// Questions about two values: is the first less than the second, equal to it, and so on
Is(
    "less 1_i32 2_i32", "true_bool",
    "less 2_i32 2_i32", "false_bool",
    "less 3_i32 2_i32", "false_bool",
    "less_or_equal 1_i32 2_i32", "true_bool",
    "less_or_equal 2_i32 2_i32", "true_bool",
    "less_or_equal 3_i32 2_i32", "false_bool",
    "greater 3d5_f64 1_f64", "true_bool",
    "greater 1_f64 1_f64", "false_bool",
    "greater 0d5_f64 1_f64", "false_bool",
    "greater_or_equal 5_i32 4_i32", "true_bool",
    "greater_or_equal 5_i32 5_i32", "true_bool",
    "greater_or_equal 5_i32 9_i32", "false_bool",
    "equal 3_i32 3_i32", "true_bool",
    "equal 3_i32 4_i32", "false_bool",
    "equal false_bool false_bool", "true_bool",
    "equal true_bool false_bool", "false_bool",
    "not_equal 3_i32 4_i32", "true_bool",
    "not_equal 3_i32 3_i32", "false_bool",
    "not_equal true_bool false_bool", "true_bool",
    "not_equal true_bool true_bool", "false_bool");

// not turns true into false, and false into true
Is(
    "not true_bool", "false_bool",
    "not false_bool", "true_bool",
    "less 1_i32 2_i32 then not", "false_bool");

// `and` is true when all of them are, `or` when one is
Is(
    "and true_bool true_bool true_bool", "true_bool",
    "and true_bool true_bool false_bool", "false_bool",
    "and false_bool true_bool", "false_bool",
    "or false_bool false_bool true_bool", "true_bool",
    "or true_bool false_bool", "true_bool",
    "or false_bool false_bool", "false_bool");

// Arrays: the first value is at 0, and past the end there is none
InMain(
    "val a_ara to ara_new 2_i32 3_i32 5_i32 val b to ara_get a_ara_i32 0_u32 assert b is 2_i32", "",
    "val a_ara to ara_new 2_i32 3_i32 5_i32 val b to ara_get a_ara_i32 2_u32 assert b is 5_i32", "",
    "val a_ara to ara_new 2_i32 3_i32 5_i32 val b to ara_len a_ara_i32 assert b is 3_u32", "",
    "val a_ara to ara_new 2d5_f64 3d5_f64 val b? to ara_get_so a_ara_f64 1_u32 assert b? is 3d5_f64",
    "",
    "val a_ara to ara_new 2d5_f64 3d5_f64 val b? to ara_get_so a_ara_f64 2_u32 assert b? is no_f64",
    "",
    "val a_ara to ara_new 2_i32 3_i32 5_i32 val b to ara_get a_ara_i32 3_u32",
    "ara_get 3 is past the end of an array of 3, whose first value is at 0");

// for goes through an array as it was when the loop started;
// of an if and its else ifs, only the first that is true runs
InMain(
    """
    var a_ara to ara_new 2_i32 3_i32 5_i32
    var sum to 0_i32
    for b from a_ara_i32
    di
      set a_ara to ara_new 100_i32
      set sum to math_add sum_i32 b_i32
    do for
    assert sum is 10_i32
    assert a_ara is 100_i32
    """,
    "",
    """
    var a_ara to ara_new 0_i32
    for b from 1_i32 to 5_i32
    di
      if equal b_i32 1_i32 di set a_ara to ara_new b_i32 10_i32 do if
      else if less b_i32 3_i32 di assert a_ara is 1_i32 10_i32 do else if
      else if less b_i32 4_i32 di set a_ara to ara_new b_i32 30_i32 do else if
      else di assert a_ara is 3_i32 30_i32 set a_ara to ara_new b_i32 40_i32 do else
    do for
    assert a_ara is 4_i32 40_i32
    """,
    "",
    "val a? to no_i32 val b to no a_i32? assert b is true_bool", "",
    "val a? to 1_i32 val b to no a_i32? assert b is false_bool", "");

// Text: numbers and bools are added as they print, and a letter is one however it is stored
Is(
    """str_add "Trees: "_str 3_u32 " frozen, "_str 0d5_f32 " "_str true_bool""",
    """
    "Trees: 3 frozen, 0.5 true"_str
    """,
    """
    str_len "Šnajder"_str
    """,
    "7_u32",
    "str_len empty_str", "0_u32");

// assert goes on when the val is what it should be, and writes values as in a program when not
InMain(
    "val a to 5_i32 assert a is 5_i32", "",
    "val a? to no_i32 assert a? is no_i32", "",
    "val a to 1_250_i32 assert a is 0_i32", "a is 1_250_i32, expected 0_i32",
    "val a to -128_i8 assert a is 0_i8", "a is -128_i8, expected 0_i8",
    "val a to -1_000_000_i64 assert a is 0_i64", "a is -1_000_000_i64, expected 0_i64",
    "val a to 0d5_f32 assert a is 0_f32", "a is 0d5_f32, expected 0_f32",
    "val a to -1_234d567_8_f64 assert a is 2_f64", "a is -1_234d567_8_f64, expected 2_f64",
    // Zero with a minus, which only a calculation can give
    "val a to math_mul 0_f64 -1_f64 assert a is 1_f64", "a is 0_f64, expected 1_f64",
    "val a to true_bool assert a is false_bool", "a is true_bool, expected false_bool",
    """val a to "Ana"_str assert a is empty_str""", """a is "Ana"_str, expected empty_str""",
    "val a_ara to ara_new 2_i32 3_i32 assert a_ara is 2_i32", "a_ara is 2_i32 3_i32, expected 2_i32",
    "val a? to 5_u8 assert a? is no_u8", "a? is 5_u8, expected no_u8",
    "val a_ara? to no_ara_f32 assert a_ara? is 1_f32", "a_ara? is no_ara_f32, expected 1_f32");

// expect_fail goes on only after exactly the mistake it expects
WholeFile(
    """
    expect_fail "sum is 5_i32, expected 6_i32"_str
    di main di val sum to 5_i32 assert sum is 6_i32 do main do expect_fail
    """,
    "",
    """
    expect_fail "a mistake"_str
    di main di do main do expect_fail
    """,
    """nothing failed, expected "a mistake" """.TrimEnd(),
    """
    expect_fail "a mistake"_str
    di main di val a to math_div 7_i32 0_i32 do main do expect_fail
    """,
    """expected "a mistake", got "7 math_div 0 has no answer" """.TrimEnd());

string[] sources = new string[cases.Count];
for (int i = 0; i < sources.Length; i++) sources[i] = cases[i].Source;
string[] messages = DianaPrograms.Run("math", sources);
for (int i = 0; i < messages.Length; i++)
{
    Check.Equal(cases[i].Name, cases[i].Expected, messages[i]);
}

return Check.Result();

// Most of these take pairs, one after the other: pairs[i] is the first of a pair, pairs[i + 1]
// the second

// A calculation and its answer
void Is(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        string statements = "val a to " + pairs[i] + "\nassert a is " + pairs[i + 1];
        Runs(pairs[i], WithMain(statements), "");
    }
}

// A calculation and the message it stops with
void Stops(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        Runs(pairs[i], WithMain("val a to " + pairs[i]), pairs[i + 1]);
    }
}

// What is in a main, and the message it stops with, or nothing
void InMain(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2) Runs(pairs[i], WithMain(pairs[i]), pairs[i + 1]);
}

// A whole file, and the message it stops with, or nothing
void WholeFile(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2) Runs(pairs[i], pairs[i], pairs[i + 1]);
}

// They all run together at the end, as one Rust program
void Runs(string name, string source, string expected)
{
    cases.Add(new DianaCase(name, source, expected));
}

static string WithMain(string statements)
{
    return "main\ndi\n" + statements + "\ndo main\n";
}

/// <summary>A Diana program, and the message it should stop with, or nothing</summary>
class DianaCase
{
    public readonly string Name;
    public readonly string Source;
    public readonly string Expected;

    public DianaCase(string name, string source, string expected)
    {
        Name = name;
        Source = source;
        Expected = expected;
    }
}
