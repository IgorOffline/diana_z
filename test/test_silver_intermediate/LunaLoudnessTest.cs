using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Words in place of a dynamic, such as #(make-dynamic-script "ffz")</summary>
[TestFixture]
public class LunaLoudnessTest : LunaTranslatorTest
{
    private const string Example =
        @", as in c4#(make-dynamic-script (markup #:normal-text #:italic ""più"" #:dynamic ""f""))";

    // Those with one dynamic among them are as loud as that one
    [TestCase(
        @"(markup #:normal-text #:italic ""più"" #:dynamic ""f"")",
        "F: più.italic() f.dynamic()")]
    [TestCase(
        @"(markup #:dynamic ""p"" #:normal-text #:italic ""legato"")",
        "P: p.dynamic() legato.italic()")]
    [TestCase(@"(markup #:normal-text ""in tempo"")", "-: in tempo")]
    [TestCase(
        @"(markup #:normal-text #:bold #:italic ""a"" ""f"")",
        "F: a.bold().italic() f.dynamic()")]
    [TestCase(@"(markup #:dynamic ""p"" #:dynamic ""f"")", "-: p.dynamic() f.dynamic()")]
    [TestCase(@"(markup #:normal-text (#:fontsize 3 ""a""))", "-: a.with_size(3)")]
    [TestCase(@"(markup #:normal-text #:simple ""a (b)"")", "-: a (b)")]
    // The letters of dynamics are in their own font, also after an #:italic
    [TestCase(@"""rf""", "-: rf.dynamic()")]
    [TestCase(@"(markup #:bold #:italic ""ffz"")", "-: ffz.dynamic()")]
    // One that there is already is the same as without all this
    [TestCase(@"""mf""", "Mf: ")]
    [TestCase(@"(markup #:dynamic ""sfz"")", "Sfz: ")]
    // Words as they are written elsewhere
    [TestCase(
        @"#{ \markup { \normal-text \italic poco \dynamic f } #}",
        "F: poco.italic() f.dynamic()")]
    [TestCase(@"#{ \markup \normal-text ""a) b"" #}", "-: a) b")]
    public void WordsOfADynamic(string words, string expected)
    {
        string rust = Translated("c'4#(make-dynamic-script " + words + ")");
        Match level = Regex.Match(rust, @"\.with_dynamic\(Dynamic::(\w+)\)");
        Match text = Regex.Match(rust, @"\.with_dynamic_text\(vec!\[(.*?)\]\)");
        string parts = Regex.Replace(text.Groups[1].Value, @"TextPart::new\(""(.*?)""\)", "$1");
        string name = level.Success ? level.Groups[1].Value : "-";
        string found = name + ": " + parts.Replace(", ", " ");
        Assert.That(found, Is.EqualTo(expected), rust);
    }

    // With a side or a place, in voices, while a note goes on, at a small note and under a rest
    [TestCase("c'4^? r", "c'4^\\mf r")]
    [TestCase("c'4-? r", "c'4\\mf r")]
    [TestCase("c'4-\\tweak X-offset #-1 ? r", "c'4-\\tweak X-offset #-1 \\mf r")]
    [TestCase(
        "c'4-\\tweak DynamicText.self-alignment-X #LEFT ? r",
        "c'4-\\tweak self-alignment-X #LEFT \\mf r")]
    [TestCase("\\dynamicUp c'4? r", "\\dynamicUp c'4\\mf r")]
    [TestCase("\\after 8 ? c'4 r", "\\after 8 \\mf c'4 r")]
    [TestCase("\\grace c'8? d'4 r?", "\\grace c'8\\mf d'4 r\\mf")]
    [TestCase("c'4\\< d'? r", "c'4\\< d'\\mf r")]
    [TestCase("\\omit DynamicText c'4? r", "\\omit DynamicText c'4\\mf r")]
    public void WhereADynamicCanBe(string longer, string shorter)
    {
        string words = longer.Replace(
            "?", "#(make-dynamic-script (markup #:normal-text \"a\" #:dynamic \"mf\"))");
        string[] both = TranslateTwo(
            @"\new Staff { " + words + " }", @"\new Staff { " + shorter + " }");
        Assert.That(both[0], Does.Contain("with_dynamic_text"));
        string bare = Regex.Replace(both[0], @"\.with_dynamic_text\(vec!\[.*?\]\)", "");
        Assert.That(bare, Is.EqualTo(both[1]));
    }

    [Test]
    public void InAVariable()
    {
        string rust = TranslateFile(
            "rf = #(make-dynamic-script \"rf\")\n"
                + "piup = #(make-dynamic-script (markup #:normal-text \"più\" #:dynamic \"p\"))\n"
                + @"score s << \new Staff { c'4\rf d'^\piup } >>");
        Assert.That(Regex.Count(rust, @"\.with_dynamic_text\("), Is.EqualTo(2), rust);
        Assert.That(rust, Does.Contain(".on_side(Sign::Dynamic, Side::Above)"));
    }

    [TestCase(
        @"""più f""",
        "the words of a make-dynamic-script are in letters of dynamics, which are only f, m, n, p,"
            + " r, s and z: write #:normal-text in front of other words")]
    [TestCase(
        @"(markup #:italic ""dolce"")",
        "the words of a make-dynamic-script are in letters of dynamics, which are only f, m, n, p,"
            + " r, s and z: write #:normal-text in front of other words")]
    [TestCase("name", "a make-dynamic-script has only the words of one dynamic" + Example)]
    [TestCase("", "a make-dynamic-script has only the words of one dynamic" + Example)]
    [TestCase(
        "(markup #:normal-text name)",
        "the words of a make-dynamic-script are in quotes, and each command in front of them has a"
            + " #:, so name is not supported there" + Example)]
    public void Mistakes(string words, string expected)
    {
        string answer = Translated("c'4#(make-dynamic-script " + words + ")");
        Assert.That(answer, Does.EndWith("1:30: " + expected));
    }

    [Test]
    public void OnlyOneDynamic()
    {
        Assert.That(
            Translated("c'4\\p#(make-dynamic-script \"rf\")"),
            Does.EndWith("a note has at most one dynamic, and this one has \\p already"));
    }

    private string Translated(string music) =>
        TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { c'4 }")[0];
}
