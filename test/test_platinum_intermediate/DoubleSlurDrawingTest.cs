using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Slurs that are drawn twice, and the arpeggios of several voices as one line</summary>
[TestFixture]
public class DoubleSlurDrawingTest : DrawingTest
{
    const string Double = @"\new Staff { \set doubleSlurs = ##t ";

    [TestCase(Double + "c'2( d') }", "below above")]
    [TestCase(@"\new Staff { c'2( d') }", "below")]
    [TestCase(Double + @"\slurUp c'2( d') }", "below above")]
    [TestCase(Double + "c'2_( d') }", "below above")]
    [TestCase(Double + @"\voiceTwo c'2( d') }", "below above")]
    [TestCase(Double + @"c'2\( d'\) }", "below")]
    [TestCase(Double + @"\acciaccatura d'8 c'1 }", "below above")]
    [TestCase(Double + @"c'1( \break d'1) }", "below above below above")]
    public void SidesOfSlurs(string staff, string expected)
    {
        Assert.That(DrawScore(new SlurSideReader(), staff), Is.EqualTo(expected));
    }

    const string Joined =
        @"\new Staff \with { \consists Span_arpeggio_engraver connectArpeggios = ##t } ";

    const string Apart = @"\new Staff ";

    const string Voices = @"<< { <a' f''>1\arpeggio } \\ { <c' e'>1\arpeggio } >>";

    [TestCase(Apart + Voices, "3.5 2")]
    [TestCase(Joined + Voices, "6")]
    // With an arpeggio in only one voice it is as usual
    [TestCase(Joined + @"<< { <a' f''>1\arpeggio } \\ { <c' e'>1 } >>", "3.5")]
    [TestCase(
        Joined + @"<< { \grace <a' f''>8\arpeggio g'1 } \\ { \grace <c' e'>8\arpeggio c'1 } >>",
        "6")]
    public void HeightsOfArpeggios(string staff, string expected)
    {
        Assert.That(DrawScore(new ArpeggioHeightReader(), staff), Is.EqualTo(expected));
    }

    [TestCase(Joined + @"<< { cis''1\arpeggio } \\ { cis'1\arpeggio } >>")]
    [TestCase(Joined + @"<< { c''1\arpeggio } \\ { cis'1\arpeggio } >>")]
    [TestCase(Joined + @"<< { cis''1\arpeggio } \\ { c'1\arpeggio } >>")]
    public void AJoinedArpeggioIsInFrontOfAllAccidentals(string staff)
    {
        Assert.That(DrawScore(new BeforeSignsReader(), staff), Is.EqualTo("1 in front"));
    }
}

/// <summary>For each slur whether it is over or under the heads, from left to right</summary>
class SlurSideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> sides = new List<string>();
        foreach (Slur slur in drawing.Slurs)
        {
            double middle = (slur.FromX + slur.ToX) / 2;
            sides.Add(slur.HeightAt(middle) > slur.HeightAt(slur.FromX) ? "above" : "below");
        }
        return string.Join(" ", sides);
    }
}

/// <summary>How high each arpeggio is in staff spaces, the highest one first</summary>
class ArpeggioHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Arpeggio> waves = new List<Arpeggio>(drawing.Arpeggios);
        waves.Sort(CompareHeights);
        List<string> heights = new List<string>();
        foreach (Arpeggio wave in waves) heights.Add(Drawing.Spaces(wave.High - wave.Low));
        return string.Join(" ", heights);
    }

    static int CompareHeights(Arpeggio one, Arpeggio other)
    {
        return other.High.CompareTo(one.High);
    }
}

/// <summary>How many arpeggios there are, and whether they are to the left of all sharps</summary>
class BeforeSignsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double first = double.MaxValue;
        foreach (Glyph sharp in drawing.Glyphs("sharp")) first = Math.Min(first, sharp.X);
        bool isInFront = true;
        foreach (Arpeggio wave in drawing.Arpeggios) isInFront = isInFront && wave.X < first;
        return drawing.Arpeggios.Count + (isInFront ? " in front" : " not in front");
    }
}
