using System.IO;
using NUnit.Framework;

/// <summary>Reading the settings of a .dini file in a .diana file</summary>
public class DianaSettingTest : DianaTranslatorTest
{
    protected override string[] AnswerAll(string[] questions)
    {
        string folder = Directory.CreateTempSubdirectory("diana_test_").FullName;
        try
        {
            // So its Rust is the module crate::small
            string file = Path.Combine(folder, "small.dini");
            File.WriteAllText(file, "[demo]\ngfx_close_after: 4_750_u32\n");
            return Translator.Translate("diana", "diana", questions, "--setting", file);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // A setting is read like a shared val, but it cannot be set, and its name is taken
    [TestCase(
        "call print_line with s: demo_gfx_close_after_u32",
        "println!(\"{}\", crate::small::DEMO_GFX_CLOSE_AFTER);")]
    [TestCase(
        "call print_line with s: demo_gfx_close_after_i32",
        "3:25: 'demo_gfx_close_after' is u32, so it is not read as demo_gfx_close_after_i32")]
    [TestCase(
        "val demo_gfx_close_after to 1_u32",
        "3:5: there already is a val 'demo_gfx_close_after'")]
    [TestCase("set demo_gfx_close_after to 1_u32",
        "3:5: 'demo_gfx_close_after' always stays the same: only what starts as a var can be set")]
    public void InMain(string statements, string expected)
    {
        Assert.That(TranslateMain(statements), Is.EqualTo(expected));
    }

    // What the gfx module does with it
    [Test]
    public void ClosesAWindow()
    {
        string rust = TranslateFile(
            "gfx_main as g di call gfx_close_after with ms: demo_gfx_close_after_u32 do main");
        Assert.That(rust, Does.Contain("close_after_ms: crate::small::DEMO_GFX_CLOSE_AFTER,"));
    }
}
