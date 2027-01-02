using System;
using NUnit.Framework;

/// <summary>Beams, slurs, lines of trills and rests where the music says that they are</summary>
[TestFixture]
public class LinePlaceDrawingTest : DrawingTest
{
    const string Beam = @"\override Beam.positions = ";
    const string Gap = @"\once \override Beam.gap = ";
    const string Stems = @"\override Stem.details.beamed-lengths = ";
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

    [TestCase(@"\tweak Beam.positions #'(5 . 5) c8 c r4 c8 c r4", "7.25 5.17")]
    [TestCase(@"\tweak Beam.positions #'(5 . 5) c8[ c] r4 r2", "5.17")]
    public void TweakedBeam(string notes, string expected)
    {
        Assert.That(Draw(new BeamHeightReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // How much shorter each beam is at both ends than one that touches the stems, in staff spaces
    [TestCase("", @"\repeat tremolo 8 { c32 e }", "0 0 0")]
    [TestCase("#1", @"\repeat tremolo 8 { c32 e }", "0 0 1.2")]
    [TestCase("#2 " + Gap + "#1", @"\repeat tremolo 8 { c32 e }", "0 2 2")]
    [TestCase("#3 " + Gap + "#0.5", @"\repeat tremolo 8 { c32 e }", "1 1 1")]
    [TestCase("#9 " + Gap + "#0.5", @"\repeat tremolo 8 { c32 e }", "1 1 1")]
    [TestCase("#0 " + Gap + "#1", @"\repeat tremolo 8 { c32 e }", "0 0 0")]
    [TestCase("#1 " + Gap + "#1", @"\repeat tremolo 2 { c32 e } r4", "3.58 5.58 5.58",
        Description = "one of them belongs to the eighths, whatever the count says")]
    public void GapsOfATremolo(string count, string notes, string expected)
    {
        string look = count == "" ? "" : @"\once \override Beam.gap-count = " + count + " ";
        string music = look + notes + @" r2 \repeat tremolo 8 { c32 e } r2";
        Assert.That(Draw(new BeamGapReader(), CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // Under a beam and in a bracket, over the middle line whatever the notes are; the middle of a
    // number, whose digits are 0.44 high in this font, is at that place
    [TestCase("#3.75", @"\tuplet 3/2 { c8 d e } r2.", "5.53")]
    [TestCase("#0", @"\tuplet 3/2 { c8 d e } r2.", "1.78")]
    [TestCase("#3.75", @"\tuplet 3/2 { c4 d e } r2", "5.53")]
    [TestCase("#-5", @"\tuplet 3/2 { c4 d e } r2", "-3.22")]
    [TestCase("#3.75", @"\tupletDown \tuplet 3/2 { c'4 d e } r2", "5.53")]
    public void NumberOfATupletAtItsOwnHeight(string place, string notes, string expected)
    {
        string music = @"\once \override TupletNumber.Y-offset = " + place + " " + notes;
        Assert.That(
            Draw(new TupletNumberReader(), CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // A slur stays where it is without the number
    [TestCase(@"\omit TupletNumber ")]
    [TestCase(@"\tweak TupletNumber.Y-offset #5 ")]
    [TestCase(@"\tweak TupletNumber.Y-offset #3 ")]
    public void SlurUnderAMovedNumber(string look)
    {
        string notes = look + @"\tuplet 3/2 { c8( d e) } r2.";
        Assert.That(
            Draw(new SlurEndReader(), CMajor, "4/4", notes), Is.EqualTo("from 2.4 to 3.4, 0.9"));
    }

    // From the middle of the head, which is 1.5 over the lowest line, to the outer edge of the beam
    [TestCase(Stems + "#'(5.26 3.26) c8 c r4 r2", "6.76")]
    [TestCase(Stems + "#'(5.26 3.26) c16 c r8 r4 r2", "4.76 4.01")]
    [TestCase(Stems + "#'(5) c16 c r8 r4 r2", "6.5 5.75", Description = "also for more beams")]
    [TestCase(Stems + "#'(5.26 3.26) c8[ c16 c] r4 r2", "4.76 4.01",
        Description = "the note with the most beams counts")]
    [TestCase(Stems + "#'(1) c8 c r4 r2", "4.17", Description = "with room for the beam")]
    [TestCase(Stems + "#'(3) c,8 c, r4 r2", "2", Description = "up to the middle line")]
    [TestCase(Stems + "#'(7) c4 r r2", "", Description = "no beam")]
    public void StemsOfTheirOwnLength(string notes, string expected)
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

/// <summary>How much shorter the beams of the first tremolo are than those of the last
/// one</summary>
class BeamGapReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int last = drawing.BeamStarts.Count - 1;
        double whole = drawing.BeamEnds[last] - drawing.BeamStarts[last];
        string found = "";
        for (int i = 0; i < 3; i++)
        {
            double width = drawing.BeamEnds[i] - drawing.BeamStarts[i];
            double less = Math.Round((whole - width) / Drawing.StaffSpace, 2);
            found += (found == "" ? "" : " ") + less;
        }
        return found;
    }
}

/// <summary>How high the foot of the number is over the lowest line, in staff spaces</summary>
class TupletNumberReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double height = drawing.Glyphs("triplet")[0].Y / Drawing.StaffSpace;
        return Math.Round(height, 2).ToString();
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
