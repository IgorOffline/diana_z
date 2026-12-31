using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Staves that are only there for a part of the music</summary>
[TestFixture]
public class LunaPassingStaffTest : LunaTranslatorTest
{
    private static readonly Regex startsAt = new Regex(@"starts_at: (None|Some\((\d+)\))");
    private static readonly Regex range = new Regex(
        @"(PianoStaff|StaffGroup) \{ first: (\d), last: (\d)");

    // Where each staff starts, in quarters, from the top down, and which are in a piano or group
    [TestCase(@"\new Staff { c'1 << { d'1 } \new Staff { e'1 } >> }", "all, 4")]
    [TestCase(@"\new Staff { << { d'1 } \new Staff { e'2 } >> }", "all, 0")]
    [TestCase(
        @"\new Staff { \relative { c'4 << { d } \new Staff { e } \new Staff { f } >> } }",
        "all, 1, 1")]
    // Under all others, or over the one that it starts in
    [TestCase(@"\new Staff { << { c'1 } \new Staff { e'1 } >> } \new Staff { c1 }", "all, all, 0")]
    [TestCase(
        @"\new Staff { c1 } \new Staff = ""a"" { c'2 << { c'2 } \new Staff"
            + @" \with { alignAboveContext = ""a"" } { e'2 } >> }",
        "all, 2, all")]
    [TestCase(
        @"\new PianoStaff << \new Staff { << { c'1 } \new Staff { e'1 } >> } \new Staff { c1 } >>",
        "all, all, 0; PianoStaff 0-2")]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff { e'1 } >> } \new StaffGroup << \new Staff { c1 } >>",
        "all, all, 0; StaffGroup 1-1")]
    public void StavesStart(string staves, string expected)
    {
        string rust = Answer("score s << " + staves + " >>");
        List<string> starts = new List<string>();
        foreach (Match match in startsAt.Matches(rust))
        {
            bool isWhole = match.Groups[1].Value == "None";
            starts.Add(isWhole ? "all" : (int.Parse(match.Groups[2].Value) / 20160).ToString());
        }
        string text = string.Join(", ", starts);
        foreach (Match match in range.Matches(rust))
        {
            text += "; " + match.Groups[1].Value + " " + match.Groups[2].Value + "-"
                + match.Groups[3].Value;
        }
        Assert.That(text, Is.EqualTo(expected));
    }

    private const string NotAtBottom =
        @": write this one over the staff that it starts in, as in \new Staff = ""melody"" { <<"
        + @" { c'1 } \new Staff \with { alignAboveContext = ""melody"" } { e'1 } >> }";

    private const string OnlyInAStaff =
        @"a staff can only start right in the music of a \new Staff of the score, or in a \relative"
        + @" or \fixed there, but not inside of anything else, such as a \repeat or a music block";

    [TestCase(
        @"\new Staff { << { c'2 } \new Staff { e'1 } >> }",
        "1:36: this staff lasts longer than the notes before it in the same << >>: fill these up"
            + " with rests, or with s for silence")]
    [TestCase(
        @"\new Staff { \repeat unfold 2 { << { c'1 } \new Staff { e'1 } >> } }",
        "1:55: " + OnlyInAStaff)]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff = ""b"" { e'1 } >> }",
        "1:49: a staff in the middle of the music has no name here: leave this one out")]
    [TestCase(
        @"\new Staff { << { c'1 } \new Dynamics { s1 } >> }",
        @"1:36: only a \new Staff can start in the middle of the music")]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff { \time 4/4 e'1 } >> }",
        @"1:49: a \time is for all staves: leave it out here, as this staff has that of the others")]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff \with { instrumentName = ""b"" } { e'1 } >> }",
        @"1:55: a staff in the middle of the music has only alignAboveContext and \omit or \hide in"
            + @" its \with")]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff \with { alignAboveContext = ""b"" } { e'1 } >> }",
        @"1:75: this must be the name of the staff around it, as in \new Staff = ""b"" { ... }")]
    [TestCase(
        @"\new PianoStaff << \new Staff { << { c'1 } \new Staff { e'1 } >> } >> \new Staff { c1 }",
        "1:55: a staff cannot be under all others from a group that has staves under it"
            + NotAtBottom)]
    [TestCase(
        @"\new Staff { << { c'1 } \new Staff { e'1 } >> }"
            + @" \new Staff { << { c'1 } \new Staff { e'1 } >> }",
        "1:84: only one staff of a score can have others under all staves" + NotAtBottom)]
    public void StavesThatCannotStart(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
