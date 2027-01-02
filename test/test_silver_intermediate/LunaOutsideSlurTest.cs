using NUnit.Framework;

namespace Diana.Test;

/// <summary>Signs beyond the slurs by \override Script.avoid-slur, and the one font that words can
/// name</summary>
[TestFixture]
public class LunaOutsideSlurTest : LunaTranslatorTest
{
    const string Outside = @"\override Script.avoid-slur = #'outside ";

    [TestCase(Outside + "c4-.( d) e-.", 2)]
    [TestCase(Outside + @"c4-.( d-.) \revert Script.avoid-slur e-.", 2)]
    [TestCase(@"\once " + Outside + "c4-.( d-.)", 1)]
    [TestCase("c4-.( d-.)", 0)]
    public void NotesWithSuchSigns(string music, int count)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(rust.Split(".with_scripts_outside_slurs()").Length - 1, Is.EqualTo(count));
    }

    [TestCase(@"\override Script.avoid-slur = #'inside c4",
        "1:11: signs such as a staccato or a fermata can only be put beyond the slurs, as in"
            + @" \override Script.avoid-slur = #'outside")]
    [TestCase(@"\override TextScript.font-name = #""Arial"" c4^""a""",
        "1:11: there is only one font for words: leave this out, or write \\markup \\finger for the"
            + " numbers of fingers, as in c''4^\\markup \\finger \"3-4\"")]
    // This font has no letters, so they are as usual
    [TestCase(@"\once \override TextScript.font-name = #""Emmentaler"" c4^""3-4""",
        "C3 Quarter over '3-4'")]
    public void OtherValues(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
