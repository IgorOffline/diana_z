using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Fingers, strings and letters beside the heads of a chord, the brackets that tuplets
/// have by a rule, and the styles of heads</summary>
[TestFixture]
public class FingerPlaceDrawingTest : DrawingTest
{
    const string Left = @"\set fingeringOrientations = #'(left) ";

    const string Right = @"\set fingeringOrientations = #'(right) ";

    // In front of the accidentals and after the dots, in one column
    [TestCase(Left + "<c-1 e-3 g-4>4 r r2", "1+3+4 head+head+head")]
    [TestCase(Left + "<cis-1 e-3>4 r r2", "1+3 sharp head+head")]
    [TestCase(Left + "<cis-1 eis-3 gis>4 r r2", "1+3 sharp sharp sharp head+head+head")]
    [TestCase(Right + "<c-1 e-3>4. r8 r2", "head+head dot+dot 1+3")]
    [TestCase(Right + "<c-1 d-3>4 r r2", "head head 1+3")]
    [TestCase(Left + @"<c-1 e-3>4\arpeggio r r2", "wave 1+3 head+head")]
    [TestCase(
        @"\set fingeringOrientations = #'(down left) <c-1 e-3 g-4>4 r r2",
        "3+4 1+head+head+head")]
    // From the heads outward the finger, the letter and the string
    [TestCase(
        Right + @"\set stringNumberOrientations = #'(right) <c-1\3\rightHandFinger 1>4 r r2",
        "head 1 p 3")]
    [TestCase(
        Left + @"\set stringNumberOrientations = #'(left)"
            + @" \set strokeFingerOrientations = #'(left) <c-1\3\rightHandFinger 1>4 r r2",
        "3 p 1 head")]
    // In front of the accidentals of all voices, and beside each other where they would touch
    [TestCase(
        @"<< { " + Left + @"<cis'-1>4 r r2 } \\ { <cis,>4 r r2 } >>",
        "1 sharp+sharp head+head")]
    [TestCase(
        @"<< { " + Left + @"<g-1>4 r r2 } \\ { " + Left + @"<c-2>4 r r2 } >>",
        "2+1 head+head")]
    [TestCase(
        @"<< { " + Left + @"<e-1>4 r r2 } \\ { " + Left + @"<d-2>4 r r2 } >>",
        "2 1 head head")]
    [TestCase(Left + @"\grace <cis-1 e-3>8 g4 r r2", "1+3 sharp head+head head")]
    public void SignsBesideTheHeads(string notes, string expected)
    {
        Assert.That(Draw(new RowReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // One a third above the other has room; those of a second move apart
    [TestCase(Left + "<c-1 f-3>4 r r2", "1.5")]
    [TestCase(Left + "<c-1 d-3>4 r r2", "1.2")]
    [TestCase(Left + "<c-1 c'-3>4 r r2", "3.5")]
    public void FingersInAColumnDoNotTouch(string notes, string expected)
    {
        Assert.That(Draw(new ApartInColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("##t", Triplet + "d8 d d } r2.", "bracket")]
    [TestCase("##t", Triplet + "d4 d d } r2", "bracket")]
    [TestCase("##f", Triplet + "d8 d d } r2.", "no bracket")]
    [TestCase("##f", Triplet + "d4 d d } r2", "no bracket")]
    [TestCase("#'if-no-beam", Triplet + "d8 d d } r2.", "no bracket")]
    [TestCase("#'if-no-beam", Triplet + "d4 d d } r2", "bracket")]
    [TestCase("#'if-no-beam", Triplet + "d8[ d d } d d] r2", "no bracket",
        Description = "the beam goes on")]
    [TestCase("#'if-no-beam", Triplet + "r8 d d } r2.", "bracket", Description = "a rest in it")]
    [TestCase("#'if-no-beam", Triplet + "d4 d8 } r2.", "bracket")]
    public void BracketsOfTuplets(string rule, string notes, string expected)
    {
        string music = @"\override TupletBracket.bracket-visibility = " + rule + " " + notes;
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // Only a breve is square
    [TestCase("longa head", @"\override NoteHead.style = #'baroque d\breve", 1)]
    [TestCase("longa head", @"\once \override NoteHead.style = #'neomensural <d f>\breve", 2)]
    [TestCase("double whole", @"\override NoteHead.style = #'baroque d\breve", 0)]
    [TestCase("whole head", @"\override NoteHead.style = #'baroque d1 d", 2)]
    [TestCase("half head", @"\override NoteHead.style = #'baroque d2 d d1", 2)]
    [TestCase("circled cross", @"\override NoteHead.style = #'xcircle d2 d d1", 3)]
    [TestCase("hollow triangle", @"\override NoteHead.style = #'triangle d2 d d1", 3)]
    [TestCase("filled diamond", @"\override NoteHead.style = #'harmonic-mixed d4 d d2 d1", 2)]
    public void StylesOfHeads(string glyph, string notes, int expected)
    {
        Assert.That(
            Draw(new CountReader("1 " + glyph), CMajor, "4/2", notes),
            Is.EqualTo(expected + " " + glyph));
    }
}

/// <summary>What is at the first notes, from left to right, with a + between those over each other
/// </summary>
class RowReader : IDrawingReader
{
    static readonly string[] heads = { "quarter stem up", "quarter stem down" };

    static readonly string[] others = { "head", "sharp", "natural" };

    public string Read(Drawing drawing)
    {
        List<KeyValuePair<double[], string>> all = new List<KeyValuePair<double[], string>>();
        foreach (string name in heads) Add(all, drawing, name, "head");
        foreach (string name in others) Add(all, drawing, name, name);
        Add(all, drawing, "dot", "dot");
        Add(all, drawing, "letter p", "p");
        for (int finger = 1; finger <= 5; finger++)
        {
            Add(all, drawing, "finger " + finger, finger + "");
        }
        foreach (Arpeggio wave in drawing.Arpeggios)
        {
            all.Add(new KeyValuePair<double[], string>(new double[] { wave.X, 0 }, "wave"));
        }
        all.Sort(Compare);
        string row = "";
        double last = double.NegativeInfinity;
        foreach (KeyValuePair<double[], string> one in all)
        {
            bool isOver = Math.Abs(one.Key[0] - last) < Near;
            row += (row == "" ? "" : isOver ? "+" : " ") + one.Value;
            last = one.Key[0];
        }
        return row;
    }

    // Digits in one column are not all as wide
    const double Near = 60;

    static void Add(
        List<KeyValuePair<double[], string>> all, Drawing drawing, string glyph, string name)
    {
        foreach (Glyph one in drawing.Glyphs(glyph))
        {
            all.Add(new KeyValuePair<double[], string>(new double[] { one.X, one.Y }, name));
        }
    }

    static int Compare(
        KeyValuePair<double[], string> one, KeyValuePair<double[], string> other)
    {
        bool isOver = Math.Abs(one.Key[0] - other.Key[0]) < Near;
        int place = isOver ? 1 : 0;
        return one.Key[place].CompareTo(other.Key[place]);
    }
}

/// <summary>How far the 3 is over the 1, in staff spaces</summary>
class ApartInColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double lower = drawing.Glyphs("finger 1")[0].Y;
        double upper = drawing.Glyphs("finger 3")[0].Y;
        return Drawing.Spaces(upper - lower);
    }
}
