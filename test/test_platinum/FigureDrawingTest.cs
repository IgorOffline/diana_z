using NUnit.Framework;

/// <summary>Figured bass at a staff</summary>
[TestFixture]
public class FigureDrawingTest : DrawingTest
{
    private const string Quarters = @"\new Staff { \clef treble b'4 b' b' b' }";

    // The figures of a stack are in rows, and each stack is at its note
    [TestCase("<6>4 <6 4> <7> r", "6(1) 6(2) 7(3), 4(2)")]
    [TestCase("<6 4 3>4 s <_ 5>", "6(1), 4(1) 5(3), 3(1)")]
    // Without lines the same figure is written again
    [TestCase("<6 4>4 <6 4>", "6(1) 6(2), 4(1) 4(2)")]
    // A line goes from a figure to the last one that is the same
    [TestCase(@"\bassFigureExtendersOn <6 4>4 <6 4> <6 5> <6 3>", "6(1) 1-4, 4(1) 1-2 5(3) 3(4)")]
    // One that goes on stays in its row, and new ones take the rows that are free
    [TestCase(@"\bassFigureExtendersOn <6 4>4 <4 3> <3 4>", "6(1) 3(2) 2-3, 4(1) 1-3")]
    [TestCase(@"\bassFigureExtendersOn <6 5 4>4 <4>", "6(1), 5(1), 4(1) 1-2")]
    // Of two that are the same, the upper one goes on
    [TestCase(@"\bassFigureExtendersOn <6 6>4 <6>", "6(1) 1-2, 6(1)")]
    // A silence, a \! or another sign ends the line
    [TestCase(@"\bassFigureExtendersOn <6>4 r <6>", "6(1) 6(3)")]
    [TestCase(@"\bassFigureExtendersOn <6>4 s <6>", "6(1) 6(3)")]
    [TestCase(@"\bassFigureExtendersOn <6>4 <6\!> <6>", "6(1) 6(2) 2-3")]
    [TestCase(@"\bassFigureExtendersOn <6>4 <6+> <6>", "6(1) 6(2) 6(3)")]
    [TestCase(@"\bassFigureExtendersOn <6>4 <6> \bassFigureExtendersOff <6>", "6(1) 1-2 6(3)")]
    public void FiguresAreInRows(string figures, string expected)
    {
        Assert.That(
            DrawScore(new FigureRowReader(), Quarters + @" \figures { " + figures + " }"),
            Is.EqualTo(expected));
    }

    // Figures may change while a note goes on, which makes room for them
    [Test]
    public void FiguresChangeInsideANote()
    {
        Assert.That(
            DrawScore(
                new OrderReader("letter 4", "letter 3", "letter 8"),
                @"\new Staff { b'2 b' } \figures { <4>4 <3> <8>2 }"),
            Is.EqualTo("in order"));
    }

    // Accidentals and a plus are in front of a number, and an accidental can be alone
    [TestCase("<6+>1", "sharp", "letter 6")]
    [TestCase("<6->1", "flat", "letter 6")]
    [TestCase("<6!>1", "natural", "letter 6")]
    [TestCase("<6[+]>1", "sharp", "letter 6")]
    [TestCase("<_+>2 <6>", "sharp", "letter 6")]
    public void AccidentalIsInFront(string figure, string first, string second)
    {
        Assert.That(
            DrawScore(
                new OrderReader(first, second),
                @"\new Staff { \clef treble b'2 b' } \figures { " + figure + " }"),
            Does.StartWith("in order"));
    }

    // Under everything at the staff
    [TestCase(@"\new Staff { \clef treble b'1 }")]
    [TestCase(@"\new Staff { \clef treble c'1\p }")]
    public void FiguresAreUnderTheStaff(string staff)
    {
        Assert.That(
            DrawScore(new UnderReader("letter 6"), staff + @" \figures { <6>1 }"),
            Is.EqualTo("under all"));
    }

    // Those before the first staff are over it, and others are between two staves
    [Test]
    public void FiguresAreOverTheFirstStaff()
    {
        Assert.That(
            DrawScore(new OverReader("letter 6"), @"\figures { <6>1 } \new Staff { c'1 }"),
            Is.EqualTo("over all"));
    }

    [Test]
    public void StaffUnderFiguresMovesDown()
    {
        Assert.That(
            DrawScore(
                new StaffDistanceReader(),
                @"\new Staff { d'1 } \figures { <6 4 3>1 } \new Staff { \clef bass d1 }"),
            Is.EqualTo("more than 9 spaces"));
    }
}
