using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Grids that show where the fingers go, over a staff and among words</summary>
[TestFixture]
public class FretDiagramDrawingTest : DrawingTest
{
    private const string Staff = @" \new Staff { c'1 }";

    // Strings from the lowest one at the left; x is for one that is not played
    [TestCase("<c e g c' e'>1", "6 strings 4 frets: 2/1 4/2 5/3 x6 o3 o1")]
    [TestCase("<c-3 e-2 g c'-1 e'>1", "6 strings 4 frets: 2/1-1 4/2-2 5/3-3 x6 o3 o1")]
    // One finger over several strings
    [TestCase(
        "<f,-1 c-3 f-4 a-2 c'-1 f'-1>1",
        "6 strings 4 frets: 1/1-1 2/1-1 3/2-2 4/3-4 5/3-3 6/1-1 barre 6-1/1")]
    // Far from the nut it starts at the lowest fret, whose number is at its right
    [TestCase(@"<c\6 g\5 c'\4>1", "6 strings 4 frets: 4/3 5/3 6/1 x3 x2 x1 8fr")]
    public void GridOfAChord(string chord, string expected)
    {
        Assert.That(
            DrawScore(new FretDiagramReader(), @"\new FretBoards { " + chord + " }" + Staff),
            Is.EqualTo(expected));
    }

    [Test]
    public void GridHasTheStringsOfItsInstrument()
    {
        Assert.That(
            DrawScore(
                new FretDiagramReader(),
                @"\new FretBoards \with { stringTunings = #ukulele-tuning } { <g'\4 c' e' c''>1 }"
                    + Staff),
            Is.EqualTo("4 strings 4 frets: 1/3 o4 o3 o2"));
    }

    // Rests and skips have none
    [Test]
    public void OnlyChordsHaveGrids()
    {
        Assert.That(
            DrawScore(
                new FretDiagramReader(),
                @"\new FretBoards { <e b>4 r s <a e'> } \new Staff { c'4 d' e' f' }"),
            Is.EqualTo(
                "6 strings 4 frets: 4/2 x6 x5 x3 x1 o2, 6 strings 4 frets: 3/2 x6 x5 x4 x2 o1"));
    }

    [TestCase(
        @"\fret-diagram ""6-x;5-3;4-2;3-o;2-1;1-o;""", "6 strings 4 frets: 5/3 4/2 2/1 x6 o3 o1")]
    [TestCase(
        @"\fret-diagram-terse ""x;3;2;o;1;o;""", "6 strings 4 frets: 5/3 4/2 2/1 x6 o3 o1")]
    [TestCase(@"\fret-diagram ""w:4;h:6;4-2;1-6;""", "4 strings 6 frets: 4/2 1/6")]
    [TestCase(
        @"\fret-diagram ""s:1.5;f:1;6-x;5-o;4-2-2;3-2-3;""",
        "6 strings 4 frets: 4/2-2 3/2-3 x6 o5")]
    // Fingers are only shown where they are asked for
    [TestCase(@"\fret-diagram ""4-2-2;""", "6 strings 4 frets: 4/2")]
    [TestCase(
        @"\fret-diagram ""c:6-1-7;6-7;5-9;""", "6 strings 4 frets: 6/1 5/3 barre 6-1/1 7fr")]
    // It has more frets when its dots need them
    [TestCase(@"\fret-diagram-terse ""2;x;x;x;x;8;""",
        "6 strings 7 frets: 6/1 1/7 x5 x4 x3 x2 2fr")]
    public void GridAmongWords(string markup, string expected)
    {
        Assert.That(
            DrawScore(new FretDiagramReader(), @"\new Staff { c'1^\markup " + markup + " }"),
            Is.EqualTo(expected));
    }

    // Next to words and over them, and its signs are drawn whole
    [TestCase(@"{ a \fret-diagram ""6-x;5-3;"" b }", "letter a", "letter X", "letter b")]
    [TestCase(@"\concat { a \fret-diagram ""6-3;1-o;"" b }", "letter a", "letter O", "letter b")]
    public void GridStandsLikeAWord(string markup, params string[] names)
    {
        Assert.That(
            DrawScore(new OrderReader(names), @"\new Staff { c'1^\markup " + markup + " }"),
            Does.StartWith("in order"));
    }

    // It may be over other notes, but not over the next grid
    [TestCase("e'2 e'", "close")]
    [TestCase("e'8 e' e' e' e' e' e' e'", "far apart")]
    public void OnlyGridsMakeRoomForEachOther(string chords, string expected)
    {
        Assert.That(
            DrawScore(
                new HeadRoomReader(),
                @"\new FretBoards { " + chords + @" } \new Staff { c'8 d' e' f' g' a' b' c'' }"),
            Is.EqualTo(expected));
    }

    // The line written first is the upper one
    [Test]
    public void NameIsOverItsGrid()
    {
        Assert.That(
            DrawScore(
                new LineOrderReader.Builder().Upper("letter G").Lower("letter X").Build(),
                @"\chords { g1 } \new FretBoards { e'1 }" + Staff),
            Does.EndWith(" over"));
    }
}

/// <summary>Whether the heads of eighths are as close as they are by themselves</summary>
class HeadRoomReader : IDrawingReader
{
    /// <summary>A grid with six strings is wider than this</summary>
    const double Close = 4 * Drawing.StaffSpace;

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        if (heads.Count != 8) return heads.Count + " heads";
        for (int i = 1; i < heads.Count; i++)
        {
            if (Math.Abs(heads[i].X - heads[i - 1].X) > Close) return "far apart";
        }
        return "close";
    }
}
