using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How far apart the staves of a group are, as in \override
/// StaffGrouper.staff-staff-spacing.padding = #4</summary>
[TestFixture]
public class LunaGroupDistanceTest : LunaTranslatorTest
{
    private const string Inside = @"\override StaffGrouper.staff-staff-spacing.";
    private const string After = @"\override StaffGrouper.staffgroup-staff-spacing.";
    private const string Two = @"<< \new Staff { c'1 } \new Staff { c'1 } >> ";

    // Each staff with the distance under it, from middle to middle, and what has to stay empty
    [TestCase(@"\new PianoStaff " + Two, "")]
    [TestCase(@"\new PianoStaff \with { " + Inside + "basic-distance = #12 } " + Two,
        "0 inside 1200 100, 1 inside 1200 100")]
    [TestCase(@"\new ChoirStaff \with { " + Inside + "padding = #4 } " + Two,
        "0 inside 900 400, 1 inside 900 400")]
    [TestCase(@"\new ChoirStaff \with { " + Inside + "padding = #-.5 } " + Two,
        "0 inside 900 -50, 1 inside 900 -50")]
    [TestCase(
        @"\new ChoirStaff \with { " + Inside + "padding = #4 " + Inside + "basic-distance = #5 } "
            + Two,
        "0 inside 700 400, 1 inside 700 400")]
    [TestCase(@"\new StaffGroup \with { " + After + "minimum-distance = #13.5 } " + Two,
        "0 after 1350 100, 1 after 1350 100")]
    [TestCase(@"\new StaffGroup \with { " + After + "basic-distance = #0 } " + Two,
        "0 after 800 100, 1 after 800 100")]
    // Pages do not have more room between staves to be full
    [TestCase(@"\new StaffGroup \with { " + Inside + "stretchability = #50 } " + Two, "")]
    public void DistancesOfAGroup(string staves, string expected)
    {
        Assert.That(Distances(staves), Is.EqualTo(expected));
    }

    // A group has those of the one around it, except for its own
    [TestCase("", "0 inside 2000 100, 1 inside 2000 100, 2 inside 2000 100")]
    [TestCase(@"\with { " + Inside + "basic-distance = #12 } ",
        "0 inside 2000 100, 1 inside 1200 100, 2 inside 1200 100")]
    [TestCase(@"\with { " + Inside + "padding = #3 } ",
        "0 inside 2000 100, 1 inside 2000 300, 2 inside 2000 300")]
    public void DistancesOfAGroupInsideOfAnother(string inner, string expected)
    {
        Assert.That(
            Distances(
                @"\new StaffGroup \with { " + Inside + @"basic-distance = #20 } << \new Staff {"
                    + @" c'1 } \new PianoStaff " + inner + Two + @">> \new Staff { c'1 }"),
            Is.EqualTo(expected));
    }

    private string Distances(string staves)
    {
        string rust = Answer("score s << " + staves + " >>");
        Assert.That(rust, Does.Contain("staff_distances: "));
        List<string> all = new List<string>();
        foreach (Match one in Regex.Matches(
            rust,
            @"StaffDistance \{ staff: (\d+), is_after_group: (\w+), middles: (\d+), clearance:"
                + @" (-?\d+) \}"))
        {
            string place = one.Groups[2].Value == "true" ? " after " : " inside ";
            all.Add(
                one.Groups[1].Value + place + one.Groups[3].Value + " " + one.Groups[4].Value);
        }
        return string.Join(", ", all);
    }

    [TestCase(Inside + "basic-distance = #-4",
        "1:36: the basic-distance of a group is a number of staff spaces up to 999, as in"
            + @" \override StaffGrouper.staff-staff-spacing.basic-distance = #4")]
    [TestCase(Inside + "padding = #wide",
        "1:36: the padding of a group is a number of staff spaces up to 999, as in"
            + @" \override StaffGrouper.staff-staff-spacing.padding = #4")]
    [TestCase(Inside + "room = #4",
        "1:36: StaffGrouper.staff-staff-spacing.room is not supported: a group has a"
            + " basic-distance, a minimum-distance and a padding in its staff-staff-spacing and its"
            + @" staffgroup-staff-spacing, as in \override"
            + " StaffGrouper.staff-staff-spacing.basic-distance = #12")]
    public void Mistakes(string setting, string expected)
    {
        Assert.That(
            TranslateScore(@"\new PianoStaff \with { " + setting + " } " + Two),
            Is.EqualTo(expected));
    }

    [Test]
    public void OneStaffHasNoSuchDistances()
    {
        Assert.That(
            TranslateScore(@"\new Staff \with { " + Inside + "padding = #4 } { c'1 }"),
            Does.Contain("is not supported: only that of StaffSymbol.line-count is"));
    }
}
