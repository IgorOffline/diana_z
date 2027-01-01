using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Numbers over the barlines inside a line and at its end</summary>
[TestFixture]
public class BarNumberDrawingTest : DrawingTest
{
    const string Place = @"\override Score.BarNumber.break-visibility = ";
    const string Everywhere = Place + "#all-visible ";
    const string NotAtTheEnd = Place + "#end-of-line-invisible ";

    // In front of a line, at the left of a barline, or elsewhere
    [TestCase("c'1 c' c'", "")]
    [TestCase(Everywhere + "c'1 c' c'", "2 barline, 3 barline, 4 barline")]
    [TestCase(NotAtTheEnd + "c'1 c' c'", "2 barline, 3 barline")]
    [TestCase(NotAtTheEnd + @"c'1 c' \break c' c'", "2 barline, 3 in front, 4 barline")]
    [TestCase(Place + @"#begin-of-line-invisible c'1 \break c' c'",
        "2 barline, 3 barline, 4 barline")]
    [TestCase(Place + @"#all-invisible c'1 \break c' c'", "")]
    [TestCase(@"c'1 " + NotAtTheEnd + @"c' \revert Score.BarNumber.break-visibility c'",
        "2 barline")]
    [TestCase(NotAtTheEnd + @"c'1 \once \omit Score.BarNumber c' c'", "3 barline")]
    [TestCase(NotAtTheEnd + @"\partial 4 c'4 c'1 c'", "2 barline")]
    [TestCase(Everywhere + @"c'1 c'2 \bar """" \break c'2 c'1", "2 barline, 3 barline, 4 barline")]
    [TestCase(Everywhere + "c'1 c'2", "2 barline")]
    public void NumbersAtBarlines(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(DrawScore(new BarNumberReader(), staff), Is.EqualTo(expected));
    }

    // Only once for all staves, over the top one, whichever of them says it
    [Test]
    public void NumbersOfTwoStaves()
    {
        string staves = @"\new Staff { c'1 c' } \new Staff { " + NotAtTheEnd + "c'1 c' }";
        Assert.That(DrawScore(new BarNumberReader(), staves), Is.EqualTo("2 barline"));
    }

    // In staff spaces over the bottom line
    [TestCase("c''1 cis''4", "5")]
    [TestCase("c''1 fis''''4", "12.45")]
    public void NumberIsOverTheNotesNextToIt(string music, string expected)
    {
        string staff = @"\new Staff { " + NotAtTheEnd + music + " r2. }";
        Assert.That(DrawScore(new BarNumberHeightReader(), staff), Is.EqualTo(expected));
    }
}

/// <summary>Each number of one digit, line by line, with the place of its left end</summary>
class BarNumberReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> digits = drawing.Letters();
        digits.Sort((a, b) =>
        {
            bool isSameLine = Math.Abs(a.Y - b.Y) < Drawing.StaffSpace;
            return isSameLine ? a.X.CompareTo(b.X) : b.Y.CompareTo(a.Y);
        });
        List<string> found = new List<string>();
        foreach (Glyph digit in digits)
        {
            string place = digit.X < 0 ? "in front" : "elsewhere";
            foreach (double barline in drawing.Barlines)
            {
                if (Math.Abs(digit.X - barline) < 1) place = "barline";
            }
            found.Add((char)Convert.ToInt32(digit.Code, 16) + " " + place);
        }
        return string.Join(", ", found);
    }
}

class BarNumberHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return Drawing.Spaces(drawing.Letters()[0].Y).ToString();
    }
}
