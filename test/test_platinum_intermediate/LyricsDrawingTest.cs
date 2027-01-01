using NUnit.Framework;

/// <summary>Lyrics under and over a staff</summary>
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

    [TestCase("LEFT", "-0.11 spaces off")]
    [TestCase("RIGHT", "0.11 spaces off")]
    [TestCase("CENTER", "centered")]
    public void SyllableStartsOrEndsAtItsNote(string place, string expected)
    {
        Assert.That(
            DrawScore(
                new SyllableReader("quarter stem up", 0),
                @"\new Staff { c'4 d' e' f' } \addlyrics { \once \override"
                    + " LyricText.self-alignment-X = #" + place + " a b c d }"),
            Is.EqualTo(expected));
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
            DrawScore(new HeightReader.Builder()
                .Name("letter a")
                .Other("letter e")
                .Build(), TwoVoices + lyrics),
            Is.EqualTo("over"));
    }

    [Test]
    public void SecondVerseIsUnderTheFirst()
    {
        Assert.That(
            DrawScore(
                new HeightReader.Builder().Name("letter a").Other("letter e").Build(),
                @"\new Staff { c'4 d' e' f' } \addlyrics { a } \addlyrics { e }"),
            Is.EqualTo("over"));
    }

    // A hyphen is between the syllables of a word, and a line goes under the notes that a syllable
    // is held for, also into the next line, where a hyphen stays at the end of the line before
    [TestCase(@"{ c'4 d' e' f' } \addlyrics { a -- b c d }", "hyphen")]
    [TestCase(@"{ c'4( d' e') f' } \addlyrics { a __ b }", "line to a note")]
    [TestCase(@"{ c'4( d' e') f' } \addlyrics { a b }", "none")]
    [TestCase(
        @"{ c'4 d' e' f' } \addlyrics { a __ b c d }",
        "line to the end",
        Description = "a short one, up to the next syllable")]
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
    // the clef when it is short, so that no note moves, and otherwise from the start of the staff
    [TestCase("a", "letter a", "note at 6.7")]
    [TestCase(@"\set stanza = ""b"" a", "letter a", "from 4.93, 1 in front, note at 6.7")]
    [TestCase(
        @"\set stanza = ""b"" _ a", "quarter stem down", "from 4.82, 1 in front, note at 6.7")]
    [TestCase(
        @"\set stanza = ""bbbbbbbbbbbbbbb"" a", "letter a", "from 0, 1 in front, note at 14.09")]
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
            DrawScore(new ApartReader.Builder()
                .First("letter m")
                .Second("letter x")
                .Build(), @"\new Staff " + staff),
            Is.EqualTo("apart"));
    }

    [Test]
    public void LongSyllableMovesTheNotesApart()
    {
        Assert.That(
            DrawScore(
                new ApartReader.Builder().First("letter m").Second("letter x").Build(),
                @"\new Staff { c'8 d' e' f' g'2 } \addlyrics { mmmmmm x y z w }"),
            Is.EqualTo("apart"));
    }

    // There is no hyphen where the syllables of a word are right next to each other
    [TestCase("a -- b c d", "hyphen")]
    [TestCase("mmmm -- mmmm c d", "none")]
    public void HyphenIsOnlyWhereItFits(string lyrics, string expected)
    {
        Assert.That(
            DrawScore(
                new LyricsLineReader(),
                @"\new Staff { c'4 d' e' f' } \addlyrics { " + lyrics + " }"),
            Is.EqualTo(expected));
    }

    // Long syllables are under the notes of other staves, and over those of other verses
    [TestCase(@"\addlyrics { a b }", Description = "short")]
    [TestCase(@"\addlyrics { mmmmm b }", Description = "a long one")]
    [TestCase(@"\addlyrics { mmmmm b } \addlyrics { a mmmmm }", Description = "two verses")]
    public void LongSyllableMovesOnlyItsOwnVerse(string lyrics)
    {
        Assert.That(
            DrawScore(
                new NoteRoomReader("quarter stem down"),
                @"\new Staff { c'2 c' } " + lyrics + @" \new Staff { d''4 d'' d'' d'' }"),
            Is.EqualTo("2174"));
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

    private const string Over =
        @"\new Lyrics = ""top"" \new Staff \new Voice = ""v"" { g''4 d'' e'' f'' } ";

    // Lyrics in front of a staff are over it, also over a high note and over other lyrics
    [TestCase("letter e", "quarter stem down", "over")]
    [TestCase("letter e", "letter a", "over")]
    [TestCase("letter a", "quarter stem down", "under")]
    public void LyricsInFrontOfAStaffAreOverIt(string name, string other, string expected)
    {
        Assert.That(
            DrawScore(
                new HeightReader.Builder().Name(name).Other(other).Build(),
                Over + @"\addlyrics { a } \context Lyrics = ""top"" \lyricsto ""v"" { e }"),
            Is.EqualTo(expected));
    }

    [Test]
    public void LyricsOverAStaffKeepTheirOrder()
    {
        Assert.That(
            DrawScore(
                new HeightReader.Builder().Name("letter a").Other("letter e").Build(),
                @"\new Lyrics \lyricmode { a1 } \new Lyrics \lyricmode { e1 } \new Staff { c'1 }"),
            Is.EqualTo("over"));
    }

    // A syllable with a length is under the note at its time, and has room between two notes
    [TestCase(@"a4 b c d")]
    [TestCase(@"a8 b mmmmmmm4 c2")]
    public void SyllableWithALengthIsUnderTheNoteThen(string syllables)
    {
        Assert.That(
            DrawScore(
                new SyllableReader("quarter stem up", 0),
                @"\new Staff { c'4 d' e' f' } \new Lyrics \lyricmode { " + syllables + " }"),
            Is.EqualTo("centered"));
    }

    [TestCase(@"\new Staff { c'1 d' }", "m4 m x x m1")]
    [TestCase(@"\new Staff { r1 d' }", "m8 mmmm4. xxxx2 m1")]
    [TestCase(@"\new Staff { R1 d' }", "mmm2 xxx m1")]
    [TestCase(@"\new Staff { \repeat percent 2 { c'1 } }", "s1 mmm2 xxx")]
    public void SyllablesInOneNoteAreApart(string staff, string syllables)
    {
        Assert.That(
            DrawScore(
                new ApartReader.Builder().First("letter m").Second("letter x").Build(),
                staff + @" \new Lyrics \lyricmode { " + syllables.Replace(" m1", "") + " }"),
            Is.EqualTo("apart"));
    }

    // Hyphens and lines go on for a \melisma and under its rests, and a hyphen fits in one note
    [TestCase(@"{ c'4\melisma d' e'\melismaEnd f' } \addlyrics { a __ b }", "line to a note")]
    [TestCase(@"{ c'4\melisma r e'\melismaEnd f' } \addlyrics { a __ b }", "line to a note")]
    [TestCase(
        @"{ c'2\melisma e' R1 d'4\melismaEnd f' g'2 } \addlyrics { a __ b }",
        "line to a note")]
    [TestCase(@"{ c'1 } \new Lyrics \lyricmode { a2 -- b __ }", "hyphen")]
    public void HyphensAndLinesOfMoreLyrics(string staff, string expected)
    {
        Assert.That(
            DrawScore(new LyricsLineReader(), @"\new Staff " + staff),
            Is.EqualTo(expected));
    }

    // The same under another staff than that of the voice, whose notes start at other places
    [TestCase("c'4( d') e'2", "c'1", "line to a note")]
    [TestCase("c'2( d'4) e'", "r4 g'2 r4", "line to a note")]
    [TestCase("c'2( e'2 \\break d'4) e'2.", "R1 R1", "line to the end, line to a note")]
    public void LinesUnderAnotherStaff(string sung, string staff, string expected)
    {
        Assert.That(
            DrawScore(
                new LyricsLineReader(),
                @"\new Staff \new Voice = ""a"" { " + sung + @" } \new Staff { " + staff
                    + @" } \new Lyrics \lyricsto ""a"" { a __ b }"),
            Is.EqualTo(expected));
    }
}
