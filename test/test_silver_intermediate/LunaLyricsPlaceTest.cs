using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Lyrics that are not at the staff over them, each \time and \partial among syllables,
/// and other places of \addlyrics and \lyrics</summary>
[TestFixture]
public class LunaLyricsPlaceTest : LunaTranslatorTest
{
    private const string Staff = @"\new Staff { c'1 } ";
    private const string Affinity = @"\override VerticalAxisGroup.staff-affinity = ";

    [TestCase("#CENTER", "0 0 Middle")]
    [TestCase("#0", "0 0 Middle")]
    [TestCase("#DOWN", "0 0 Lower")]
    [TestCase("#UP", "")]
    public void SideOfLyrics(string side, string expected)
    {
        Assert.That(
            Places(
                Staff + @"\new Lyrics \with { " + Affinity + side + @" } { \lyricmode { la1 } } "
                    + Staff),
            Is.EqualTo(expected));
    }

    // Each has its place among the verses of its staff; over the top staff there is no other one
    [TestCase(
        Staff + @"\new Lyrics \lyricmode { la1 } \new Lyrics = ""low"" \with { " + Affinity
            + @"#DOWN } \lyricmode { la1 } " + Staff,
        "0 1 Lower")]
    [TestCase(
        @"\new Lyrics \with { " + Affinity + @"#CENTER } \lyricmode { la1 } " + Staff, "")]
    public void PlaceAmongVerses(string staves, string expected)
    {
        Assert.That(Places(staves), Is.EqualTo(expected));
    }

    private string Places(string staves)
    {
        string rust = Answer("score s << " + staves + " >>");
        Assert.That(rust, Does.Contain("lyrics_places: "));
        Match place = Regex.Match(
            rust, @"LyricsPlace \{ staff: (\d+), verse: (\d+), side: LyricsSide::(\w+) \}");
        return string.Join(
            " ", place.Groups[1].Value, place.Groups[2].Value, place.Groups[3].Value).Trim();
    }

    [Test]
    public void SideThatIsNone()
    {
        Assert.That(
            TranslateScore(
                Staff + @"\new Lyrics \with { " + Affinity + @"#LEFT } \lyricmode { a1 }"),
            Is.EqualTo(
                "1:51: lyrics are at the staff over them with #UP, at the one under them with"
                    + @" #DOWN, or in the middle with #CENTER, as in \override"
                    + " VerticalAxisGroup.staff-affinity = #CENTER"));
    }

    private const string Pickup = @"\new Staff { \time 3/4 \partial 4 c'4 d'2. \time 2/4 e'2 } ";

    // They change nothing where the music has the same ones
    [TestCase(@"\time 3/4 \partial 4 la4 la2. \time 2/4 lo2")]
    [TestCase(@"\partial4 la4 \partial 2. la2. \time 2 / 4 lo2")]
    [TestCase("la4 la2. lo2")]
    public void TimesOfTheMusic(string lyrics)
    {
        string inThree = "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 3, beat:"
            + " Duration::Quarter, groups: &[] }, pickup:"
            + " Some(Length::new(Duration::Quarter, 0)), ";
        Assert.That(
            TranslateScore(Pickup + @"\new Lyrics \lyricmode { " + lyrics + " }"),
            Does.StartWith(inThree + "C4 Quarter sings 'la', D4 Half. sings 'la', "));
    }

    [TestCase(@"\time 4/4 la4",
        @"a \time in lyrics only says again what the music has there, which is a \time 3/4: write"
            + " this one in a staff")]
    [TestCase(@"la4 la2 \time 3/4 la4",
        @"a \time in lyrics only says again what the music has there, which is no start of a bar:"
            + " write this one in a staff")]
    [TestCase(@"\partial 2 la4",
        @"a \partial in lyrics only says again how much is left of the bar in the music, and a bar"
            + " does not end that much later there: write it in a staff")]
    public void OtherTimes(string lyrics, string expected)
    {
        Assert.That(
            TranslateScore(Pickup + @"\new Lyrics \lyricmode { " + lyrics + " }"),
            Does.EndWith(expected));
    }

    private const string InC = "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental:"
        + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
        + " Duration::Quarter, groups: &[] }, pickup: None, ";

    [TestCase(@"\new Staff { \new Voice { c'2 d' } \addlyrics { la lo } }",
        "C4 Half sings 'la', D4 Half sings 'lo'")]
    [TestCase(@"\new Staff { \new Voice { c'2 d' } \addlyrics { la lo } \addlyrics { a b } }",
        "C4 Half sings 'la' sings 2 'a', D4 Half sings 'lo' sings 2 'b'")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c'2 d' } \new Lyrics \lyricsto ""a"" << \lyrics { la lo }"
            + @" \lyrics { a b } >>",
        "C4 Half sings 'la' sings 2 'a', D4 Half sings 'lo' sings 2 'b'")]
    public void VersesInOtherPlaces(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(InC + expected));
    }

    // A \new NullVoice has the notes that are sung, and is neither drawn nor heard
    [TestCase("c'2 d'", "la lo", "C4 Quarter sings 'la', D4 Quarter, E4 Half sings 'lo'")]
    [TestCase("c'4( d') e'2", "la lo", "C4 Quarter sings 'la', D4 Quarter, E4 Half sings 'lo'")]
    public void UnseenVoice(string notes, string lyrics, string expected)
    {
        Assert.That(
            TranslateScore(
                @"\new Staff << \new Voice { c'4 d' e'2 } \new NullVoice = ""n"" { " + notes
                    + @" } \new Lyrics \lyricsto ""n"" { " + lyrics + " } >>"),
            Is.EqualTo(InC + expected));
    }

    private const string NullPlace = @"a \new NullVoice has a name, and is between the << >> of a"
        + @" staff with a voice that can be seen, as in \new Staff << { c'4 d' } \new NullVoice ="
        + @" ""words"" { c'2 } >> \new Lyrics \lyricsto ""words"" { la }";

    [TestCase(@"\new Staff { \new NullVoice = ""n"" { c'1 } }", "1:30: " + NullPlace)]
    [TestCase(@"\new Staff << { c'1 } \new NullVoice { c'1 } >>", "1:39: " + NullPlace)]
    [TestCase(
        @"\new Staff << { c'1 } \new NullVoice = ""n"" { c'1 } \new NullVoice = ""n"" { c'1 } >>"
            + @" \new Lyrics \lyricsto ""n"" { la }",
        @"1:80: the \new NullVoice on line 1 is ""n"" already: each needs a name of its own")]
    [TestCase(
        @"\new Staff << { c'1 } \new NullVoice = ""n"" { c'1 c' } >> \new Lyrics \lyricsto ""n"" {"
            + " la la }",
        "1:69: the staff that these lyrics are at ends before they do: fill it up with rests, or"
            + " with s for silence")]
    public void MistakesWithUnseenVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
