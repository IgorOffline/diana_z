using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Staves in the middle of the music that are smaller than the others</summary>
[TestFixture]
public class SmallStaffDrawingTest : DrawingTest
{
    private const string Small =
        @"\with { fontSize = #-4 \override StaffSymbol.staff-space = #(magstep -4) } ";

    private const string Ossia = @"\with { firstClef = ##f fontSize = #-4"
        + @" \override StaffSymbol.staff-space = #(magstep -4) } ";

    [TestCase("g'4 a'", "2 head at 63%, 2 stem")]
    [TestCase("g'4. f''8", "2 head at 63%, 1 dot at 63%, 1 eighth flag down at 63%, 2 stem")]
    [TestCase("e''8 f'' g''16 a'' g'' f''", "6 head at 63%, 6 stem, 3 beam")]
    [TestCase("g'2", "1 half head at 63%, 1 stem")]
    [TestCase(
        @"r4 fis'-.\p",
        "1 head at 63%, 1 sharp at 63%, 1 quarter rest at 63%, 1 p at 63%,"
            + " 1 staccato below at 63%, 1 stem")]
    [TestCase(@"\tuplet 3/2 { g'4 g' g' }", "3 head at 63%, 1 triplet at 28%, 5 stem")]
    [TestCase("<g' b'>4~ <g' b'>", "4 head at 63%, 2 stem, 2 tie")]
    public void AllOnASmallStaffIsSmall(string notes, string expected)
    {
        string staff = @"\new Staff { \clef treble s1 << { s2 } \new Staff " + Small + "{ " + notes
            + " } >> s2 }";
        Assert.That(DrawScore(new LookReader(), staff), Is.EqualTo(expected));
    }

    // A usual staff beside it stays as it is, and the notes of a small one are on its own lines
    [TestCase(Small, "0.63: 0 1 2 4; 1: ")]
    [TestCase("", "1: 0 1 2 4; 1: ")]
    public void LinesAreCloserTogether(string settings, string expected)
    {
        string staff = @"\new Staff { \clef treble s1 << { s1 } \new Staff " + settings
            + "{ e'4 g' b' f'' } >> }";
        Assert.That(DrawScore(new LineDistanceReader(), staff), Is.EqualTo(expected));
    }

    // Inside a line there is no first clef, but a line that starts with the staff has one
    [TestCase(
        @"s1 << { s1 } \new Staff ",
        "G clef 100, sharp 63, sharp 63, common time 100, common time 63")]
    [TestCase(
        @"s1 \break << { s1 } \new Staff ",
        "G clef 100, G clef 100, G clef 63, sharp 63, sharp 63, common time 100,"
            + " common time 63")]
    [TestCase(
        @"<< { s1 } \new Staff ",
        "G clef 100, sharp 63, sharp 63, common time 100, common time 63")]
    public void FirstClefIsOnlyAtTheStartOfALine(string music, string expected)
    {
        string staff = @"\new Staff { \clef treble " + music + Ossia
            + @"{ \key d \major e'1 } >> s1 }";
        Assert.That(DrawScore(new SignSizeReader(), staff), Is.EqualTo(expected));
    }
}

/// <summary>For each staff from the lowest one up, how far apart its lines are in staff spaces, and
/// how high each note is over its lowest line, counted in its own spaces</summary>
class LineDistanceReader : IDrawingReader
{
    static readonly Regex box = new Regex(
        @"<rect x=""([-\d.]+)"" y=""([-\d.]+)"" width=""([-\d.]+)"" height=""([-\d.]+)""");

    public string Read(Drawing drawing)
    {
        // The middle of each staff line
        SortedSet<double> lines = new SortedSet<double>();
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double height = Drawing.Number(match, 4);
            bool isLine = height < Drawing.StaffSpace / 5;
            if (isLine && Drawing.Number(match, 3) > 2 * Drawing.StaffSpace)
            {
                lines.Add(Math.Round(Drawing.Number(match, 2) + height / 2, 1));
            }
        }
        List<Glyph> notes = new List<Glyph>(drawing.Glyphs("head"));
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        List<double> all = new List<double>(lines);
        List<string> staves = new List<string>();
        for (int i = 0; i + 4 < all.Count; i += 5)
        {
            double space = (all[i + 4] - all[i]) / 4;
            List<string> heights = new List<string>();
            foreach (Glyph note in notes)
            {
                double height = (note.Y - all[i]) / space;
                if (height > -2 && height < 6) heights.Add(Rounded(height));
            }
            staves.Add(Rounded(space / Drawing.StaffSpace) + ": " + string.Join(" ", heights));
        }
        return string.Join("; ", staves);
    }

    static string Rounded(double number)
    {
        return Math.Round(number, 2).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>How large the clefs and the signs of keys are, in percent</summary>
class SignSizeReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> signs = new List<string>();
        foreach (string name in new[] { "G clef", "small G clef", "sharp", "common time" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                signs.Add(name + " " + Math.Round(100 * glyph.Scale));
            }
        }
        return string.Join(", ", signs);
    }
}
