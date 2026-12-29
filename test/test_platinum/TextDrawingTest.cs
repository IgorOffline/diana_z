using System;
using NUnit.Framework;

/// <summary>Words over and under notes, with parts of different styles</summary>
[TestFixture]
public class TextDrawingTest : DrawingTest
{
    // Each part starts after the one before it, on the same line
    [TestCase(@"a \bold b", "1 to the right")]
    [TestCase(@"\dynamic p b", "1 to the right")]
    // Each step of the size is an eighth, and two of them are a quarter
    [TestCase(@"a \large b", "1.12 to the right")]
    [TestCase(@"\huge a b", "0.79 to the right")]
    [TestCase(@"a \tiny b", "0.79 to the right")]
    public void PartsOfWordsAreAfterEachOther(string words, string expected)
    {
        string first = words.Contains("dynamic") ? "p" : "letter a";
        Assert.That(
            Draw(new PartReader(first), CMajor, "4/4", @"c'1^\markup { " + words + " }"),
            Is.EqualTo(expected));
    }

    [TestCase(@"c'1^\markup \italic ""a b""", "over all")]
    [TestCase(@"c'1_\markup { \bold a \huge b }", "under all")]
    public void WordsWithStylesAreOutsideOfTheStaff(string notes, string expected)
    {
        IDrawingReader reader = expected == "over all"
            ? new OverReader("letter a") : new UnderReader("letter a");
        Assert.That(Draw(reader, CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

/// <summary>How large the letter b is, next to a letter or dynamic of plain words, and where it is
/// </summary>
class PartReader : IDrawingReader
{
    // In staff spaces, the sizes of the letters of words and of music
    const double WordSize = 2.2;
    const double MusicSize = 4;

    readonly string first;

    public PartReader(string first)
    {
        this.first = first;
    }

    public string Read(Drawing drawing)
    {
        Glyph before = drawing.Glyphs(first)[0];
        Glyph letter = drawing.Glyphs("letter b")[0];
        double usual = first == "p" ? WordSize / MusicSize : 1;
        string size = Math.Round(letter.Scale / before.Scale / usual, 2).ToString();
        bool isOnLine = Math.Abs(letter.Y - before.Y) < 0.01;
        return size + (letter.X > before.X && isOnLine ? " to the right" : " elsewhere");
    }
}
