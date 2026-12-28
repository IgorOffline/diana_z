using NUnit.Framework;

/// <summary>Lyrics under a staff</summary>
[TestFixture]
public class LyricsDrawingTest : DrawingTest
{
    // Under everything on the staff, also a low note, with each syllable centered under its note
    [TestCase(@"\new Staff { c'4 d' e' f' } \addlyrics { a b c d }")]
    [TestCase(@"\new Staff { g,4 d' e' f' } \addlyrics { a b c d }")]
    public void LyricsAreUnderTheStaff(string staves)
    {
        Assert.That(DrawScore(new UnderReader("letter a"), staves), Is.EqualTo("under all"));
    }

    [Test]
    public void SyllableIsCenteredUnderItsNote()
    {
        Assert.That(
            DrawScore(new SyllableReader(), @"\new Staff { c'4 d' e' f' } \addlyrics { a b c d }"),
            Is.EqualTo("centered"));
    }

    // Each verse is under the one before it
    [Test]
    public void SecondVerseIsUnderTheFirst()
    {
        Assert.That(
            DrawScore(
                new HeightReader("letter a", "letter e"),
                @"\new Staff { c'4 d' e' f' } \addlyrics { a } \addlyrics { e }"),
            Is.EqualTo("over"));
    }

    // A hyphen is between the syllables of a word, and a line goes under the notes that a syllable
    // is held for, also into the next line, where a hyphen stays at the end of the line before
    [TestCase(@"{ c'4 d' e' f' } \addlyrics { a -- b c d }", "hyphen")]
    [TestCase(@"{ c'4( d' e') f' } \addlyrics { a __ b }", "line to a note")]
    [TestCase(@"{ c'4( d' e') f' } \addlyrics { a b }", "none")]
    [TestCase(
        @"{ c'4 d' e' f'( \break e') d' c'2 } \addlyrics { a b c -- d __ e f }",
        "hyphen, line to the end, line to a note")]
    [TestCase(
        @"{ c'4 d' e' f' \break e' d' c'2 } \addlyrics { a b c d -- e f g }",
        "hyphen at the end")]
    public void HyphensAndLines(string staff, string expected)
    {
        Assert.That(
            DrawScore(new LyricsLineReader(), @"\new Staff " + staff),
            Is.EqualTo(expected));
    }

    // The notes move apart for a long syllable
    [Test]
    public void LongSyllableMovesTheNotesApart()
    {
        Assert.That(
            DrawScore(
                new ApartReader("letter m", "letter x"),
                @"\new Staff { c'8 d' e' f' g'2 } \addlyrics { mmmmmm x y z w }"),
            Is.EqualTo("apart"));
    }

    // One verse fits between two staves, and the staff under more of them moves down
    [TestCase(@"\new Staff { d'1 } \new Staff { \clef bass d1 }", "9 spaces")]
    [TestCase(@"\new Staff { d'1 } \addlyrics { a } \new Staff { \clef bass d1 }", "9 spaces")]
    [TestCase(
        @"\new Staff { d'1 } \addlyrics { a } \addlyrics { b } \new Staff { \clef bass d1 }",
        "more than 9 spaces")]
    public void StaffUnderLyricsMovesDown(string staves, string expected)
    {
        Assert.That(DrawScore(new StaffDistanceReader(), staves), Is.EqualTo(expected));
    }
}
