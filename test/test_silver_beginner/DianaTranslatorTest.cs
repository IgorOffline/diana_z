using System;
using System.Text.RegularExpressions;

/// <summary>What Diana programs become in Rust, and the mistakes the translator finds in
/// them: what the tests of Diana share</summary>
public abstract class DianaTranslatorTest : BatchedTest
{
    protected const string Words =
        "is not allowed: only lowercase a-z, digits 0-9 and '_' are allowed, plus ':' and ',' in"
        + " functions and calls, '-' right before a number, and '?' at the end of a name";

    /// <summary>The Rust of statements in a main, or the mistake in them; the first is on line 3
    /// </summary>
    protected string TranslateMain(string statements)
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
    protected string TranslateWithFunctions(string code)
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
    protected string TranslateGfx(string functions)
    {
        string rust = Answer(
            functions + "\ngfx_main as g\ndi\ncall gfx_close_after with ms: 1_u32\ndo main");
        return rust.Contains("fn gfx_main()") ? "" : rust;
    }

    protected string TranslateFile(string file)
    {
        return Answer(file);
    }

    protected override string[] AnswerAll(string[] questions)
    {
        return Translator.Translate("diana", questions);
    }
}
