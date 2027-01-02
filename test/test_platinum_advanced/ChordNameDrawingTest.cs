using NUnit.Framework;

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

    [TestCase(@"\chords { c4 d e f } \new Staff { c'4 d' e' f' }", "letter E", 2)]
    [TestCase(@"\chords { c2 r4 f } \new Staff { c'4 d' e' f' }", "letter F", 3)]
    public void ChordNameStartsAtItsNote(string staves, string letter, int note)
    {
        Assert.That(
            DrawScore(new ChordStartReader(letter, note), staves),
            Is.EqualTo("at its note"));
    }

    // The names go on after the music of their staff has ended, and may start inside a note then
    [TestCase(@"\chords { c2 e4 f } \new Staff { c'2 } \new Staff { c'4 d' e' f' }", "letter F", 3)]
    [TestCase(
        @"\new Staff { c'2 } \chords { c2 e4 f } \new Staff { c'4 d' e' f' }", "letter E", 2)]
    [TestCase(
        @"\new Staff { c'4 d' e' f' } \new Staff { c'2 } \chords { c2 e4 f }", "letter F", 3)]
    public void ChordNameIsThereAfterItsStaff(string staves, string letter, int note)
    {
        Assert.That(
            DrawScore(new ChordStartReader(letter, note), staves),
            Is.EqualTo("at its note"));
    }

    [TestCase(@"\chords { c1 f2 g e1 }", "1 letter C, 1 letter F, 1 letter G, 1 letter E")]
    [TestCase(@"\chords { c1 f g } \chords { a1 b2 d e1 }",
        "1 letter C, 1 letter F, 1 letter G, 1 letter A, 1 letter B, 1 letter D, 1 letter E")]
    public void AllNamesAfterTheStaffAreThere(string chords, string expected)
    {
        Assert.That(
            DrawScore(
                new CountReader(expected),
                chords + @" \new Staff { c'1 } \new Staff { c'1 c' \break c' }"),
            Is.EqualTo(expected));
    }

    // The note after a long name moves over, so that the names do not touch
    [Test]
    public void LongNameMakesRoom()
    {
        Assert.That(
            DrawScore(
                new ApartReader.Builder().First("letter s").Second("letter D").Build(),
                @"\chords { c4:7sus4 d } \new Staff { c'4 d' e' f' }"),
            Is.EqualTo("apart"));
    }

    // An accidental comes after its letter, and a quality after that; what follows is smaller
    // and higher, and a bass after a slash
    [TestCase(@"\chords { fis1:m }", "letter F", "sharp", "letter m")]
    [TestCase(@"\chords { bes1:m7.5- }", "letter B", "flat", "chord half diminished")]
    [TestCase(@"\chords { e1:dim7 }", "letter E", "chord diminished", "letter 7")]
    [TestCase(@"\chords { c1:maj7/e }", "letter C", "chord major seventh", "letter /", "letter E")]
    [TestCase(@"\chords { c1:7.9- }", "letter C", "letter 7", "flat", "letter 9")]
    [TestCase(@"\chords { c1:sus4.9- }", "letter C", "letter 4", "letter a", "flat", "letter 9")]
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
    [TestCase(@"\chords { g1:7.9- }", "letter 9", "letter G")]
    public void RaisedIsSmallerAndHigher(string chords, string name, string root)
    {
        Assert.That(
            DrawScore(new RaisedReader.Builder()
                .Name(name)
                .Other(root)
                .Build(), chords + @" \new Staff { c'1 }"),
            Is.EqualTo("smaller, higher"));
    }

    [Test]
    public void SkipHasNoName()
    {
        Assert.That(
            DrawScore(
                new OrderReader("letter C", "letter E"),
                @"\chords { c2 s4 e } \new Staff { c'4 d' e' f' }"),
            Does.StartWith("in order"));
    }

    [TestCase(@"\new Staff { d'1 } \new Staff { \clef bass d1 }", "9 spaces")]
    [TestCase(
        @"\new Staff { d'1 } \chords { c1 } \new Staff { \clef bass d1 }",
        "more than 9 spaces")]
    public void StaffUnderChordNamesMovesDown(string staves, string expected)
    {
        Assert.That(DrawScore(new StaffDistanceReader(), staves), Is.EqualTo(expected));
    }

    // Those after the last staff are under it, and under its lyrics
    [TestCase(@"\new Staff { c'1 } \chords { g1 }", "under all")]
    [TestCase(@"\new Staff { a4-> b\fermata c d } \chords { g1 }", "under all")]
    public void ChordNameIsUnderTheLastStaff(string staves, string expected)
    {
        Assert.That(DrawScore(new UnderReader("letter G"), staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"\chords { a1 } \chords { g1 } \new Staff { c'1 }",
        "letter A", "letter G", "2.5 over")]
    [TestCase(
        @"\new Staff { c'1 } \chords { a1 } \chords { g1 }",
        "letter A", "letter G", "2.5 over")]
    [TestCase(
        @"\new Staff { c'1 } \addlyrics { b } \chords { g1 }",
        "letter b", "letter G", "over")]
    public void LinesOfNamesAreInOrder(string staves, string upper, string lower, string expected)
    {
        Assert.That(DrawScore(new LineOrderReader.Builder()
            .Upper(upper)
            .Lower(lower)
            .Build(), staves), Does.EndWith(expected));
    }

    // Do and Re are names too, with their accidentals after them
    [TestCase(@"\chords { \italianChords cis1:m }", "letter D", "letter o", "sharp", "letter m")]
    [TestCase(
        @"\chords { \germanChords b1:7/dis }",
        "letter H", "letter 7", "letter /", "letter i")]
    [TestCase(
        @"\new ChordNames { <c e gis b>1 }",
        "letter C", "chord major seventh", "sharp", "letter 5")]
    public void NamesOfOtherCountriesAreInOrder(string chords, params string[] names)
    {
        Assert.That(
            DrawScore(new OrderReader(names), chords + @" \new Staff { c'1 }"),
            Does.StartWith("in order"));
    }
}
