using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Rehearsal marks with numbers, in boxes and so on</summary>
[TestFixture]
public class MarkFormatDrawingTest : DrawingTest
{
    const string Format = @"\set Score.rehearsalMarkFormatter = #format-mark-";

    [TestCase(@"\mark 9 c'1", "J")]
    [TestCase(Format + @"letters \mark 26 c'1", "AA")]
    [TestCase(Format + @"alphabet \mark 9 c'1", "I")]
    [TestCase(Format + @"alphabet \mark 27 c'1", "AA")]
    [TestCase(Format + @"numbers \mark 27 c'1", "27")]
    [TestCase(Format + @"box-letters \mark 2 c'1", "box B")]
    [TestCase(Format + @"circle-numbers \mark 2 c'1", "circle 2")]
    [TestCase(Format + @"box-barnumbers \mark 2 c'1", "box 1")]
    [TestCase(Format + @"box-letters c'1 \mark \default", "box A")]
    public void WaysToWriteMarks(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(DrawScore(new MarkFormatReader(), staff), Is.EqualTo(expected));
    }
}

/// <summary>The letters of the only mark, and what they are in the middle of</summary>
class MarkFormatReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        letters.Sort((a, b) => a.X.CompareTo(b.X));
        string text = "";
        foreach (Glyph letter in letters) text += (char)Convert.ToInt32(letter.Code, 16);
        Glyph first = letters[0];
        string around = "";
        foreach (double[] frame in drawing.Frames)
        {
            bool isInside = frame[0] < first.X && first.X < frame[2]
                && frame[1] < first.Y && first.Y < frame[3];
            around += isInside ? "box " : "a box elsewhere ";
        }
        foreach (double[] circle in drawing.Circles)
        {
            bool isInside = Math.Abs(first.X - circle[0]) < circle[2]
                && Math.Abs(first.Y - circle[1]) < circle[2];
            around += isInside ? "circle " : "a circle elsewhere ";
        }
        return around + text;
    }
}
