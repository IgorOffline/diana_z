using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>\tweak X-offset in front of a dynamic, and \override Script.padding</summary>
[TestFixture]
public class LunaDynamicStartTest : LunaTranslatorTest
{
    const string OnlyDynamics = @": a \tweak X-offset is only supported right in front of a"
        + @" dynamic, as in c4-\tweak X-offset #-2 \mf";

    static readonly Regex place = new Regex(
        @"Dynamic::(\w+)\)|with_dynamic_start\((-?\d+)\)|with_script_padding\((\d+)\)");

    [TestCase(@"c4-\tweak X-offset #-2 \mf", "Mf -200")]
    [TestCase(@"c4\tweak X-offset #.25 \mf d\f", "Mf 25 F")]
    [TestCase(@"c4^\tweak DynamicText.X-offset #+1 \p\<( d)\!", "P 100")]
    [TestCase(@"\grace c8-\tweak X-offset #1 \f d4", "F 100")]
    [TestCase(@"\override Script.padding = #1 c4-. d e\fermata", "100 100")]
    [TestCase(@"\once \override Script.padding = #1.5 c4-. d-.", "150")]
    [TestCase(@"\override Staff.Script.padding = #1 \override Script.padding = #2 c4-."
        + @" \revert Script.padding d-.", "200 100")]
    public void PlacesOfSigns(string music, string expected)
    {
        string found = "";
        foreach (Match match in place.Matches(TranslateFile("music m { " + music + " }")))
        {
            string one = match.Groups[1].Value + match.Groups[2].Value + match.Groups[3].Value;
            found += (found == "" ? "" : " ") + one;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"c4-\tweak X-offset #2 ^""a""", "1:14" + OnlyDynamics)]
    [TestCase(@"c4-\tweak X-offset #2 \<", "1:14" + OnlyDynamics)]
    [TestCase(@"c4-\tweak X-offset #-101 \f",
        "1:14: a dynamic starts at most 100 spaces between staff lines away from its note, as in"
            + @" c4-\tweak X-offset #-2 \mf")]
    [TestCase(@"\override Script.padding = #far c4",
        "1:11: this padding is how far signs such as a fermata or a staccato are from their note,"
            + @" in spaces between staff lines, as in \override Script.padding = #1, and at most"
            + " 100 of them")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
