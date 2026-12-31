using NUnit.Framework;

/// <summary>What a .dini file with settings becomes in Rust, and the mistakes found in it</summary>
public class DianaSettingFileTest : BatchedTest
{
    protected override string[] AnswerAll(string[] questions)
    {
        return Translator.Translate("diana", "dini", questions);
    }

    private const string NotASetting =
        "a setting is a number, like 10_i32, or true_bool or false_bool, or an array of strings,"
            + " like ara_new \"a\"_str \"b\"_str";

    // A setting is a pub const, named after its section and itself
    [TestCase("", "")]
    [TestCase("// nothing yet\n\n[demo]\n", "")]
    [TestCase(
        "// regina.dini\n\n[demo]\ngfx_close_after: 4_750_u32\n",
        "pub const DEMO_GFX_CLOSE_AFTER: u32 = 4750u32;\n")]
    [TestCase(
        "[demo]\nsize: 0d5_f32\nloud: true_bool\n[test_two]\nsize: -1_i32\n",
        "pub const DEMO_SIZE: f32 = 0.5f32;\npub const DEMO_LOUD: bool = true;\n"
            + "pub const TEST_TWO_SIZE: i32 = -1i32;\n")]
    public void Settings(string file, string expected)
    {
        Assert.That(Answer(file), Is.EqualTo(expected));
    }

    // Numbers are written as in a .diana file, and names follow the same rules
    [TestCase("[demo]\na: 4750_u32", "2:4: '4750_u32' is written 4_750_u32")]
    [TestCase("[demo]\na: 1_u32\na: 2_u32", "3:1: there already is a setting 'demo_a'")]
    [TestCase(
        "[demo]\na: \"Ana\"_str",
        "2:4: " + NotASetting)]
    [TestCase(
        "[demo]\na: b_u32",
        "2:4: " + NotASetting)]
    [TestCase(
        "[demo]\na_ara: 1_u32",
        "2:1: names ending with _ara are kept for arrays, and this is u32")]
    public void Mistakes(string file, string expected)
    {
        Assert.That(Answer(file), Is.EqualTo(expected));
    }

    // An array of strings is written as in a .diana file, on one line or more
    [TestCase(
        "[demo]\npage_ara: ara_new\n  \"keys\"_str\n  // \"times\"_str\n"
            + "  \"clefs\"_str\na: 1_u32\n",
        "pub const DEMO_PAGE_ARA: &[&str] = &[\"keys\", \"clefs\"];\n"
            + "pub const DEMO_A: u32 = 1u32;\n")]
    [TestCase(
        "[demo]\na_ara: ara_new \"set\"_str empty_str\n[test]\n",
        "pub const DEMO_A_ARA: &[&str] = &[\"set\", \"\"];\n")]
    public void Arrays(string file, string expected)
    {
        Assert.That(Answer(file), Is.EqualTo(expected));
    }

    [TestCase("[demo]\na_ara: ara_new\nb: 1_u32", "2:8: ara_new needs a value after it")]
    [TestCase(
        "[demo]\na: ara_new \"b\"_str", "2:1: 'demo_a' is an array, so its name ends with _ara")]
    [TestCase(
        "[demo]\na_ara: ara_new \"b\"_str 1_i32",
        "2:24: an array in a .dini file holds strings, like \"a\"_str, not '1_i32'")]
    [TestCase("[demo]\na: math_add 1_i32 2_i32", "2:4: " + NotASetting)]
    [TestCase(
        "[demo]\na_ara: ara_new \"b\"_str\na_ara: ara_new \"c\"_str",
        "3:1: there already is a setting 'demo_a_ara'")]
    public void MistakesInArrays(string file, string expected)
    {
        Assert.That(Answer(file), Is.EqualTo(expected));
    }

    // A setting before any [section] is a mistake
    [Test]
    public void NoSection()
    {
        Assert.That(Answer("a: 1_u32"), Does.StartWith("1:1: "));
    }
}
