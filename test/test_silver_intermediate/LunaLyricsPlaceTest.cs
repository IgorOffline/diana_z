using NUnit.Framework;

namespace Diana.Test;

/// Lyrics for a voice inside the music of a staff, or for one of another staff
[TestFixture]
public class LunaLyricsPlaceTest : LunaTranslatorTest
{
    // What another staff sings has the same places as syllables with lengths of their own
    [TestCase(@"c''4 d'' e'' f''", @"c'2 d'", "la le li lo", "la4 le li lo")]
    [TestCase(@"c''4 r e''2", @"c'1", @"\set stanza = #""1."" #""la"" -- le",
        @"\set stanza = ""1."" la2 -- le")]
    [TestCase(@"c''4 r e''2", @"c'1", @"\set stanza = ""1."" la -- le",
        @"\set stanza = ""1."" la2 -- le")]
    [TestCase(@"c''4( d'') e''2", @"r2 c'2", "la le", "la2 le")]
    [TestCase(@"c''8 d'' e''4 f''2", @"c'2 d'", "la _ le lo", "la8 _ le4 lo2")]
    public void ForAnotherStaff(string sung, string staff, string lyrics, string timed)
    {
        string staves =
            @"\new Staff \new Voice = ""a"" { " + sung + @" } \new Staff { " + staff + " }";
        CheckSame(
            staves + @" \new Lyrics \lyricsto ""a"" { " + lyrics + " }",
            staves + @" \new Lyrics \lyricmode { " + timed + " }");
    }

    // Over the first staff, for the voice of the second one
    [Test]
    public void OverAnotherStaff()
    {
        const string Staves =
            @" \new Staff { c''1 } \new Staff \new Voice = ""a"" { c'2 d' }";
        CheckSame(
            @"\new Lyrics = ""top""" + Staves
                + @" \context Lyrics = ""top"" \lyricsto ""a"" { la le }",
            @"\new Lyrics \lyricmode { la2 le }" + Staves);
    }

    // The voice in the music may as well be all of its staff
    [Test]
    public void ForAVoiceInTheMusic()
    {
        const string First = @"\new Voice { \voiceOne d''4 e'' }";
        const string Second = @"\new Voice = ""b"" { \voiceTwo b'4 a' }";
        const string Lyrics = @" \new Staff { c'2 } \new Lyrics \lyricsto ""b"" { la -- le }";
        string[] both = TranslateTwo(
            @"\new Staff { << " + First + " " + Second + " >> }" + Lyrics,
            @"\new Staff << " + First + " " + Second + " >>" + Lyrics);
        string syllables = Syllables(both[0]);
        Assert.That(syllables, Is.EqualTo(Syllables(both[1])).And.Contain("\"le\""));
    }

    private static string Syllables(string rust)
    {
        return rust.Substring(rust.LastIndexOf("events: vec![", System.StringComparison.Ordinal));
    }

    [Test]
    public void OnlyTheNotesOfTheVoiceAreSung()
    {
        string music =
            @"\new Staff { c''4 << { \voiceOne d''4 e'' } \new Voice = low { \voiceTwo b'4 a' } >>"
            + @" \oneVoice f''4 } \new Lyrics \lyricsto low { la le }";
        Assert.That(
            TranslateScore(music), Does.Contain("{B4 Quarter sings 'la', A4 Quarter sings 'le'}"));
    }

    // The line of a held syllable goes on under the notes and rests of the other staff
    [Test]
    public void HeldSyllable()
    {
        string[] both = TranslateTwo(
            @"\new Staff \new Voice = ""a"" { c''2( d'') } \new Staff { c'4 c' c' c' }"
                + @" \new Lyrics \lyricsto ""a"" { la __ }",
            @"\new Staff \new Voice = ""a"" { c''2( d'') } \new Staff { c'1 }"
                + @" \new Lyrics \lyricsto ""a"" { la __ }");
        Assert.That(both[0].Split(".held_in_verse(0)").Length - 1, Is.EqualTo(2));
        Assert.That(both[1], Does.Contain(
            ".with_syllables_later(40320, Event::skip(Length::new(Duration::Quarter, 0))"
                + ".held_in_verse(0))"));
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("with_syllable"));
    }

    private const string Inside =
        @"{ << { \voiceOne d''2 } \new Voice = ""b"" { \voiceTwo b'2 } >> \oneVoice }";

    [TestCase(@"\new Staff { \repeat unfold 2 " + Inside + @" } \new Lyrics \lyricsto ""b"" { la }",
        @"the \new Voice = ""b"" is played more than once: give one a name that no other has,"
            + @" outside of a \repeat unfold")]
    [TestCase(@"\new Staff " + Inside + @" \new Staff " + Inside
        + @" \new Lyrics \lyricsto ""b"" { la }",
        @"the \new Voice = ""b"" is played more than once: give one a name that no other has,"
            + @" outside of a \repeat unfold")]
    [TestCase(@"\new Staff \new Voice = ""a"" { c'2 d' e' } \new Staff { c'1 }"
        + @" \new Lyrics \lyricsto ""a"" { la le li }",
        "the staff that these lyrics are at ends before they do: fill it up with rests, or with s"
            + " for silence")]
    [TestCase(@"\new Staff << \new Lyrics \lyricsto ""b"" { la } " + Inside + " >>",
        @"a \lyricsto comes after its voice, as in \new Staff << \new Voice = ""alto"" { e'4 f' }"
            + @" \new Lyrics \lyricsto ""alto"" { Hel -- lo } >>")]
    public void LyricsThatCannotBe(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Does.EndWith(": " + expected));
    }
}
