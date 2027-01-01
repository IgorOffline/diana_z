using System;
using System.Globalization;
using NUnit.Framework;

/// <summary>Which signs are between a note and its fingers, and how far these are from it</summary>
[TestFixture]
public class ScriptOrderDrawingTest : DrawingTest
{
    const string First = @"\override Script.script-priority = #-100 ";

    [TestCase(@"d1-1\trill\fermata", "1 trill fermata over")]
    [TestCase(First + @"d1-1\trill\fermata", "trill fermata 1 over")]
    [TestCase(First + @"d1-1-2\downbow", "bow 1 2 over")]
    [TestCase(First + @"d1-1\turn\fermata", "fermata turn 1 over")]
    [TestCase(First + @"d1-1\flageolet\trill", "harmonic trill 1 over")]
    [TestCase(First + @"d1_1_\trill", "trill 1 under")]
    [TestCase(@"\once " + First + @"d1-1\trill", "trill 1 over")]
    public void SignsBeforeFingers(string notes, string expected)
    {
        Assert.That(Draw(new FingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // How much farther the second finger is than the first one, in staff spaces: over the staff a
    // small padding changes nothing, as the finger is not nearer to it than usual
    [TestCase(@"\override Fingering.padding = #1 d2-1 \override Fingering.padding = #3 d-2", "2")]
    [TestCase(@"\override Fingering.padding = #1 d2_1 \override Fingering.padding = #3 d_2", "-2")]
    [TestCase(@"\override Fingering.padding = #0 d2_1 \override Fingering.padding = #0.2 d_2",
        "-0.2")]
    [TestCase(@"\override Fingering.padding = #0 d2-1 \override Fingering.padding = #0.2 d-2", "0")]
    [TestCase(@"d2-1 \override Fingering.padding = #0 d-2", "0")]
    public void RoomBetweenFingersAndNotes(string notes, string expected)
    {
        Assert.That(Draw(new RaisedFingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

/// <summary>How much higher the finger 2 is than the finger 1, in staff spaces</summary>
class RaisedFingerReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs("finger 2")[0].Y - drawing.Glyphs("finger 1")[0].Y;
        return Math.Round(up / Drawing.StaffSpace, 1).ToString(CultureInfo.InvariantCulture);
    }
}
