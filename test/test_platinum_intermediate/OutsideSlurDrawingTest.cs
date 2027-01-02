using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

/// <summary>Signs beyond a slur or inside it, fingers among words, and signs at rests</summary>
[TestFixture]
public class OutsideSlurDrawingTest : DrawingTest
{
    const string Outside = @"\override Script.avoid-slur = #'outside ";

    // How much farther from the staff the dot in the middle is than without a slur
    [TestCase("staccato above", @"d''4-.( e''-. d''-.) r", false)]
    [TestCase("staccato above", Outside + @"d''4-.( e''-. d''-.) r", true)]
    [TestCase("staccato above", Outside + @"d''4-. e''-. d''-. r", false)]
    [TestCase("staccato above", Outside + @"d''4-._( e''-. d''-.) r", false)]
    [TestCase("staccato below", Outside + @"f'4-.( e'-. f'-.) r", true)]
    [TestCase("staccato above", Outside + @"d''4-.\( e''-. d''-.\) r", true)]
    public void SignsBeyondSlurs(string sign, string notes, bool isFarther)
    {
        string plain = notes.Replace(Outside, "").Replace(@"\(", "").Replace(@"\)", "");
        plain = plain.Replace("_(", "").Replace("(", "").Replace(")", "");
        string middle = DrawInClefs(
            new MiddleSignReader(sign), new string[] { "Treble" }, CMajor, "4/4",
            notes + " " + plain);
        Assert.That(middle, Is.EqualTo(isFarther ? "farther" : "the same"));
    }

    [TestCase(@"d4 r-1 r_2 d", "1 over, 2 under")]
    [TestCase(@"d2^\markup \finger ""1-2"" d^\markup \finger 3", "1 over")]
    public void FingersAtRestsAndInWords(string notes, string expected)
    {
        string fingers = Draw(new FingerReader(), CMajor, "4/4", notes);
        Assert.That(fingers, notes.Contains("r-1") ? Is.EqualTo(expected) : Does.Contain("over"));
    }

    // As large as the finger over a note
    [Test]
    public void FingerInWordsIsAsLarge()
    {
        string sizes = Draw(
            new FingerSizeReader(), CMajor, "4/4", @"d2-1 d^\markup \finger 1");
        Assert.That(sizes, Is.EqualTo("1"));
    }

    // Six steps of size make a finger twice as large, and -5 is the usual one
    [TestCase(@"d2-1 d-\tweak font-size #1 -1", "2")]
    [TestCase(@"d2-1 d-\tweak font-size #-5 -1", "1")]
    [TestCase(@"d2-1 \tiny \override Fingering.font-size = #1 d-1", "1.59",
        Description = "a \\tiny is two steps smaller")]
    [TestCase(@"\set fingeringOrientations = #'(left) <d-1>2 \override Fingering.font-size = #1"
        + @" <d-1>", "2", Description = "beside the head")]
    public void LargerFingers(string notes, string expected)
    {
        Assert.That(
            Draw(new FingerSizeReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

/// <summary>Whether the second of six signs is farther from the staff than the fifth</summary>
class MiddleSignReader : IDrawingReader
{
    readonly string sign;

    public MiddleSignReader(string sign)
    {
        this.sign = sign;
    }

    public string Read(Drawing drawing)
    {
        // Those beyond slurs are drawn after all others, so the order is not that on the staff
        List<Glyph> signs = new List<Glyph>(drawing.Glyphs(sign));
        signs.Sort((one, other) => one.X.CompareTo(other.X));
        double first = Math.Abs(signs[1].Y - 2 * Drawing.StaffSpace);
        double second = Math.Abs(signs[4].Y - 2 * Drawing.StaffSpace);
        return first - second > 0.2 * Drawing.StaffSpace ? "farther" : "the same";
    }
}

/// <summary>How large the second finger 1 is next to the first one</summary>
class FingerSizeReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double size = drawing.Glyphs("finger 1")[1].Scale / drawing.Glyphs("finger 1")[0].Scale;
        return Math.Round(size, 2).ToString(CultureInfo.InvariantCulture);
    }
}
