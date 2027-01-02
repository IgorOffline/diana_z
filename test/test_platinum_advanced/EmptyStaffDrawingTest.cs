using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Brackets inside brackets, dynamics between two staves, and empty staves that are left
/// out</summary>
[TestFixture]
public class EmptyStaffDrawingTest : DrawingTest
{
    private const string Staff = @"\new Staff { c'1 } ";
    private const string LeavesOut = @"\with { \RemoveEmptyStaves } ";
    private const string LeavesOutAll = @"\with { \RemoveAllEmptyStaves } ";

    [TestCase(
        @"\new StaffGroup << " + Staff + @"\new StaffGroup << " + Staff + Staff + ">> >>",
        "23.5 at -1.25, 13 at -2.5")]
    [TestCase(
        @"\new ChoirStaff << \new StaffGroup << " + Staff + Staff + ">> " + Staff + ">>",
        "23.5 at -1.25, 13 at -2.5")]
    [TestCase(
        @"\new StaffGroup << \new StaffGroup << " + Staff + Staff + @">> \new ChoirStaff << "
            + Staff + Staff + ">> >>",
        "32.5 at -1.25, 13 at -2.5, 13 at -2.5")]
    // One staff has no bracket, and leaves no room for one
    [TestCase(
        @"\new StaffGroup << \new StaffGroup << " + Staff + ">> " + Staff + ">>",
        "14.5 at -1.25")]
    [TestCase(
        @"\new StaffGroup << \new StaffGroup << \new StaffGroup << " + Staff + Staff
            + ">> >> >>",
        "13 at -1.25, 13 at -2.5, 13 at -3.75")]
    public void BracketsInsideBrackets(string staves, string expected)
    {
        Assert.That(DrawScore(new NestedBracketReader(), staves), Is.EqualTo(expected));
    }

    // All are at one height, and move the staves apart where there is no room for them
    [TestCase(@"c''1 d''", @"s1\p s1\mf", "c1 d", "p in the middle, mf in the middle, 9 apart")]
    [TestCase("c''1 d''", @"s1\p s1\mf", "a1 d", "p in the middle, mf in the middle, 9 apart")]
    public void DynamicsAreBetweenTwoStaves(
        string upper, string dynamics, string lower, string expected)
    {
        Assert.That(
            DrawScore(
                new RowReader(),
                @"\new PianoStaff << \new Staff { " + upper + @" } \new Dynamics { " + dynamics
                    + @" } \new Staff { \clef bass " + lower + " } >>"),
            Is.EqualTo(expected));
    }

    [TestCase(@"\new Dynamics { s1\p } \new Staff { c'1 }", "over")]
    [TestCase(@"\new Staff { c'1 } \new Dynamics { s1\p }", "under")]
    public void DynamicsAreOverOrUnderTheOnlyStaff(string staves, string expected)
    {
        Assert.That(
            DrawScore(new HeightReader.Builder()
                .Name("p")
                .Other("G clef")
                .Build(), staves), Is.EqualTo(expected));
    }

    // The clefs from top to bottom: a treble, an alto and a bass staff over two lines
    [TestCase("", "", "R1", "G C F G C F", Description = "no rule")]
    [TestCase(LeavesOut, "", "R1", "G C F G F", Description = "only a rest")]
    [TestCase(LeavesOut, "", "r1", "G C F G F", Description = "a small rest")]
    [TestCase(LeavesOut, "", "s1", "G C F G F", Description = "a skip")]
    [TestCase(LeavesOut, "", @"r1\fermata", "G C F G F", Description = "a fermata")]
    [TestCase(LeavesOut, "", @"r1\p", "G C F G C F", Description = "a dynamic")]
    [TestCase(LeavesOut, "", "c'1", "G C F G C F", Description = "a note")]
    // The first line has every staff, unless the rule says something else
    [TestCase(LeavesOut, @"R1 \break", "c'1", "G C F G C F", Description = "empty at the start")]
    [TestCase(LeavesOutAll, @"R1 \break", "c'1", "G F G C F", Description = "left out there too")]
    public void EmptyStavesAreLeftOut(string rule, string first, string second, string expected)
    {
        if (first == "") first = @"c'1 \break";
        Assert.That(
            DrawScore(
                new ClefsReader(),
                @"\new Staff { c'1 c' } \new Staff " + rule + @"{ \clef alto " + first + " "
                    + second + @" } \new Staff { \clef bass c1 c }"),
            Is.EqualTo(expected));
    }

    private const string Keep = @"\set Staff.keepAliveInterfaces = #'(rhythmic-grob-interface";

