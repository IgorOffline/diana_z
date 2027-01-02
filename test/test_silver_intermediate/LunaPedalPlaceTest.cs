using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Where the signs of the pedals are in a \new Dynamics</summary>
[TestFixture]
public class LunaPedalPlaceTest : LunaTranslatorTest
{
    static readonly Regex place = new Regex(@"with_pedal_alignment\(Pedal::(\w+), (-?\d+)\)");

    [TestCase(@"s1\sustainOn\unaCorda", "")]
    [TestCase(@"\override SustainPedal.self-alignment-X = #-1 s2\sustainOn s\sustainOff",
        "Sustain -100, Sustain -100")]
    [TestCase(@"\override UnaCordaPedal.self-alignment-X = #LEFT s2\unaCorda\sustainOn s\treCorde",
        "Soft -100, Soft -100")]
    [TestCase(@"\once \override SustainPedal.self-alignment-X = #0.5 s2\sustainOn s\sustainOff",
        "Sustain 50")]
    [TestCase(@"\override SustainPedal.self-alignment-X = #CENTER s2\sustainOn"
            + @" \revert SustainPedal.self-alignment-X s\sustainOff",
        "Sustain 0")]
    [TestCase(@"\override SustainPedal.self-alignment-X = #-1 s1\p", "",
        Description = "no pedal moves there")]
    // An una corda is under a Ped. as usual
    [TestCase(@"\override SustainPedal.outside-staff-priority = #2"
            + @" \override UnaCordaPedal.outside-staff-priority = #1 s1\sustainOn\unaCorda", "")]
    [TestCase(@"\override SustainPedal.outside-staff-priority = #2 s1\sustainOn\unaCorda", "")]
    public void PlaceInDynamics(string signs, string expected)
    {
        Assert.That(Places(@"\new Staff { c'1 } \new Dynamics { " + signs + " }"),
            Is.EqualTo(expected));
    }

    [Test]
    public void NothingInAStaffWithNotes()
    {
        string staff = @"\new Staff { \override SustainPedal.self-alignment-X = #-1"
            + @" \override UnaCordaPedal.outside-staff-priority = #3 c'1\sustainOn\unaCorda }";
        Assert.That(Places(staff), Is.EqualTo(""));
    }

    [TestCase(@"\override SustainPedal.self-alignment-X = #20 s1\sustainOn",
        "1:47: the sign of a pedal starts at its note with #LEFT, ends there with #RIGHT, or has"
            + @" its middle there with #CENTER, as in \override SustainPedal.self-alignment-X ="
            + " #LEFT; a number for it is from -10 to 10")]
    [TestCase(@"\override UnaCordaPedal.outside-staff-priority = ##f s1\unaCorda",
        "1:47: the pedal with the lower number is under the other one: write a number, as in"
            + @" \override UnaCordaPedal.outside-staff-priority = #1")]
    [TestCase(@"\override UnaCordaPedal.outside-staff-priority = #1 s1\unaCorda\sustainOn",
        "1:47: " + Order)]
    [TestCase(@"\override SustainPedal.outside-staff-priority = #1"
            + @" \override UnaCordaPedal.outside-staff-priority = #2 s1\unaCorda\sustainOn",
        "1:98: " + Order)]
    public void PlaceThatIsNotSupported(string signs, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { c'1 } \new Dynamics { " + signs + " }"),
            Is.EqualTo(expected));
    }

    // A pedal is under its staff in any case
    [TestCase(@"c'2_\sustainOn c'^\sustainOff")]
    [TestCase(@"c'2-\sustainOn c'-\sustainOff")]
    public void SideOfAPedal(string music)
    {
        Assert.That(TranslateMusic(music),
            Is.EqualTo("C4 Half Sustain down, C4 Half Sustain up"));
    }

    string Places(string staves)
    {
        string rust = TranslateFile("score s << " + staves + " >>");
        string found = "";
        foreach (Match match in place.Matches(rust))
        {
            string one = match.Groups[1].Value + " " + match.Groups[2].Value;
            found += (found == "" ? "" : ", ") + one;
        }
        return found;
    }

    const string Order =
        "an una corda over a Ped. is not supported: give it the lower number, as in"
        + @" \override UnaCordaPedal.outside-staff-priority = #1 and \override"
        + " SustainPedal.outside-staff-priority = #2";
}
