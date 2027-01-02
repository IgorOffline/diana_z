using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>The dashes, places and words of a \startTextSpan that are not as usual</summary>
[TestFixture]
public class TextLineDrawingTest : DrawingTest
{
    private const string Set = @"\override TextSpanner.";

    private string Lines(string setting, string staves = "")
    {
        string staff = @"\new Staff { \clef treble " + setting
            + @" d'4\startTextSpan d' d' d' d'\stopTextSpan d'2. } " + staves;
        return DrawScore(new TextLineReader(), staff);
    }

    // The last dash ends the line, before the middle of the last note
    [TestCase("")]
    [TestCase(Set + "dash-period = #1")]
    [TestCase(Set + "dash-fraction = #0.5")]
    [TestCase(Set + "dash-period = #2 " + Set + "dash-fraction = #0.75")]
    public void DashesEndTheLine(string setting)
    {
        Assert.That(Lines(setting), Does.EndWith("from 0.25 to 0.35, 2.8 up"));
    }

    [TestCase("", "0.2")]
    [TestCase(Set + "dash-fraction = #0.5", "0.5")]
    [TestCase(Set + "dash-period = #1 " + Set + "dash-fraction = #0.4", "0.4")]
    public void HowMuchIsDashes(string setting, string expected)
    {
        Assert.That(Lines(setting), Does.StartWith(expected + " of "));
    }

    [TestCase(Set + "bound-details.left.padding = #1", "from 1 to 0.35")]
    [TestCase(Set + "bound-details.right.padding = #-1", "from 0.25 to 1.6")]
    [TestCase(Set + "staff-padding = #3", "5 up")]
    [TestCase(Set + "direction = #DOWN", "-3.8 up")]
    public void PlacesOfLines(string setting, string expected)
    {
        Assert.That(Lines(setting), Does.Contain(expected));
    }

    [TestCase(Set + "dash-period = #0")]
    [TestCase(Set + "style = #'none")]
    public void NoLineAndNoWords(string setting)
    {
        Assert.That(Lines(setting), Is.EqualTo("nothing"));
    }

    [Test]
    public void OneSettingAfterTheStavesIsForThemAll()
    {
        string line = @"\new Staff { \clef treble d'4\startTextSpan d' d' d'\stopTextSpan } ";
        string setting = @"\override Score.TextSpanner.style = #'line";
        Assert.That(
            DrawScore(new TextLineCounter(), line + line + setting), Is.EqualTo("2 lines"));
    }

    [TestCase("", 100)]
    [TestCase(@"\override Score.ChordName.font-size = #0", 84)]
    [TestCase(@"\override Score.ChordName.font-size = #7.5", 200)]
    public void SizesOfChordNames(string setting, int percent)
    {
        string staves = @"\new ChordNames \chordmode { g1 } \new Staff { g'1 } " + setting;
        string expected = percent + "%";
        Assert.That(DrawScore(new ChordSizeReader(), staves), Is.EqualTo(expected));
    }
}

/// <summary>The rectangles that are as thin as the line after words</summary>
static class TextLineShape
{
    private static readonly Regex line = new Regex(
        @"<rect x=""(\S+)"" y=""(\S+)"" width=""(\S+)"" height=""27\.\d*""/>");

    public static MatchCollection In(Drawing drawing)
    {
        return line.Matches(drawing.Svg);
    }
}

/// <summary>How much of a line is dashes, and where it is: from the first head to the last one that
/// it is for, and up from the middle of the staff, all in staff spaces</summary>
class TextLineReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        MatchCollection all = TextLineShape.In(drawing);
        if (all.Count < 2) return "nothing";
        List<Glyph> heads = drawing.Glyphs("quarter stem up");
        double from = Drawing.Number(all[0], 1);
        double next = Drawing.Number(all[1], 1);
        double width = Drawing.Number(all[0], 3);
        Match last = all[all.Count - 1];
        double end = Drawing.Number(last, 1) + Drawing.Number(last, 3);
        // The notes are 2.5 spaces under the middle
        double up = (Drawing.Number(all[0], 2) - heads[0].Y) / Drawing.StaffSpace - 2.5 + 0.055;
        return Number(width / (next - from)) + " of it, from "
            + Number((from - heads[0].X) / Drawing.StaffSpace) + " to "
            + Number((end - heads[4].X) / Drawing.StaffSpace) + ", " + Number(up) + " up";
    }

    private static string Number(double number)
    {
        return Math.Round(number, 2).ToString(CultureInfo.InvariantCulture);
    }
}

class TextLineCounter : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return TextLineShape.In(drawing).Count + " lines";
    }
}

/// <summary>How large the letter G is, next to that of a usual chord name</summary>
class ChordSizeReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double scale = drawing.Glyphs("letter G")[0].Scale;
        // Usually they are 2.6 staff spaces
        double usual = 2.6 * Drawing.StaffSpace / 1000;
        return Math.Round(100 * scale / usual) + "%";
    }
}
