using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How the right pedal of a piano is written, by \set Staff.pedalSustainStyle</summary>
[TestFixture]
public class LunaPedalStyleTest : LunaTranslatorTest
{
    const string Mixed = @"\set Staff.pedalSustainStyle = #'mixed ";

    static readonly Regex sign = new Regex(
        @"\.pedal_(down|up)\(Pedal::Sustain\)|PedalStyle::(\w+)\)");

    [TestCase(@"c4\sustainOn d\sustainOff", "down up")]
    [TestCase(Mixed + @"c4\sustainOn d\sustainOff", "Mixed down Mixed up")]
    [TestCase(@"\set Staff.pedalSustainStyle = #'bracket c4\sustainOn d\sustainOff\sustainOn e",
        "Bracket down Bracket up down")]
    [TestCase(Mixed + @"\set Staff.pedalSustainStyle = #'text c4\sustainOn", "down")]
    [TestCase(Mixed + @"c4\sustainOn d\sustainOff \unset Staff.pedalSustainStyle e\sustainOn",
        "Mixed down Mixed up down")]
    [TestCase(Mixed + @"c4\sostenutoOn", "", Description = "only the right pedal")]
    [TestCase(@"c4\sustainOn } \new Staff { \set Score.pedalSustainStyle = #'mixed c4",
        "Mixed down", Description = "of any staff")]
    [TestCase(@"c4\sustainOn } \new Staff { " + Mixed + "c4", "down",
        Description = "of this staff")]
    public void StyleOfThePedal(string music, string expected)
    {
        string translated = TranslateFile(@"score s << \new Staff { " + music + " } >>");
        string found = "";
        foreach (Match match in sign.Matches(translated))
        {
            string one = match.Groups[1].Value + match.Groups[2].Value;
            found += (found == "" ? "" : " ") + one;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"\set pedalSustainStyle = #'mixed c4",
        @"1:11: a pedal is for all voices of a staff: write"
            + @" \set Staff.pedalSustainStyle = #'mixed, or Score for all")]
    [TestCase(@"\set Staff.pedalSustainStyle = #'line c4",
        "1:11: the signs of a pedal are #'text, which is a Ped. and a star, a #'bracket, or"
            + " #'mixed, which is a Ped. and a line, as in"
            + @" \set Staff.pedalSustainStyle = #'mixed")]
    [TestCase(@"\once " + Mixed + "c4",
        @"1:11: a \once would end before the pedal goes up again: write this without it, and"
            + @" \unset Staff.pedalSustainStyle later")]
    [TestCase(@"c4\sustainOn " + Mixed + @"d\sustainOff",
        "1:24: the pedal is down here: write this where it goes down the next time")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
