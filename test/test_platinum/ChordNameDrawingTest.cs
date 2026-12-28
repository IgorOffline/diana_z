using NUnit.Framework;

/// <summary>Chord names over a staff</summary>
[TestFixture]
public class ChordNameDrawingTest : DrawingTest
{
    // Over everything on the staff, also a high note and what is over it
    [TestCase(@"\chords { g1 } \new Staff { c'1 }")]
    [TestCase(@"\chords { g1 } \new Staff { a''4-> b''\fermata c''' d''' }")]
    public void ChordNameIsOverTheStaff(string staves)
    {
        Assert.That(DrawScore(new OverReader("letter G"), staves), Is.EqualTo("over all"));
    }

    // Each starts where the head of its note does
    [TestCase(@"\chords { c4 d e f } \new Staff { c'4 d' e' f' }", "letter E", 2)]
    [TestCase(@"\chords { c2 r4 f } \new Staff { c'4 d' e' f' }", "letter F", 3)]
    public void ChordNameStartsAtItsNote(string staves, string letter, int note)
    {
        Assert.That(
            DrawScore(new ChordStartReader(letter, note), staves),
            Is.EqualTo("at its note"));
    }

    // The note after a long name moves over, so that the names do not touch
    [Test]
    public void LongNameMakesRoom()
    {
        Assert.That(
            DrawScore(
                new ApartReader("letter s", "letter D"),
                @"\chords { c4:7sus4 d } \new Staff { c'4 d' e' f' }"),
            Is.EqualTo("apart"));
    }

    // An accidental comes after its letter, and a quality after that; what follows is smaller
    // and higher, and a bass after a slash
    [TestCase(@"\chords { fis1:m }", "letter F", "sharp", "letter m")]
    [TestCase(@"\chords { bes1:m7.5- }", "letter B", "flat", "chord half diminished")]
    [TestCase(@"\chords { e1:dim7 }", "letter E", "chord diminished", "letter 7")]
    [TestCase(@"\chords { c1:maj7/e }", "letter C", "chord major seventh", "letter /", "letter E")]
    [TestCase(@"\chords { r1 }", "letter N", "letter C")]
    public void ChordNameIsInOrder(string chords, params string[] names)
    {
        Assert.That(
            DrawScore(new OrderReader(names), chords + @" \new Staff { c'1 }"),
            Does.StartWith("in order"));
    }

    [TestCase(@"\chords { g1:7 }", "letter 7", "letter G")]
    [TestCase(@"\chords { d1:sus4 }", "letter s", "letter D")]
    [TestCase(@"\chords { b1:dim }", "chord diminished", "letter B")]
    public void RaisedIsSmallerAndHigher(string chords, string name, string root)
    {
        Assert.That(
            DrawScore(new RaisedReader(name, root), chords + @" \new Staff { c'1 }"),
            Is.EqualTo("smaller, higher"));
    }

    // A skip has no name
    [Test]
    public void SkipHasNoName()
    {
        Assert.That(
            DrawScore(
                new OrderReader("letter C", "letter E"),
                @"\chords { c2 s4 e } \new Staff { c'4 d' e' f' }"),
            Does.StartWith("in order"));
    }

    // The staff under chord names moves down
    [TestCase(@"\new Staff { d'1 } \new Staff { \clef bass d1 }", "9 spaces")]
    [TestCase(
        @"\new Staff { d'1 } \chords { c1 } \new Staff { \clef bass d1 }",
        "more than 9 spaces")]
    public void StaffUnderChordNamesMovesDown(string staves, string expected)
    {
        Assert.That(DrawScore(new StaffDistanceReader(), staves), Is.EqualTo(expected));
    }
}
