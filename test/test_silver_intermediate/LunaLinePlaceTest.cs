using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Where beams, slurs, the lines of trills and rests are by an \override</summary>
[TestFixture]
public class LunaLinePlaceTest : LunaTranslatorTest
{
    static readonly Regex place = new Regex(
        @"with_(beam_ends|beam_gap|beam_gap_count|tuplet_number_place|curve_ends|curve_limit"
            + @"|trill_padding|rest_place)\(([^)]*)\)");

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
    // The beam belongs to the note that it starts at, so a \tweak counts there, but not for one
    // with a [ of its own, for that of a tremolo or in front of a tuplet
    [TestCase(@"\tweak Beam.positions #'(1 . .5) c8( d e4)", "beam_ends 100, 50")]
    [TestCase(@"\tweak Beam.positions #'(1 . 0.5) <c e>8 d e4", "beam_ends 100, 50")]
    [TestCase(@"\tweak Beam.positions #'(1 . 0.5) c8[ d] e4", "")]
    [TestCase(@"c8-\tweak Beam.positions #'(1 . 0.5) [ d] e4", "beam_ends 100, 50")]
    [TestCase(@"c8-\tweak positions #'(1 . 0.5) [ d] e4", "beam_ends 100, 50")]
    [TestCase(@"\tweak Beam.positions #'(1 . 0.5) c4 d8 e", "")]
    [TestCase(@"\tweak Beam.positions #'(1 . 0.5) \tuplet 3/2 { c8 d e }", "")]
    [TestCase(@"\tuplet 3/2 { \tweak Beam.positions #'(1 . 0.5) c8 d e }", "beam_ends 100, 50")]
    [TestCase(@"\tweak Beam.positions #'(1 . 1) \repeat tremolo 4 { c16 e }", "")]
    [TestCase(@"\tweak Beam.positions #'(1 . 1) \tweak color ""red"" c8 d",
        "beam_ends 100, 100")]
    [TestCase(@"\override Beam.positions = #'(2 . 2) \tweak Beam.positions #'(1 . 1) c8 d",
        "beam_ends 100, 100; beam_ends 200, 200")]
    [TestCase(@"\tweak TupletNumber.Y-offset #3.75 \tuplet 3/2 { c8 d e }",
        "tuplet_number_place 375")]
    [TestCase(@"\tweak Beam.positions #'(2 . 1) \tweak TupletNumber.Y-offset -2"
        + @" \times 2/3 { c8[ d e] }", "tuplet_number_place -200")]
    [TestCase(@"\once \override TupletNumber.Y-offset = #3 c4 \tuplet 3/2 { c8 d e }", "")]
    [TestCase(@"\once \override Beam.gap-count = #2 \once \override Beam.gap = #1.5"
        + @" \repeat tremolo 4 { c16 e } d2", "beam_gap 150; beam_gap_count 2")]
    [TestCase(@"\override Beam.gap = #1 c8 d \override Beam.gap-count = #1 c4", "")]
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

    const string InFront = "in front of a note or a tuplet there are only"
        + @" \tweak Beam.positions, for the beam that starts there, and"
        + @" \tweak TupletNumber.Y-offset, as in \tweak"
        + @" TupletNumber.Y-offset #3.75 \tuplet 3/2 { c''8 d'' e'' }; a \tweak of a sign is right"
        + @" in front of it: a \tweak in front of a sign is for its extra-offset, for the padding of"
        + " words, fingers or signs such as a fermata, for the font-size of a finger, or for the"
        + " self-alignment-X of a dynamic, as in c4-\\tweak padding #2 ^\"a\"";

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
    [TestCase(@"\tweak TupletNumber.Y-offset #3 c4", "1:11: " + InFront)]
    [TestCase(@"\tweak Y-offset #3 \tuplet 3/2 { c8 d e }", "1:11: " + InFront)]
    [TestCase(@"\tweak positions #'(1 . 1) c8 d", "1:11: " + InFront)]
    [TestCase(@"<c' \tweak Beam.positions #'(1 . 1) e'>8 d",
        "1:15: this is not supported inside of a chord: write it in front of the <, as in"
            + @" \tweak Beam.positions #'(1 . 0.5) <c' e'>8 d'")]
    [TestCase(@"\tweak TupletNumber.Y-offset #3 \tuplet 3/2 4 { c8 d e c d e }",
        "1:11: this is not supported for a tuplet with a length after its fraction, which is"
            + @" several of them: write an \override TupletNumber.Y-offset before it, and a"
            + @" \revert TupletNumber.Y-offset after it")]
    [TestCase(@"\tweak TupletNumber.Y-offset #3 \tuplet 3/2 { \tuplet 3/2 { c8 d e } c4 d }",
        "1:11: this is not supported for a tuplet inside or around another one: write \\once"
            + @" \override TupletNumber.Y-offset = #3, which is for the numbers of all that start"
            + " there")]
    [TestCase(@"\override TupletNumber.Y-offset = #101 c4",
        "1:11: this is how far the middle of the number of a tuplet is over the middle line, in"
            + @" spaces between staff lines, as in \override TupletNumber.Y-offset = #3.75, and at"
            + " most 100 of them")]
    [TestCase(@"\override Beam.gap = #wide c4",
        "1:11: this is how far the beams of a tremolo that do not touch the stems are from them, in"
            + @" spaces between staff lines, as in \override Beam.gap = #1, and at most 100 of"
            + " them")]
    [TestCase(@"\override Beam.gap-count = #2.5 c4",
        "1:11: this is how many beams of a tremolo do not touch the stems, from 0 to 9, as in"
            + @" \override Beam.gap-count = #2")]
    [TestCase(@"\override Beam.gap-count = #2 c8 d",
        "1:11: only the beams of a \\repeat tremolo can stay away from their stems: write this"
            + @" right in front of one, as in \once \override Beam.gap-count = #2"
            + @" \repeat tremolo 8 { c'32 e' }")]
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

    [Test]
    public void TweakInAVariable()
    {
        string rust = TranslateFile(
            "x = { \\tweak Beam.positions #'(1 . 1) c'8 d'"
                + " \\tweak Beam.positions #'(2 . 1) c'8[ d'] }\n"
                + @"score s << \new Staff { \x } >>");
        Assert.That(Regex.Count(rust, @"\.with_beam_ends\("), Is.EqualTo(1), rust);
    }
}
