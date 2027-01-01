using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Where the numbers of bars are in a line, by \override
/// Score.BarNumber.break-visibility</summary>
[TestFixture]
public class LunaNumberPlaceTest : LunaTranslatorTest
{
    const string Place = @"\override Score.BarNumber.break-visibility = ";

    const string Values = "1:25: this says where the numbers of bars are: #end-of-line-invisible"
        + " for every bar, #all-invisible for none or #begin-of-line-visible for the first one of"
        + " each line, as in " + Place + "#end-of-line-invisible";

    static readonly Regex sign = new Regex(
        @"StaffSign::(\w+)Number, SignLook::Omitted, LookSpan::(\w+)\)");

    [TestCase(Place + "#all-visible", "+LineEnd +Inner +LineStart")]
    [TestCase(Place + "#all-invisible", "-LineEnd -Inner -LineStart")]
    [TestCase(Place + "#begin-of-line-visible", "-LineEnd -Inner +LineStart")]
    [TestCase(Place + "#begin-of-line-invisible", "+LineEnd +Inner -LineStart")]
    [TestCase(Place + "#center-visible", "-LineEnd +Inner -LineStart")]
    [TestCase(Place + "#center-invisible", "+LineEnd -Inner +LineStart")]
    [TestCase(Place + "#end-of-line-visible", "+LineEnd -Inner -LineStart")]
    [TestCase(Place + "#end-of-line-invisible", "-LineEnd +Inner +LineStart")]
    [TestCase(Place + "##(#f #t #f)", "-LineEnd +Inner -LineStart")]
    [TestCase(Place + "##( #t  #f #t )", "+LineEnd -Inner +LineStart")]
    [TestCase(@"\revert Score.BarNumber.break-visibility", "-LineEnd -Inner +LineStart")]
    [TestCase(@"\once " + Place + "#all-invisible", "?LineEnd ?Inner ?LineStart")]
    public void PlacesInALine(string change, string expected)
    {
        string translated = TranslateFile(@"score s << \new Staff { " + change + " c'1 } >>");
        string found = "";
        foreach (Match match in sign.Matches(translated))
        {
            string span = match.Groups[2].Value;
            string holds = span == "UntilHere" ? "+" : span == "FromHere" ? "-" : "?";
            found += (found == "" ? "" : " ") + holds + match.Groups[1].Value;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(Place + "#sometimes c'1", Values)]
    [TestCase(Place + "##(#f #t) c'1", Values)]
    [TestCase(@"\once " + Place + "#all-visible c'1",
        @"1:25: a \once is only supported for a number that is left out, as in \once " + Place
            + @"#all-invisible: write this one without it, and \revert"
            + " Score.BarNumber.break-visibility in the next bar")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }
}
