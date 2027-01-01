using System;
using NUnit.Framework;

/// <summary>Beams, slurs, lines of trills and rests where the music says that they are</summary>
[TestFixture]
public class LinePlaceDrawingTest : DrawingTest
{
    const string Beam = @"\override Beam.positions = ";
    const string Slur = @"\override Slur.positions = ";
    const string Limit = @"\override Slur.height-limit = ";
    const string Trill = @"\override TrillSpanner.bound-details.right.padding = ";
    const string Rest = @"\override Rest.staff-position = ";

    // The outer edge of each beam where it starts, a quarter of a space from its middle, in staff
    // spaces over the lowest line, which is two under the middle one
    [TestCase(Beam + "#'(2 . 2) c8 c r4 r2", "4.25")]
    [TestCase(Beam + "#'(4 . 1) c8 c r4 r2", "6.25")]
    [TestCase(Beam + "#'(-3 . -3) g8 g r4 r2", "-1.25", Description = "stems down")]
    [TestCase(Beam + "#'(3 . 3) c16 c r8 r4 r2", "5.25 4.5", Description = "the next one inside")]
    [TestCase(@"\once " + Beam + "#'(5 . 5) c8 c r4 c8 c r4", "7.25 5.17")]
    [TestCase(@"c8 \once " + Beam + "#'(5 . 5) c r4 r2", "5.17",
        Description = "too late for this beam")]
    public void BeamAtItsOwnHeight(string notes, string expected)
    {
        Assert.That(Draw(new BeamHeightReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Not nearer to the notes than usual, and at most four spaces farther away
    [TestCase("d4( e f g)", "from 2.9 to 4.4")]
    [TestCase(Slur + "#'(3 . 3) d4( e f g)", "from 5 to 5")]
    [TestCase(Slur + "#'(4.5 . 3) d4( e f g)", "from 6.5 to 5")]
    [TestCase(Slur + "#'(-4 . -4) d4( e f g)", "from 2.9 to 4.4")]
    [TestCase(Slur + "#'(9 . 9) d4( e f g)", "from 6.9 to 8.4")]
    public void SlurAtItsOwnHeight(string notes, string expected)
    {
        Assert.That(Draw(new SlurEndReader(), CMajor, "4/4", notes), Does.StartWith(expected));
    }

    // How high it is in the middle, which is more for a longer slur; the usual limit is 2
    [TestCase(Limit + "#2 d4( d d d d d d d)", "from 2.9 to 2.9, 1.9")]
    [TestCase(Limit + "#1 d4( d d d d d d d)", "from 2.9 to 2.9, 1.1")]
    [TestCase(Limit + "#6 d4( d d d d d d d)", "from 2.9 to 2.9, 3.6")]
    public void HeightOfALongSlur(string notes, string expected)
    {
        Assert.That(Draw(new SlurEndReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The waves of this font are 1.6 staff spaces wide
    [TestCase("#0", "0 more")]
    [TestCase("#-3.2", "2 more")]
    [TestCase("#1.6", "-1 more")]
    public void TrillLineEndsEarlierOrLater(string padding, string expected)
    {
        string trill = @"d1\startTrillSpan d1\stopTrillSpan ";
        Assert.That(
            Draw(new MoreWavesReader(), CMajor, "4/4", trill + Trill + padding + " " + trill),
            Is.EqualTo(expected));
    }

    // How high the second one is over the first one, in staff spaces; a 0 is the usual place
    [TestCase("quarter rest", "r4 " + Rest + "#0 r r2", "0")]
    [TestCase("quarter rest", "r4 " + Rest + "#3 r r2", "1.5")]
    [TestCase("half rest", "r2 " + Rest + "#-4 r", "-2")]
    [TestCase("whole rest", "r1 " + Rest + "#4 r", "2")]
    [TestCase("eighth rest", "c8[ r c] r " + Rest + "#-4 c[ r c] r", "0",
        Description = "both of the first beam, before it changes")]
    public void RestAtItsOwnHeight(string rest, string notes, string expected)
    {
        Assert.That(Draw(new RaisedSignReader(rest), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { " + Rest + @"#0 r4 c'2. } \\ { c,4 c2. } >>", "2")]
    [TestCase(@"<< { r4 c'2. } \\ { c,4 c2. } >>", "4")]
    public void RestOfAVoiceAtItsOwnHeight(string notes, string expected)
    {
        Assert.That(Draw(new QuarterRestReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}

class BeamHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        string found = "";
        foreach (double height in drawing.Beams)
        {
            found += (found == "" ? "" : " ") + Math.Round(height / Drawing.StaffSpace, 2);
        }
        return found;
    }
}

/// <summary>How many more waves the second trill has than the first one</summary>
class MoreWavesReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double second = drawing.Glyphs("trill")[1].X;
        int more = 0;
        foreach (Glyph wave in drawing.Glyphs("trill wave"))
        {
            more += wave.X > second ? 1 : -1;
        }
        return more + " more";
    }
}

class QuarterRestReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double height = drawing.Glyphs("quarter rest")[0].Y / Drawing.StaffSpace;
        return Math.Round(height, 2).ToString();
    }
}
