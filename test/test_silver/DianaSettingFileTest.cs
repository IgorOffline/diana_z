using NUnit.Framework;

/// <summary>What a .dini file with settings becomes in Rust, and the mistakes found in it</summary>
public class DianaSettingFileTest : BatchedTest
{
    protected override string[] AnswerAll(string[] questions)
    {
        return Translator.Translate("diana", "dini", questions);
    }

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
        "2:4: a setting is a number, like 10_i32, or true_bool or false_bool")]
    [TestCase(
        "[demo]\na: b_u32",
        "2:4: a setting is a number, like 10_i32, or true_bool or false_bool")]
    [TestCase(
        "[demo]\na_ara: 1_u32",
        "2:1: names ending with _ara are kept for arrays, and this is u32")]
    public void Mistakes(string file, string expected)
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
