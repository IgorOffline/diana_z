using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Where beams, slurs, the lines of trills and rests are by an \override</summary>
[TestFixture]
public class LunaLinePlaceTest : LunaTranslatorTest
{
    static readonly Regex place = new Regex(
        @"with_(beam_ends|curve_ends|curve_limit|trill_padding|rest_place)\(([^)]*)\)");

    [TestCase(@"\override Beam.positions = #'(2 . -1.5) c8 d e4",
        "beam_ends 200, -150; beam_ends 200, -150", Description = "the first one counts")]
    [TestCase(@"\once \override Beam.positions = #'(2 . 2) c8 d e f g a", "beam_ends 200, 200")]
    [TestCase(@"\override Beam.positions = #'(2 . 2) c8 d \revert Beam.positions e f",
        "beam_ends 200, 200; beam_ends 200, 200")]
    [TestCase(@"\override Slur.positions = #'(4 . .5) c4( d) e\( f\)",
        "curve_ends Omission::Slur, 400, 50")]
    [TestCase(@"\override PhrasingSlur.positions = #'(4 . 3) c4( d) e\( f\)",
        "curve_ends Omission::PhrasingSlur, 400, 300")]
    [TestCase(@"\override Voice.Slur.height-limit = #6 c4( d) e\( f\)",
        "curve_limit Omission::Slur, 600")]
    [TestCase(@"\once \override PhrasingSlur.height-limit = #1.5 c4\( d\) e\( f\)",
        "curve_limit Omission::PhrasingSlur, 150")]
    [TestCase(@"\override TrillSpanner.bound-details.right.padding = #-2"
        + @" c4\startTrillSpan d\stopTrillSpan e", "trill_padding -200")]
    [TestCase(@"\override TrillSpanner.bound-details.right.padding = #2 c4"
        + @" \revert TrillSpanner.bound-details.right.padding c4\startTrillSpan d\stopTrillSpan",
        "")]
    [TestCase(@"\override Rest.staff-position = #-4 c4 r r8 s8 s4 R1",
        "rest_place -4; rest_place -4")]
    [TestCase(@"\override Rest.staff-position = #0 r4 b4\rest", "rest_place 0",
        Description = "the other one is as high as its note")]
    public void PlacesOfLines(string music, string expected)
    {
        string found = "";
        foreach (Match match in place.Matches(TranslateFile("music m { " + music + " }")))
        {
            string one = match.Groups[1].Value + " " + match.Groups[2].Value;
            found += (found == "" ? "" : "; ") + one;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"\override Beam.positions = #2 c8 d",
        "1:11: the positions of a beam or slur are how far its left and its right end are over the"
            + @" middle line, in spaces between staff lines, as in \override Beam.positions ="
            + " #'(3 . 2.5), and at most 1000 of them")]
    [TestCase(@"\override Slur.positions = #'(2 . up) c8( d)",
        "1:11: the positions of a beam or slur are how far its left and its right end are over the"
            + @" middle line, in spaces between staff lines, as in \override Slur.positions ="
            + " #'(3 . 2.5), and at most 1000 of them")]
    [TestCase(@"\override Slur.height-limit = #0 c8( d)",
        "1:11: this is how high a long slur can be, in spaces between staff lines, as in"
            + @" \override Slur.height-limit = #6: more than 0, usually 2, and at most 100")]
    [TestCase(@"\override TrillSpanner.bound-details.right.padding = #-101 c4",
        "1:11: this is how much earlier the line of a trill ends, or later below 0, in spaces"
            + @" between staff lines, as in \override TrillSpanner.bound-details.right.padding ="
            + " #-2, and at most 100 of them")]
    [TestCase(@"\override Rest.staff-position = #0.5 r4",
        "1:11: the staff-position of a rest counts lines and the spaces between them from the"
            + @" middle of the staff up, as in \override Rest.staff-position = #0, and at most 99"
            + " of them")]
    [TestCase(@"\override Beam.positions = #'(2 . 2) \grace { c16 d } e4",
        "1:11: grace notes after this Beam.positions are not supported yet: write"
            + @" \revert Beam.positions before them")]
    [TestCase(@"\tweak Slur.positions #'(2 . 2) r4 c",
        "1:11: the positions of a slur are only supported in front of its first note, as in"
            + @" \once \override Slur.positions = #'(3 . 2.5)")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // In front of a note it is for that note, which is no slur
    [TestCase(@"\tweak Slur.positions #'(2 . 2) c4( d)", "C3 Quarter(, D3 Quarter)")]
    [TestCase(@"\tweak PhrasingSlur.positions #'(2 . 2) <c e>4( d)", "<C3 E3> Quarter(, D3 Quarter)")]
    public void TweakWithoutEffect(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
