using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>\shape, which moves the four points of the next slur, phrasing slur or tie</summary>
[TestFixture]
public class LunaCurveShapeTest : LunaTranslatorTest
{
    const string Shape = @"\shape #'((0 . 0) (0 . 1) (0 . 1) (0 . 0)) ";

    const string AsIn = ", as in " + Shape + "Slur: how far to the right and up its start, the two"
        + " points that pull it away from the notes and its end move, in spaces between staff"
        + " lines";

    const string NeedsPoints = @"1:11: a \shape needs four points and the name of a curve" + AsIn;

    static readonly Regex shape = new Regex(
        @"\.with_curve_shape\(Omission::(\w+), CurveShape::of\(\[([^\]]*)\]\)\)");

    [TestCase(Shape + "Slur c4( d)", "Slur (0, 0), (0, 100), (0, 100), (0, 0)")]
    [TestCase(@"\shape #'((-1 . .5) (+0.25 . -2.) (0 . 0) (3 . 4)) Slur c4( d)",
        "Slur (-100, 50), (25, -200), (0, 0), (300, 400)")]
    [TestCase(Shape + "Voice.Tie c4~ c", "Tie (0, 0), (0, 100), (0, 100), (0, 0)")]
    [TestCase(Shape + @"PhrasingSlur c4\( d\)",
        "PhrasingSlur (0, 0), (0, 100), (0, 100), (0, 0)")]
    [TestCase(Shape + @"Slur c4 d( e)", "")]
    [TestCase(Shape + @"Slur c4( d) e( f)", "Slur (0, 0), (0, 100), (0, 100), (0, 0)")]
    [TestCase(Shape + "Slur " + Shape + @"Tie c4~( c)",
        "Slur (0, 0), (0, 100), (0, 100), (0, 0); Tie (0, 0), (0, 100), (0, 100), (0, 0)")]
    public void PointsOfTheNextCurve(string music, string expected)
    {
        string found = "";
        foreach (Match match in shape.Matches(TranslateFile("music m { " + music + " }")))
        {
            found += (found == "" ? "" : "; ") + match.Groups[1].Value + " "
                + match.Groups[2].Value;
        }
        Assert.That(found, Is.EqualTo(expected));
    }

    [TestCase(@"\shape c4( d)", NeedsPoints)]
    [TestCase(@"\shape #'((0 . 0) (0 . 1)) Slur c4( d)", NeedsPoints)]
    [TestCase(@"\shape #'((0 . 0) (0 . 1) (0 . 1) (0 . 1001)) Slur c4( d)",
        "1:11: each point moves at most 1000 spaces" + AsIn)]
    [TestCase(Shape + "Beam c4( d)",
        @"1:11: a \shape is only supported for a Slur, a PhrasingSlur or a Tie, not for Beam")]
    [TestCase(Shape + @"Slur \grace d8( c4)",
        @"1:11: write this \shape after the grace notes: before them it is only for the first of"
            + " these, which is not supported yet")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
