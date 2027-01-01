using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How far the bracket of an \ottava is from the notes</summary>
[TestFixture]
public class LunaOttavaPaddingTest : LunaTranslatorTest
{
    const string Staff = @"\override Staff.OttavaBracket.padding = ";
    const string Score = @"\override Score.OttavaBracket.padding = ";
    const string Revert = @"\revert Staff.OttavaBracket.padding ";

    static readonly Regex ottava = new Regex(
        @"with_ottava\((-?\d+)\)(?:\.with_ottava_padding\((\d+)\))?");

    [TestCase(@"\ottava 1 c'''1", "1")]
    [TestCase(Staff + @"#2 \ottava 1 c'''1 \ottava 0 c''", "1 by 200, 0")]
    [TestCase(@"\ottava 1 " + Staff + @"#1.5 c'''1 \ottava -1 c'", "1 by 150, -1 by 150")]
    [TestCase(@"\ottava 1 c'''1 " + Staff + @"#2 c''' \ottava 1 c'''", "1, 1 by 200",
        Description = "not for a bracket that is there already")]
    [TestCase(@"\once " + Staff + @"#2 \ottava 1 c'''1 \ottava 1 c'''", "1 by 200, 1")]
    [TestCase(@"\once " + Staff + @"#2 c''1 \ottava 1 c'''", "1")]
    [TestCase(Staff + @"#2 \ottava 1 c'''1 " + Revert + @"\ottava 1 c'''", "1 by 200, 1")]
    // That of the staff counts more than that of the score
    [TestCase(Staff + "#2 " + Score + @"#3 \ottava 1 c'''1 " + Revert + @"\ottava 1 c'''",
        "1 by 200, 1 by 300")]
    [TestCase(@"<< { \ottava 1 c'''1 } \\ { " + Staff + "#2 c''1 } >>", "1 by 200",
        Description = "in any voice")]
    [TestCase(@"\ottava 1 c'''1 } \new Staff { " + Staff + "#2 c''1", "1",
        Description = "of this staff")]
    [TestCase(@"\ottava 1 c'''1 } \new Staff { " + Score + "#2 c''1", "1 by 200",
        Description = "of any staff")]
    public void PaddingOfBrackets(string music, string expected)
    {
        string translated = TranslateFile(@"score s << \new Staff { " + music + " } >>");
        string found = "";
        foreach (Match match in ottava.Matches(translated))
        {
            string padding = match.Groups[2].Success ? " by " + match.Groups[2].Value : "";
            found += (found == "" ? "" : ", ") + match.Groups[1].Value + padding;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"\override OttavaBracket.padding = #2",
        @"1:11: the bracket of an \ottava is for all voices of a staff: write"
            + " Staff.OttavaBracket.padding, or Score.OttavaBracket.padding for all staves")]
    [TestCase(Staff + "#101",
        @"1:11: this padding is how far the bracket of an \ottava is from the staff and its notes,"
            + " in spaces between staff lines, as in " + Staff + "#2, and at most 100 of them")]
    public void Mistakes(string change, string expected)
    {
        Assert.That(TranslateMusic(change + " c4"), Is.EqualTo(expected));
    }
}
