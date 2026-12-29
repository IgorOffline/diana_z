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
            DrawScore(
                new SyllableReader("quarter stem up", 0),
                @"\new Staff { c'4 d' e' f' } \addlyrics { a b c d }"),
            Is.EqualTo("centered"));
    }

    private const string TwoVoices =
        @"\new Staff << \new Voice = ""up"" { \voiceOne c''2 d'' } \new Voice = ""down"" { \voiceTwo"
        + " c'4 d' e' f' } >>";

    // Also under a note of the second voice where the first one has none
    [Test]
    public void SyllableIsCenteredUnderTheNoteOfItsVoice()
    {
        Assert.That(
            DrawScore(
                new SyllableReader("quarter stem down", 1),
                TwoVoices + @" \new Lyrics \lyricsto ""down"" { b a }"),
            Is.EqualTo("centered"));
    }

    [TestCase(@" \new Lyrics \lyricsto ""up"" { a } \new Lyrics \lyricsto ""down"" { e }")]
    [TestCase(@" \new Lyrics \lyricsto ""down"" { a } \new Lyrics \lyricsto ""up"" { e }")]
    public void LyricsOfTwoVoicesAreInTheOrderTheyAreWritten(string lyrics)
    {
        Assert.That(
            DrawScore(new HeightReader("letter a", "letter e"), TwoVoices + lyrics),
            Is.EqualTo("over"));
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
        @"{ c'2( << { \voiceOne d'4) e' } \new Voice { \voiceTwo c'2 } >> \oneVoice }"
            + @" \addlyrics { a __ b }",
        "line to a note")]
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

    // The number of a verse is a space in front of its syllable, or of the note without one: under
    // the clef when it is short, so that no note moves, and else from the start of the staff
    [TestCase("a", "letter a", "note at 5.4")]
    [TestCase(@"\set stanza = ""b"" a", "letter a", "from 3.68, 1 in front, note at 5.4")]
    [TestCase(@"\set stanza = ""b"" _ a", "quarter stem down", "from 3.52, 1 in front, note at 5.4")]
    [TestCase(
        @"\set stanza = ""bbbbbbbbbbbbbbb"" a", "letter a", "from 0, 1 in front, note at 14.04")]
    public void NumberOfAVerseIsInFrontOfIt(string lyrics, string after, string expected)
    {
        Assert.That(
            DrawScore(
                new VerseNumberReader(after),
                @"\new Staff { c''4 d'' e'' f'' } \addlyrics { " + lyrics + " }"),
            Is.EqualTo(expected));
    }

    // Also when it comes later, or after a held syllable
    [TestCase(@"{ c''4 d'' e'' f'' } \addlyrics { m \set stanza = ""xxxxxx"" a }")]
    [TestCase(@"{ c''4( d'') e'' f'' } \addlyrics { m __ \set stanza = ""xxxxxx"" a }")]
    public void NumberOfAVerseMovesTheNotesApart(string staff)
    {
        Assert.That(
            DrawScore(new ApartReader("letter m", "letter x"), @"\new Staff " + staff),
            Is.EqualTo("apart"));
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
