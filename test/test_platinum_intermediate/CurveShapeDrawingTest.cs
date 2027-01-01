using NUnit.Framework;

/// <summary>Slurs and ties whose points the music moves</summary>
[TestFixture]
public class CurveShapeDrawingTest : DrawingTest
{
    // In staff spaces: the middle gets three quarters of the way with the two inner points
    [TestCase("", "from 2.9 to 4.4, 1.1")]
    [TestCase("(0 . 1) (0 . 1) (0 . 1) (0 . 1)", "from 3.9 to 5.4, 1.1")]
    [TestCase("(0 . 0) (0 . 2) (0 . 2) (0 . 0)", "from 2.9 to 4.4, 2.6")]
    [TestCase("(0 . 0) (0 . -4) (0 . -4) (0 . 2)", "from 2.9 to 6.4, -2.6")]
    public void SlurWithMovedPoints(string points, string expected)
    {
        string shape = points == "" ? "" : @"\shape #'(" + points + ") Slur ";
        Assert.That(
            Draw(new SlurEndReader(), CMajor, "4/4", shape + "d4( e f g)"), Is.EqualTo(expected));
    }

    // Of a chord only the first tie as it is written, and only up to the end of a line
    [TestCase("c4~ c", "0 ties, 1 moved")]
    [TestCase("<c e g>2~ q", "2 ties, 1 moved")]
    [TestCase("c1~ c4~ c", "1 ties, 1 moved")]
    [TestCase(@"c1~ \break c", "1 ties, 1 moved")]
    public void TieWithMovedPoints(string notes, string expected)
    {
        string shape = @"\shape #'((0 . 2) (0 . 2) (0 . 2) (0 . 2)) Tie ";
        Assert.That(
            Draw(new MovedTieReader(), CMajor, "4/4", shape + notes), Is.EqualTo(expected));
    }

    [TestCase("<g c e>2~ q", "from 12.7")]
    [TestCase("<c e g>2~ q", "from 9.77")]
    public void FirstTieOfAChordMoves(string notes, string expected)
    {
        string shape = @"\shape #'((0 . 9) (0 . 9) (0 . 9) (0 . 9)) Tie ";
        Assert.That(
            Draw(new SlurEndReader(), CMajor, "4/4", shape + notes), Does.StartWith(expected));
    }
}

/// <summary>How many ties are as usual, and how many have a shape of their own</summary>
class MovedTieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return drawing.Ties.Count + " ties, " + drawing.Slurs.Count + " moved";
    }
}
