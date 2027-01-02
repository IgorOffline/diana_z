using System;
using NUnit.Framework;

/// <summary>Signs that the music puts farther away from their notes, or next to them</summary>
[TestFixture]
public class ScriptPaddingDrawingTest : DrawingTest
{
    const string Padding = @"\override Script.padding = ";

    // How much higher the second one of them is, in staff spaces
    [TestCase("fermata", Padding + @"#1 g''2^\fermata " + Padding + @"#3 g''^\fermata", "2")]
    [TestCase("fermata below", Padding + @"#1 c'2_\fermata " + Padding + @"#3 c'_\fermata", "-2")]
    [TestCase("trill", Padding + @"#1 g''2\trill " + Padding + @"#3 g''\trill", "2")]
    [TestCase("staccato above", Padding + "#1 g''2-. " + Padding + "#3 g''-.", "2")]
    [TestCase("staccato above", "g''2-. " + Padding + "#2 g''-.", "1.7")]
    [TestCase("staccato above", "d2-. " + Padding + "#1 d-.", "1.3",
        Description = "out of the staff")]
    [TestCase("fermata", Padding + @"#1 g''2^\fermata \override TextScript.padding = #3"
        + @" g''^\fermata", "0", Description = "the one for words is another one")]
    public void RoomBetweenSignsAndNotes(string sign, string notes, string expected)
    {
        Assert.That(Draw(new RaisedSignReader(sign), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Where the letter starts, in staff spaces to the right of the head
    [TestCase(@"d'4\f r r2", "0", Description = "as wide as the head in this font")]
    [TestCase(@"d'4-\tweak X-offset #0 \f r r2", "0")]
    [TestCase(@"d'4-\tweak X-offset #-2 \f r r2", "-2")]
    [TestCase(@"d'4^\tweak X-offset #1.5 \f r r2", "1.5")]
    [TestCase(@"d'4\tweak X-offset #-2 \f\< r\! r2", "-2")]
    // The middle of a head is about 0.6 from its left end
    [TestCase(@"\override DynamicText.self-alignment-X = #LEFT d'4\f r r2", "0.6")]
    [TestCase(@"d'4-\tweak self-alignment-X #RIGHT \f r r2", "-0.6")]
    [TestCase(@"\override DynamicText.X-offset = #-2 d'4\f r r2", "-2")]
    [TestCase(@"\override DynamicText.self-alignment-X = #LEFT d'4-\tweak X-offset #-2 \f r r2",
        "-2")]
    public void DynamicStartsAwayFromItsNote(string notes, string expected)
    {
        Assert.That(Draw(new DynamicStartReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // White behind the words, and nothing else
    [TestCase(@"c'1^\markup \whiteout a", "1 in white")]
    [TestCase(@"c'1^\markup { \whiteout a b }", "1 in white")]
    [TestCase(@"c'1^\markup { a b }", "0 in white")]
    public void WhiteBehindWords(string notes, string expected)
    {
        Assert.That(Draw(new WhiteReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

class RaisedSignReader : IDrawingReader
{
    readonly string sign;

    public RaisedSignReader(string sign)
    {
        this.sign = sign;
    }

    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs(sign)[1].Y - drawing.Glyphs(sign)[0].Y;
        return Math.Round(up / Drawing.StaffSpace, 2).ToString();
    }
}

class DynamicStartReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double right = drawing.Glyphs("f")[0].X - drawing.Glyphs("quarter stem down")[0].X;
        return Math.Round(right / Drawing.StaffSpace, 2).ToString();
    }
}

/// <summary>How many white boxes come before the first letter a</summary>
class WhiteReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int letter = drawing.Svg.LastIndexOf("</g>", StringComparison.Ordinal);
        int count = drawing.Svg.Substring(0, letter).Split("#ffffff").Length - 1;
        return count + " in white";
    }
}