    // From there on rests keep the staff, in whichever voice that is written
    [TestCase(Keep + ") r1", "G C F G C F")]
    [TestCase(Keep + ") R1", "G C F G F")]
    [TestCase(Keep + " multi-measure-rest-interface) R1", "G C F G C F")]
    [TestCase(Keep + " multi-measure-rest-interface) s1", "G C F G F")]
    [TestCase(Keep + @") \unset Staff.keepAliveInterfaces r1", "G C F G F")]
    [TestCase(@"<< r1 \\ { " + Keep + ") s1 } >>", "G C F G C F")]
    public void RestsMayKeepAStaff(string second, string expected)
    {
        Assert.That(
            DrawScore(
                new ClefsReader(),
                @"\new Staff { c'1 \break c' } \new Staff " + LeavesOut
                    + @"{ \clef alto c'1 \break " + second + @" } \new Staff { \clef bass c1 c }"),
            Is.EqualTo(expected));
    }

    // Those of a piano go together, and those of a grand staff one by one
    [TestCase("PianoStaff", "c1", "G C F G C F")]
    [TestCase("PianoStaff", "R1", "G C F G")]
    [TestCase("GrandStaff", "c1", "G C F G F")]
    [TestCase("GrandStaff", "R1", "G C F G")]
    public void StavesOfAPianoAreLeftOutTogether(string kind, string last, string expected)
    {
        Assert.That(
            DrawScore(
                new ClefsReader(),
                @"\new Staff { c'1 \break c' } \new " + kind + " " + LeavesOut
                    + @"<< \new Staff { \clef alto c'1 R1 } \new Staff { \clef bass c1 " + last
                    + " } >>"),
            Is.EqualTo(expected));
    }

    [Test]
    public void DynamicsKeepAPiano()
    {
        Assert.That(
            DrawScore(
                new ClefsReader(),
                @"\new Staff { c'1 \break c' } \new PianoStaff " + LeavesOut
                    + @"<< \new Staff { \clef alto c'1 R1 } \new Dynamics { s1 s1\p } \new Staff {"
                    + @" \clef bass c1 R1 } >>"),
            Is.EqualTo("G C F G C F"));
    }

    [Test]
    public void ABracketGoesAroundTheStavesThatAreLeft()
    {
        Assert.That(
            DrawScore(
                new NestedBracketReader(),
                @"\new StaffGroup " + LeavesOut + @"<< \new Staff { c'1 \break c' } \new Staff {"
                    + @" c'1 R1 } \new Staff { c'1 c' } >>"),
            Is.EqualTo("22 at -1.25, 13 at -1.25"));
    }

    [TestCase("", "0, 4, 8, 12, 16, 20, 24, 28, 32, 36, 40, 44")]
    [TestCase(LeavesOut, "0, 4, 16, 28, 40")]
    public void PagesHaveRoomForMoreLinesWithoutEmptyStaves(string rule, string expected)
    {
        string staves = @"\new Staff { \repeat unfold 11 { c'1 \break } c'1 } ";
        for (int i = 0; i < 4; i++) staves += @"\new Staff " + rule + "{ R1*12 } ";
        Assert.That(PageStarts(staves), Is.EqualTo(expected));
    }
}

/// <summary>How long each bracket is and where it is, in staff spaces, from top to bottom and from
/// the staves outward</summary>
class NestedBracketReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> brackets = new List<string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            if (drawing.Barlines[i] >= 0) continue;
            // Without the 0.2 staff spaces that it goes over and under the staves
            double height = drawing.BarlineHeights[i] / Drawing.StaffSpace - 0.4;
            double place = drawing.Barlines[i] / Drawing.StaffSpace;
            brackets.Add(Math.Round(height * 2) / 2 + " at " + Math.Round(place, 2));
        }
        return string.Join(", ", brackets);
    }
}

/// <summary>Where the dynamics are between a staff with a G clef and one with an F clef, and how
/// far those are apart in staff spaces</summary>
class RowReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        // The middle lines, one over the G clef and one under the F clef
        double upper = drawing.Glyphs("G clef")[0].Y + Drawing.StaffSpace;
        double lower = drawing.Glyphs("F clef")[0].Y - Drawing.StaffSpace;
        double middle = (upper + lower) / 2;
        List<string> parts = new List<string>();
        foreach (string name in new[] { "p", "mf" })
        {
            // The letters go up from their baseline, by about a staff space
            double off = drawing.Glyphs(name)[0].Y + Drawing.StaffSpace / 2 - middle;
            bool isMiddle = Math.Abs(off) < Drawing.StaffSpace / 2;
            parts.Add(name + (isMiddle ? " in the middle" : " " + Drawing.Spaces(off) + " off"));
        }
        parts.Add(Math.Round((upper - lower) / Drawing.StaffSpace) + " apart");
        return string.Join(", ", parts);
    }
}

/// <summary>The clefs at the start of each line, from top to bottom</summary>
class ClefsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> clefs = new SortedDictionary<double, string>();
        foreach (string name in new[] { "G clef", "C clef", "F clef" })
        {
            foreach (Glyph clef in drawing.Glyphs(name)) clefs[-clef.Y] = name.Substring(0, 1);
        }
        return string.Join(" ", clefs.Values);
    }
}
