using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Signs that are moved away from their places, rehearsal marks beside their barlines,
/// and the lines after words</summary>
[TestFixture]
public class SignLookDrawingTest : DrawingTest
{
    const string Words =
        @"c4\tweak bound-details.left.text ""a"" \startTextSpan d e f\stopTextSpan";

    [TestCase(@"\override TextScript.extra-offset = #'(1 . -0.5) d1^""ab""", "1 -0.5: 2 letter")]
    [TestCase(@"\override DynamicText.extra-offset = #'(0 . -2) d2\p d\f", "0 -2: 1 p, 1 f")]
    [TestCase(@"\override Script.extra-offset = #'(0 . 1) d2-. d", "0 1: 1 staccato above")]
    [TestCase(@"\override Hairpin.extra-offset = #'(0 . 1) d2\< d\!", "0 1: 1 line")]
    [TestCase(@"\override Hairpin.extra-offset = #'(0 . 1) d2\cresc d\!", "")]
    [TestCase(@"\override Rest.extra-offset = #'(1 . 2) r4. d8 r2",
        "1 2: 1 quarter rest, 1 half rest", Description = "without the dot")]
    [TestCase(@"\override Dots.extra-offset = #'(1 . 0) d4. d8 r2", "1 0: 1 dot")]
    [TestCase(@"\override Accidental.extra-offset = #'(-1 . 0) cis4 d r2", "-1 0: 1 sharp")]
    [TestCase(
        @"\override TupletNumber.extra-offset = #'(0 . 1) \tuplet 3/2 { d8 e f } r4 r2",
        "0 1: 1 triplet")]
    [TestCase(@"\override Slur.extra-offset = #'(0 . 1) d2( d)", "0 1: 1 line")]
    [TestCase(@"\override Tie.extra-offset = #'(0 . 1) d2~ d", "0 1: 1 line")]
    [TestCase(@"\once \override TextScript.extra-offset = #'(1 . 0) d2^""a"" d^""b""",
        "1 0: 1 letter")]
    [TestCase(
        @"\override Score.RehearsalMark.extra-offset = #'(2 . 1) d2 \mark ""a"" d",
        "2 1: 1 letter")]
    [TestCase(
        @"\override Slur.color = ""red"" \override Slur.extra-offset = #'(0 . 1) d2( d)",
        "0 1: 1 line")]
    public void SignsAwayFromTheirPlaces(string notes, string expected)
    {
        Assert.That(Draw(new MovedReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two positions are a staff space; the usual place is that of a 0
    [TestCase(0, 0)]
    [TestCase(4, 2)]
    [TestCase(-3, -1.5)]
    public void RestForABarAtItsOwnPlace(int place, double spaces)
    {
        Assert.That(
            Draw(new RestHeightReader(), CMajor, "4/4",
                "R1 \\override MultiMeasureRest.staff-position = #" + place + " R1"),
            Is.EqualTo(spaces.ToString(CultureInfo.InvariantCulture) + " higher"));
    }

    [TestCase("UP", "over")]
    [TestCase("DOWN", "under")]
    public void MarkOverOrUnderTheStaves(string side, string expected)
    {
        Assert.That(
            DrawScore(
                new HeightReader.Builder().Name("letter a").Other("letter b").Build(),
                @"\new Staff { c'1 \once \override Score.RehearsalMark.direction = #" + side
                    + @" \mark ""a"" d'1 } \addlyrics { b }"),
            Is.EqualTo(expected));
    }

    // Words are that far from the staff, but still beyond a high note, where 1 makes no difference
    [TestCase(@"\override TextScript.padding = #2 d2^""a"" r \override TextScript.padding = #5"
        + @" d2^""b"" r", "3 up, 1 as large")]
    [TestCase(@"\override TextScript.padding = #2 d2_""a"" r \override TextScript.padding = #5"
        + @" d2_""b"" r", "-3 up, 1 as large")]
    [TestCase(@"a'2^""a"" r \once \override TextScript.padding = #1 a'2^""b"" r",
        "0 up, 1 as large")]
    public void RoomBetweenWordsAndTheStaff(string notes, string expected)
    {
        Assert.That(Draw(new RaisedWordReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // As many times 3.5 staff spaces, here with the 3.5 inside of the chord, but they reach the
    // middle line, and no beam touches a head
    [TestCase(@"\override Stem.length-fraction = #0.4 \stemUp <c g c'>4 r2.", "4.9 spaces")]
    [TestCase(@"\override Stem.length-fraction = #2 \stemUp <c g c'>4 r2.", "10.5 spaces")]
    [TestCase(@"\override Stem.length-fraction = #0.4 \stemUp <g,, b,,>4 r2.", "5.33 spaces")]
    [TestCase(@"\override Stem.length-fraction = #0.4 \stemUp <c g c'>16[ <c g c'>] r8 r2.",
        "5.55 spaces")]
    [TestCase(@"\override Stem.length-fraction = #1.2 \stemUp <c g c'>8[ <c g c'>] r2.",
        "7.7 spaces")]
    public void LongerAndShorterStems(string notes, string expected)
    {
        Assert.That(Draw(new LongestStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // At least that long, and its notes share the room that this takes
    [TestCase(@"\override Hairpin.minimum-length = #20 d'4\< d' d'\! d'", "long, even")]
    [TestCase(@"\override Staff.Hairpin.minimum-length = #20 d'4\< d' d'\! d'", "long, even")]
    [TestCase(@"\override Hairpin.minimum-length = #1 d'4\< d' d'\! d'", "short")]
    [TestCase(@"d'4\< d' d'\! d'", "short")]
    public void LongerHairpins(string notes, string expected)
    {
        Assert.That(Draw(new HairpinLengthReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two spaces farther from the staff or its notes, on both sides of it
    [TestCase(@"\override DynamicLineSpanner.padding = #2 d4\< d\! r2"
        + @" \override DynamicLineSpanner.padding = #4 d4\< d\! r2", "-2")]
    [TestCase(@"\dynamicUp \override DynamicLineSpanner.padding = #2 d4\< d\! r2"
        + @" \override DynamicLineSpanner.padding = #4 d4\< d\! r2", "2")]
    [TestCase(@"\override DynamicLineSpanner.padding = #2 a4\< a\! r2"
        + @" \override DynamicLineSpanner.padding = #4 a4\< a\! r2", "-2")]
    public void RoomBetweenHairpinsAndTheStaff(string notes, string expected)
    {
        Assert.That(Draw(new RaisedHairpinReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // In the middle of its barline, or from there on, or up to there
    [TestCase("", "middle")]
    [TestCase(@"\once \override Score.RehearsalMark.self-alignment-X = #CENTER ", "middle")]
    [TestCase(@"\once \override Score.RehearsalMark.self-alignment-X = #LEFT ", "from")]
    [TestCase(@"\once \override Score.RehearsalMark.self-alignment-X = #RIGHT ", "to")]
    public void MarksBesideTheirBarlines(string change, string expected)
    {
        string notes = "r1 " + change + @"\mark ""aaaa"" r1";
        Assert.That(Draw(new MarkSideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // At the start of a line a mark starts after the clef, and after the key if there is one; the
    // time signature comes later
    [TestCase(CMajor, "F clef", "farther right")]
    [TestCase(CMajor, "common time", "farther left")]
    [TestCase(@"d \major", "sharp", "farther right")]
    [TestCase(@"d \major", "common time", "farther left")]
    public void MarksAtTheStartOfALine(string key, string other, string expected)
    {
        LeftReader reader = new LeftReader.Builder().Name("letter a").Other(other).Build();
        Assert.That(Draw(reader, key, "4/4", @"\mark ""a"" r1"), Is.EqualTo(expected));
    }

    // Three marks, one between two lines
    [TestCase("", "1, 3")]
    [TestCase(Visibility + "#end-of-line-invisible ", "1, 3")]
    [TestCase(Visibility + "#begin-of-line-invisible ", "2, 2")]
    [TestCase(Visibility + "#all-visible ", "2, 3")]
    public void MarksBetweenLines(string change, string expected)
    {
        string notes = change
            + @"\mark ""a"" r1 \break \mark ""a"" r1 \mark ""a"" r1 \mark ""a""";
        Assert.That(Draw(new MarkLineReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    const string Visibility = @"\override Score.RehearsalMark.break-visibility = ";

    // By the start of a new time signature; without one, in the middle of the barline
    [TestCase("", @"\time 3/4 ", "to")]
    [TestCase(@"\override Score.RehearsalMark.self-alignment-X = #LEFT ", @"\time 3/4 ", "from")]
    [TestCase(
        @"\override Score.RehearsalMark.self-alignment-X = #CENTER ", @"\time 3/4 ", "middle")]
    public void MarksAtTimeSignatures(string change, string time, string expected)
    {
        string notes = @"\override Score.RehearsalMark.break-align-symbols = #'(time-signature) "
            + change + "r1 " + time + @"\mark ""aaaa"" r2.";
        Assert.That(Draw(new TimeMarkReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void MarkWithoutATimeSignature()
    {
        string notes = @"\override Score.RehearsalMark.break-align-symbols = #'(time-signature)"
            + @" r1 \mark ""aaaa"" r1";
        Assert.That(Draw(new MarkSideReader(), CMajor, "4/4", notes), Is.EqualTo("middle"));
    }

    [TestCase("", "at a barline")]
    [TestCase(@"\override Hairpin.to-barline = ##t ", "at a barline")]
    [TestCase(@"\override Hairpin.to-barline = ##f ", "at a note")]
    public void EndsOfHairpins(string change, string expected)
    {
        string notes = change + @"d1\< d\!";
        Assert.That(Draw(new HairpinEndReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(Words, "dashes")]
    [TestCase(@"\override TextSpanner.style = #'line " + Words, "line")]
    [TestCase(@"\override TextSpanner.style = #'none " + Words, "nothing")]
    [TestCase(@"d1\cresc d1 d\!", "dashes")]
    [TestCase(@"\override DynamicTextSpanner.style = #'line d1\cresc d1 d\!", "line")]
    [TestCase(@"\override DynamicTextSpanner.style = #'none d1\cresc d1 d\!", "nothing")]
    public void LinesAfterWords(string notes, string expected)
    {
        Assert.That(Draw(new LineLookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

/// <summary>How many letters a are over the first line, and how many over the second one</summary>
class MarkLineReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int first = 0;
        List<Glyph> letters = drawing.Glyphs("letter a");
        double middle = (drawing.Glyphs("F clef")[0].Y + drawing.Glyphs("F clef")[1].Y) / 2;
        foreach (Glyph letter in letters)
        {
            if (letter.Y > middle) first++;
        }
        return first + ", " + (letters.Count - first);
    }
}

/// <summary>Whether the four letters a are around the first barline, or start or end there
/// </summary>
class MarkSideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double barline = drawing.Barlines[0];
        int before = 0;
        foreach (Glyph letter in drawing.Glyphs("letter a"))
        {
            if (letter.X < barline - 1) before++;
        }
        if (before == 0) return "from";
        return before == 4 ? "to" : before == 2 ? "middle" : before + " before";
    }
}

/// <summary>The same for the last time signature instead of the barline</summary>
class TimeMarkReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double time = drawing.Glyphs("time 3")[0].X;
        int before = 0;
        foreach (Glyph letter in drawing.Glyphs("letter a"))
        {
            if (letter.X < time - 1) before++;
        }
        if (before == 0) return "from";
        return before == 4 ? "to" : before == 2 ? "middle" : before + " before";
    }
}

/// <summary>What is after the words: the dashes and the line are both 0.11 staff spaces thick
/// </summary>
class LineLookReader : IDrawingReader
{
    static readonly Regex line =
        new Regex(@"<rect x=""\S+"" y=""\S+"" width=""(\S+)"" height=""27\.\d*""/>");

    public string Read(Drawing drawing)
    {
        List<double> widths = new List<double>();
        foreach (Match match in line.Matches(drawing.Svg))
        {
            widths.Add(Drawing.Number(match, 1));
        }
        if (widths.Count == 0) return "nothing";
        bool isDash = Math.Abs(widths[0] - Drawing.DashLength) < 1;
        return isDash ? "dashes" : widths.Count == 1 ? "line" : widths.Count + " lines";
    }
}

/// <summary>Whether the notes where the first hairpin starts and ends, the first and the third, are
/// some 20 staff spaces apart, and then whether the second one is halfway between them</summary>
class HairpinLengthReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("quarter stem down");
        double length = (heads[2].X - heads[0].X) / Drawing.StaffSpace;
        double half = (heads[1].X - heads[0].X) / Drawing.StaffSpace;
        if (length < 12) return "short";
        string size = Math.Abs(length - 20) < 2 ? "long" : "in between";
        return size + ", " + (Math.Abs(half - length / 2) < 0.1 ? "even" : "uneven");
    }
}

/// <summary>How much higher the second hairpin is than the first, in staff spaces</summary>
class RaisedHairpinReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double up = drawing.Hairpins[1].Y - drawing.Hairpins[0].Y;
        return Math.Round(up / Drawing.StaffSpace, 2).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>How much higher the second whole rest is than the first one, in staff spaces</summary>
class RestHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> rests = drawing.Glyphs("whole rest");
        double spaces = Math.Round((rests[1].Y - rests[0].Y) / Drawing.StaffSpace, 2);
        return spaces.ToString(CultureInfo.InvariantCulture) + " higher";
    }
}
