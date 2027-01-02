using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>How far apart the staves of a group are where its \with says so, and lyrics in the
/// middle between two staves</summary>
[TestFixture]
public class GroupDistanceDrawingTest : DrawingTest
{
    private const string Staff = @"\new Staff { \clef bass d1 } ";
    private const string Two = "<< " + Staff + Staff + ">> ";
    private const string Basic = @"\override StaffGrouper.staff-staff-spacing.basic-distance = #";
    private const string Padding = @"\override StaffGrouper.staff-staff-spacing.padding = #";
    private const string After =
        @"\override StaffGrouper.staffgroup-staff-spacing.basic-distance = #";

    [TestCase(@"\new ChoirStaff " + Two + Staff, "9 10.5")]
    [TestCase(@"\new ChoirStaff \with { " + Basic + "20 } " + Two + Staff, "20 10.5")]
    [TestCase(@"\new ChoirStaff \with { " + After + "20 } " + Two + Staff, "9 20")]
    // The staves are never closer than this, whatever they have around them
    [TestCase(@"\new ChoirStaff \with { " + Basic + "0 } " + Two + Staff, "7 10.5")]
    [TestCase(@"\new ChoirStaff \with { " + After + "0 } " + Two + Staff, "9 8")]
    [TestCase(
        @"\new StaffGroup \with { " + Basic + "20 } << " + Staff + @"\new PianoStaff " + Two + ">>",
        "10.5 20")]
    // The clearance, and twice the 2 from the middle of a staff to its outer line
    [TestCase(@"\new ChoirStaff \with { " + Padding + "9 } " + Two, "13")]
    [TestCase(@"\new ChoirStaff \with { " + Padding + "12 } " + Two, "16")]
    public void StavesAreApart(string staves, string expected)
    {
        Assert.That(DrawScore(new JoinReader(), staves), Does.EndWith("; apart " + expected));
    }
}

/// <summary>The same for lyrics, as few things as possible to draw in one test</summary>
[TestFixture]
public class LyricsPlaceDrawingTest : DrawingTest
{
    // 20 from the middle of one staff to that of the other
    [TestCase("UP", "4.5 under the upper staff")]
    [TestCase("CENTER", "in the middle")]
    [TestCase("DOWN", "5.5 over the lower staff")]
    public void LyricsBetweenTwoStaves(string side, string expected)
    {
        Assert.That(
            DrawScore(
                new BetweenReader(),
                @"\new ChoirStaff \with { \override StaffGrouper.staff-staff-spacing.basic-distance"
                    + @" = #20 } << \new Staff { \clef bass d1 } \new Lyrics \with { \override"
                    + " VerticalAxisGroup.staff-affinity = #" + side + @" } \lyricmode { a1 }"
                    + @" \new Staff { \clef bass d1 } >>"),
            Is.EqualTo(expected));
    }
}

/// <summary>Where the letter a is between two staves with an F clef, in staff spaces from their
/// middle lines</summary>
class BetweenReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        double upper = clefs[0].Y - Drawing.StaffSpace;
        double lower = clefs[1].Y - Drawing.StaffSpace;
        double letter = drawing.Glyphs("letter a")[0].Y;
        double under = Math.Round((upper - letter) / Drawing.StaffSpace * 2) / 2;
        double over = Math.Round((letter - lower) / Drawing.StaffSpace * 2) / 2;
        if (under == over) return "in the middle";
        return under < over
            ? Drawing.Spaces(under * Drawing.StaffSpace) + " under the upper staff"
            : Drawing.Spaces(over * Drawing.StaffSpace) + " over the lower staff";
    }
}
