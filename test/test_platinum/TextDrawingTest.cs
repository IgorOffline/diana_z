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

    // In staff spaces, how far the b is from the a, to the right and up
    [TestCase(@"\column { a b }", "0, -3")]
    [TestCase(@"\fontsize #6 \column { a b }", "0, -6")]
    [TestCase(@"\right-column { a ""a b"" }", "0, -3")]
    public void LinesOfAColumnAreUnderEachOther(string words, string expected)
    {
        Assert.That(
            Draw(new ApartWordReader(), CMajor, "4/4", @"c'1^\markup " + words),
            Is.EqualTo(expected));
    }

    // Raised by a staff space or lowered by three quarters of one, and smaller by a half step
    [TestCase(@"\concat { a \super b }", "1 up, 0.71 as large")]
    [TestCase(@"\concat { a \sub b }", "-0.75 up, 0.71 as large")]
    public void RaisedWordsAreSmaller(string words, string expected)
    {
        Assert.That(
            Draw(new RaisedWordReader(), CMajor, "4/4", @"c'1^\markup " + words),
            Is.EqualTo(expected));
    }

    // A frame is around its words, also those of a \mark or \tempo
    [TestCase(@"c'1^\markup \box a")]
    [TestCase(@"c'1_\markup \rounded-box \column { b a }")]
    [TestCase(@"\mark \markup \box a c'1")]
    [TestCase(@"\tempo \markup \box a 4 = 60 c'1")]
    public void BoxIsAroundItsWords(string notes)
    {
        Assert.That(Draw(new FrameReader(), CMajor, "4/4", notes), Is.EqualTo("around"));
    }

    // Signs of the music font are among words, on their line
    [TestCase(@"{ B \flat a }", "letter B", "flat", "letter a")]
    [TestCase(@"{ a \note { 4 } #1 b }", "letter a", "quarter stem up", "letter b")]
    [TestCase(@"{ a \musicglyph ""scripts.segno"" b }", "letter a", "segno", "letter b")]
    [TestCase(@"\smallCaps ""Fine""", "letter F", "letter I", "letter N", "letter E")]
    public void SignsAreAfterWords(string words, params string[] names)
    {
        Assert.That(
            Draw(new OrderReader(names), CMajor, "4/4", @"c'1^\markup " + words),
            Does.StartWith("in order"));
    }

    // In staff spaces from the head of the note; a letter is 0.88 of them wide
    [TestCase(@"\markup a", "letter a", "0")]
    [TestCase(@"\markup \center-align a", "letter a", "-0.44")]
    [TestCase(@"\markup \left-column { \center-align a b }", "letter a", "0")]
    public void WordsCanHaveTheirMiddleWhereOthersStart(string words, string name, string expected)
    {
        Assert.That(
            Draw(new FromHeadReader(name), CMajor, "4/4", "c4^" + words + " r r2"),
            Is.EqualTo(expected));
    }

    // Also the words of a \textMark have their styles
    [Test]
    public void SignIsAtABarline()
    {
        Assert.That(
            Draw(new OrderReader("letter A", "flat"), CMajor, "4/4",
                @"d'1 \textMark \markup { \bold A \flat } d'"),
            Does.StartWith("in order"));
    }
}

/// <summary>How far to the right of the first head a glyph starts, in staff spaces</summary>
class FromHeadReader : IDrawingReader
{
    readonly string name;

    public FromHeadReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        double distance = drawing.Glyphs(name)[0].X - drawing.Glyphs("quarter stem up")[0].X;
        return Math.Round(distance / Drawing.StaffSpace, 2).ToString();
    }
}

/// <summary>How far the letter b is from the a, in staff spaces</summary>
class ApartWordReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph first = drawing.Glyphs("letter a")[0];
        Glyph second = drawing.Glyphs("letter b")[0];
        double right = Math.Round((second.X - first.X) / Drawing.StaffSpace, 1);
        double up = Math.Round((second.Y - first.Y) / Drawing.StaffSpace, 1);
        return right + ", " + up;
    }
}

/// <summary>Whether the only box is around the first letter a, near its edges</summary>
class FrameReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double[] frame = drawing.Frames[0];
        Glyph letter = drawing.Glyphs("letter a")[0];
        bool isAround = frame[0] < letter.X && letter.X < frame[2]
            && frame[1] < letter.Y && letter.Y < frame[3];
        bool isNear = letter.X - frame[0] < Drawing.StaffSpace;
        return isAround && isNear ? "around" : "elsewhere";
    }
}

/// <summary>How much higher and larger the letter b is than the a before it</summary>
class RaisedWordReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph first = drawing.Glyphs("letter a")[0];
        Glyph second = drawing.Glyphs("letter b")[0];
        double up = Math.Round((second.Y - first.Y) / Drawing.StaffSpace, 2);
        return up + " up, " + Math.Round(second.Scale / first.Scale, 2) + " as large";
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
