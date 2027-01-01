using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How rehearsal marks are written, by \set Score.rehearsalMarkFormatter</summary>
[TestFixture]
public class LunaMarkFormatTest : LunaTranslatorTest
{
    const string Format = @"\set Score.rehearsalMarkFormatter = #format-mark-";

    const string Formats = "1:25: this is how all staves write their rehearsal marks: as letters,"
        + " as the alphabet with an I, as numbers or as barnumbers, and each of them also in a box"
        + " or circle, as in " + Format + "box-letters";

    static readonly Regex mark = new Regex(
        @"with_mark\((\d+)\)|MarkFigure::(\w+), MarkFrame::(\w+)\), (\d+)\)|Mark::Number\((\d+)\)");

    [TestCase(@"\mark \default c'1", "1")]
    [TestCase(Format + @"letters \mark \default c'1", "Letters None 1")]
    [TestCase(Format + @"box-letters \mark \default c'1 \mark 9 c'",
        "Letters Box 1, Letters Box 9")]
    [TestCase(Format + @"circle-alphabet \mark 9 c'1", "Alphabet Circle 9")]
    [TestCase(Format + @"alphabet \mark 9 c'1", "Alphabet None 9")]
    [TestCase(Format + @"circle-numbers \mark 9 c'1", "Numbers Circle 9")]
    [TestCase(@"\mark \default " + Format + "box-letters c'1", "Letters Box 1",
        Description = "one at the same time counts")]
    [TestCase(@"\mark \default c'1 " + Format + @"box-letters \mark \default c'",
        "1, Letters Box 2")]
    [TestCase(@"\once " + Format + @"box-letters \mark \default c'1 \mark \default c'",
        "Letters Box 1, 2")]
    [TestCase(@"\once " + Format + @"box-letters c'1 \mark \default c'", "1")]
    [TestCase(Format + @"box-letters c'1 \mark \default", "Letters Box 1")]
    // The number of the bar, and the letters after it count on
    [TestCase(Format + @"box-barnumbers c'1 c'2 \mark \default c' c'1 \mark \default",
        "Numbers Box 2, Numbers Box 4")]
    [TestCase(Format + @"barnumbers \partial 4 c'4 \mark 5 c'1 " + Format
        + @"letters \mark \default c'", "Numbers None 1, Letters None 6")]
    public void WaysToWriteMarks(string music, string expected)
    {
        string translated = TranslateFile(@"score s << \new Staff { " + music + " } >>");
        string found = "";
        foreach (Match match in mark.Matches(translated))
        {
            string format = match.Groups[2].Value + " " + match.Groups[3].Value + " ";
            found += (found == "" ? "" : ", ") + format.TrimStart() + match.Groups[1].Value
                + match.Groups[4].Value + match.Groups[5].Value;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"\set rehearsalMarkFormatter = #format-mark-letters c'1", Formats)]
    [TestCase(@"\set Staff.rehearsalMarkFormatter = #format-mark-letters c'1", Formats)]
    [TestCase(Format + "triangle c'1", Formats)]
    [TestCase(@"\unset Score.rehearsalMarkFormatter c'1",
        "1:25: without this there are no rehearsal marks at all: for letters without a box write "
            + Format + "letters")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }
}
