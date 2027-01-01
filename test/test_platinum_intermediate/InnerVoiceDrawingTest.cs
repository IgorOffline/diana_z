using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>The voices around others are the third and fourth one, and look like the first two
/// </summary>
[TestFixture]
public class InnerVoiceDrawingTest : DrawingTest
{
    [TestCase("quarter stem up", 3)]
    [TestCase("quarter stem down", 3)]
    [TestCase("sharp", 2)]
    public void LastTwoVoicesAlone(string glyph, int count)
    {
        const string high = "{ g'4 fis' r4 b' }";
        const string low = "{ f'4 a' r4 cis'' }";
        // Both bars have the same notes
        string staff = @"\new Staff { << " + high + @" \\ " + low + @" >> << { s1 } \\ { s } \\ "
            + high + @" \\ " + low + " >> }";
        Assert.That(DrawScore(new BarPairReader(glyph), staff), Is.EqualTo(count + " in both"));
    }
}

/// <summary>How many glyphs of one kind are in each of two bars, if they are at the same places
/// there, to a tenth of a staff space</summary>
class BarPairReader : IDrawingReader
{
    private readonly string name;

    public BarPairReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> glyphs = drawing.Glyphs(name);
        glyphs.Sort(CompareX);
        int half = glyphs.Count / 2;
        string first = Places(glyphs.GetRange(0, half));
        string second = Places(glyphs.GetRange(half, glyphs.Count - half));
        return first == second ? half + " in both" : first + " and then " + second;
    }

    private static int CompareX(Glyph one, Glyph other)
    {
        return one.X.CompareTo(other.X);
    }

    /// <summary>From the first one on</summary>
    private static string Places(List<Glyph> glyphs)
    {
        List<string> places = new List<string>();
        foreach (Glyph glyph in glyphs)
        {
            double x = Math.Round((glyph.X - glyphs[0].X) / Drawing.StaffSpace, 1);
            double y = Math.Round(glyph.Y / Drawing.StaffSpace, 1);
            places.Add(x + " " + y);
        }
        return string.Join(", ", places);
    }
}
