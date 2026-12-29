using NUnit.Framework;

/// <summary>Lyrics: the syllables of \addlyrics under the notes of a staff</summary>
[TestFixture]
public class LunaLyricsTest : LunaTranslatorTest
{
    private const string NoNoteLeft =
        "the staff has no note left for this syllable: each one is sung to a note, but not to a"
        + " rest, nor to a note that a tie or slur holds on";

    private const string RightAfterStaff =
        @"\addlyrics comes right after the } of a staff, as in \new Staff { c'4 d' }"
        + @" \addlyrics { Hel -- lo }";

    private const string OnlySyllables =
        @"lyrics have only syllables, --, __, _ and \set stanza = ""1."": other commands and braces"
        + @" are not supported there, and a number needs quotes, as in ""3""";

    // One syllable a note, with a hyphen between those of a word
    [TestCase(
        @"\new Staff { c'4 d' e' f' } \addlyrics { Twin -- kle twin -- kle }",
        InC + "C4 Quarter sings 'Twin' --, D4 Quarter sings 'kle', E4 Quarter sings 'twin' --,"
            + " F4 Quarter sings 'kle'")]
    // A slur or tie holds a syllable on, and __ draws a line under the notes it is held for
    [TestCase(
        @"\new Staff { c4( d) e~ e f } \addlyrics { a __ b c }",
        InC + "C3 Quarter( sings 'a' __, D3 Quarter) holds, E3 Quarter~ sings 'b', E3 Quarter,"
            + " F3 Quarter sings 'c'")]
    // A ~ inside a chord holds a syllable on too
    [TestCase(
        @"\new Staff { <c~ e>4 <c f> g a } \addlyrics { a b c }",
        InC + "<C3~ E3> Quarter sings 'a', <C3 F3> Quarter, G3 Quarter sings 'b',"
            + " A3 Quarter sings 'c'")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a __ b c d }",
        InC + "C3 Quarter sings 'a', D3 Quarter sings 'b', E3 Quarter sings 'c',"
            + " F3 Quarter sings 'd'")]
    [TestCase(
        @"\new Staff { c4( d) e f } \addlyrics { x __ _ y }",
        InC + "C3 Quarter( sings 'x' __, D3 Quarter) holds, E3 Quarter holds,"
            + " F3 Quarter sings 'y'")]
    // It is held on as long as any of several slurs is open
    [TestCase(
        @"\new Staff { c4\=1( d\=2( e\=1) f\=2) | g4\( a\) b2 } \addlyrics { a b c d }",
        InC + "C3 Quarter \\=1( sings 'a', D3 Quarter \\=2(, E3 Quarter \\=1),"
            + " F3 Quarter \\=2), G3 Quarter\\( sings 'b', A3 Quarter\\) sings 'c',"
            + " B3 Half sings 'd'")]
    // Rests and grace notes get none, and a chord gets one
    [TestCase(
        @"\new Staff { c4 r \grace d8 e4 <f a> } \addlyrics { a b c }",
        InC + "C3 Quarter sings 'a', - Quarter, {D3 Eighth} E3 Quarter sings 'b',"
            + " <F3 A3> Quarter sings 'c'")]
    // A slur that ends at a grace note holds none of the notes after it, and one that starts there
    // holds those after the first one
    [TestCase(
        @"\new Staff { c4( \grace { d16 e) } f4 \afterGrace g4( { a16) } b4 } \addlyrics { a b c d }",
        InC + "C3 Quarter( sings 'a', {D3 Sixteenth, E3 Sixteenth)} F3 Quarter sings 'b',"
            + " G3 Quarter( sings 'c' ends with {A3 Sixteenth)}, B3 Quarter sings 'd'")]
    [TestCase(
        @"\new Staff { \grace c8( d4 e) \grace { f16( g) } a4 b } \addlyrics { a b c }",
        InC + "{C3 Eighth(} D3 Quarter sings 'a', E3 Quarter), {F3 Sixteenth(, G3 Sixteenth)}"
            + " A3 Quarter sings 'b', B3 Quarter sings 'c'")]
    // Each \addlyrics is a verse
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a b c d } \addlyrics { e -- f }",
        InC + "C3 Quarter sings 'a' sings 2 'e' --, D3 Quarter sings 'b' sings 2 'f',"
            + " E3 Quarter sings 'c', F3 Quarter sings 'd'")]
    // a_b and "c d" are one syllable each, and _ skips a note
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a_b ""c d"" _ e }",
        InC + "C3 Quarter sings 'a b', D3 Quarter sings 'c d', E3 Quarter, F3 Quarter sings 'e'")]
    // The number of a verse is in front of the syllable or _ after it
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = ""1."" a b } \addlyrics { \set stanza ="
            + @" ""2."" e \set stanza=""Bob"" _ g }",
        InC + "C3 Quarter number '1.' number 2 '2.' sings 'a' sings 2 'e',"
            + " D3 Quarter number 2 'Bob' sings 'b', E3 Quarter sings 2 'g', F3 Quarter")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c4( d) e f } \new Lyrics \lyricsto ""a"" { a __"
            + @" \set stanza = ""3"" \set stanza = ""4"" b }",
        InC + "C3 Quarter( sings 'a' __, D3 Quarter) holds, E3 Quarter number '4' sings 'b',"
            + " F3 Quarter")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = 1. a }",
        @"1:63: the number of a verse is between quotes, as in \set stanza = ""1.""")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a \set stanza = ""2."" }",
        "1:51: the number of a verse goes in front of a syllable, as in"
            + @" \set stanza = ""1."" Twin")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = """" a }",
        @"1:63: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set x = ""1"" a }", "1:49: " + OnlySyllables)]
    // The voices of << >> get none
    [TestCase(
        @"\new Staff { << { c4 d e f } \\ { a,4 b, c d } >> g1 } \addlyrics { a }",
        InC + "C3 Quarter with {A2 Quarter, B2 Quarter, C3 Quarter, D3 Quarter}, D3 Quarter,"
            + " E3 Quarter, F3 Quarter, G3 Whole sings 'a'")]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a b c d e }", "1:57: " + NoNoteLeft)]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { -- a }",
        "1:49: a -- comes after a syllable, as in Twin -- kle or Ah __")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- __ b }",
        "1:54: a __ comes after a syllable, as in Twin -- kle or Ah __")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- }",
        "1:51: a -- goes between two syllables: one must come after it")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- _ b }",
        "1:54: a -- goes between two syllables, not before a _")]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a \markup b }", "1:51: " + OnlySyllables)]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a 3 b }", "1:51: " + OnlySyllables)]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a { b } }", "1:51: " + OnlySyllables)]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { ""a"" """" }",
        @"1:53: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a ""b }",
        @"1:51: these words never end: close them with "" on the same line")]
    // \addlyrics comes after a staff, also one of a piano, and has braces
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics a",
        @"1:36: \addlyrics has its syllables in braces, as in \addlyrics { Hel -- lo }")]
    [TestCase(@"\new Staff { c4 d e f \addlyrics { a } }", "1:34: " + RightAfterStaff)]
    [TestCase(@"\new Staff { c4 d << { e f } \addlyrics { a } >> }", "1:41: " + RightAfterStaff)]
    [TestCase(
        @"\new Staff = ""up"" { c'1 \change Staff = ""up"" d'1 } \addlyrics { a b }",
        InC + "C4 Whole sings 'a', to staff 0 D4 Whole sings 'b'")]
    [TestCase(
        @"\new PianoStaff << \new Staff { c'1 } \addlyrics { a } \new Staff { c1 } >>",
        InC + "C4 Whole sings 'a'\n" + InC + "C3 Whole\npiano from 0 to 1")]
    // Each pass that is written out has syllables of its own
    [TestCase(
        @"\new Staff { \repeat unfold 2 { c4 d( e) f } } \addlyrics { a b __ c d e f }",
        InC + "C3 Quarter sings 'a', D3 Quarter( sings 'b' __, E3 Quarter) holds,"
            + " F3 Quarter sings 'c', C3 Quarter sings 'd', D3 Quarter( sings 'e', E3 Quarter),"
            + " F3 Quarter sings 'f'")]
    public void Lyrics(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string TwoVoices =
        @"\new Staff << \new Voice = ""a"" { \voiceOne c'4 d' e'2 } \new Voice = ""b"" { \voiceTwo"
        + " c2 d } >>";

    private const string OnlyAtStart =
        @" is only for the start of one of several \new Voice in a staff, as in \new Staff <<"
        + @" \new Voice { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>";

    private const string AfterItsStaff =
        @"\new Lyrics comes right after the staff with its voice, as in \new Staff { \new Voice ="
        + @" ""alto"" { e'4 f' } } \new Lyrics \lyricsto ""alto"" { Hel -- lo }";

    // Several \new Voice are the same as << { } \\ { } >>, and each can have lyrics
    [TestCase(
        TwoVoices,
        InC + "C4 Quarter with {C3 Half, D3 Half}, D4 Quarter, E4 Half")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""a"" { x y z } \new Lyrics \lyricsto ""b"" { u v }",
        InC + "C4 Quarter sings 'x' with {C3 Half sings 2 'u', D3 Half sings 2 'v'},"
            + " D4 Quarter sings 'y', E4 Half sings 'z'")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""b"" { u v } \new Lyrics \lyricsto ""b"" { x }",
        InC + "C4 Quarter with {C3 Half sings 'u' sings 2 'x', D3 Half sings 'v'}, D4 Quarter,"
            + " E4 Half")]
    // Also when a repeat sign cuts them, with a syllable held over it
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c'2 \repeat volta 2 { d'2 } } \new Voice = ""b"" {"
            + @" \voiceTwo c4( d) e f } >> \new Lyrics \lyricsto ""b"" { u __ _ v }",
        InC + "C4 Half with {C3 Quarter( sings 'u' __, D3 Quarter) holds},"
            + " |: D4 Half :| 2 with {E3 Quarter holds, F3 Quarter sings 'v'}")]
    // One \new Voice is only a name, and may have the settings of the staff
    [TestCase(
        @"\new Staff { \new Voice = ""a"" { c4 d e f } } \new Lyrics \lyricsto ""a"" { x y }",
        InC + "C3 Quarter sings 'x', D3 Quarter sings 'y', E3 Quarter, F3 Quarter")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" \relative { c4 d e f } \addlyrics { x } \new Lyrics"
            + @" \lyricsto ""a"" { y }",
        InC + "C3 Quarter sings 'x' sings 2 'y', D3 Quarter, E3 Quarter, F3 Quarter")]
    // The two staves that lyrics are for each have their own
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Lyrics \lyricsto ""a"" { x } \new Staff"
            + @" \new Voice = ""b"" { d1 } \new Lyrics \lyricsto ""b"" { y }",
        InC + "C3 Whole sings 'x'\n" + InC + "D3 Whole sings 'y'")]
    // After \autoBeamOff only [ and ] make beams, which hold a syllable on; not before it
    [TestCase(
        @"\new Staff { \autoBeamOff c8 d e[ f] g4 \autoBeamOn c8[ d] } \addlyrics { a b c d e f }",
        InC + "C3 Eighth no beam sings 'a', D3 Eighth no beam sings 'b', E3 Eighth [ sings 'c',"
            + " F3 Eighth ], G3 Quarter sings 'd', C3 Eighth [ sings 'e', D3 Eighth ] sings 'f'")]
    [TestCase(
        @"\new Staff { \repeat unfold 2 { c8 d \autoBeamOff e4 } }",
        InC + "C3 Eighth, D3 Eighth, E3 Quarter, C3 Eighth no beam, D3 Eighth no beam, E3 Quarter")]
    [TestCase(
        @"\new Staff { \autoBeamOff \grace { c16 d } e2 << { c'8 d' } \\ { \autoBeamOff c d } >>"
            + " e e }",
        InC + "{C3 Sixteenth no beam, D3 Sixteenth no beam} E3 Half,"
            + " C4 Eighth with {C3 Eighth no beam, D3 Eighth no beam}, D4 Eighth,"
            + " E3 Eighth no beam, E3 Eighth no beam")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceTwo c1 } \new Voice { \voiceOne c1 } >>",
        @"1:26: this is voice 1 of its staff: start it with \voiceOne, as in \new Voice {"
            + @" \voiceOne c'4 }")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c1 } \new Voice { c1 } >>",
        @"1:54: this is voice 2 of its staff: start it with \voiceTwo, as in \new Voice {"
            + @" \voiceTwo c'4 }")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c2 \voiceOne c2 } \new Voice { \voiceTwo c1 } >>",
        @"1:52: a \voiceOne" + OnlyAtStart)]
    [TestCase(@"\new Staff { \voiceOne c1 }", @"1:25: a \voiceOne" + OnlyAtStart)]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c1 } \new Voice { \voiceTwo c2 } >>",
        "1:65: all voices must be equally long, but this one is shorter than the first: fill the"
            + " shorter one with rests, or with s for silence")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Staff \new Voice = ""a"" { c1 }",
        @"1:71: the voice on line 1 is ""a"" already: each needs a name of its own")]
    [TestCase(
        @"\new Staff \new Voice = a { c1 }",
        @"1:36: the name of a voice is between quotes, as in \new Voice = ""alto""")]
    [TestCase(
        TwoVoices + @" \addlyrics { x }",
        @"1:107: it is not clear which voice sings this \addlyrics: give one a name, as in"
            + @" \new Voice = ""alto"" { }, and use \new Lyrics \lyricsto ""alto"" { }")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""c"" { x }",
        @"1:119: the staff before this has no \new Voice = ""c"": " + AfterItsStaff)]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""b"" { x y z }", "1:139: " + NoNoteLeft)]
    [TestCase(
        @"\new Lyrics \lyricsto ""a"" { x } \new Staff \new Voice = ""a"" { c1 }",
        "1:12: " + AfterItsStaff)]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Lyrics \lyricsto a { x }",
        @"1:59: \lyricsto has the name of a voice in quotes, and then syllables in braces, as in"
            + @" \new Lyrics \lyricsto ""alto"" { Hel -- lo }")]
    public void NamedVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string Second = @" \new Voice { \voiceTwo c4 c } >> \oneVoice";

    // In << { } \new Voice { } >> \oneVoice the voice from before goes on in the first braces: it
    // has the same lyrics, ties and slurs, but for the stems its \stemDown ends there
    [TestCase(
        @"\new Staff { c4 d << { \voiceOne e f }" + Second + @" g1 } \addlyrics { a b c d e }",
        InC + "C3 Quarter sings 'a', D3 Quarter sings 'b',"
            + " E3 Quarter sings 'c' with {C3 Quarter, C3 Quarter}, F3 Quarter sings 'd',"
            + " G3 Whole sings 'e'")]
    [TestCase(
        @"\new Staff { c4 d~ << { \voiceOne d e( }" + Second + @" g1) } \addlyrics { a b c }",
        InC + "C3 Quarter sings 'a', D3 Quarter~ sings 'b', D3 Quarter with {C3 Quarter,"
            + " C3 Quarter}, E3 Quarter( sings 'c', G3 Whole)")]
    [TestCase(
        @"\new Staff { \autoBeamOff c8 d << { \voiceOne e f \autoBeamOn g4 }" + Second + " g8 a }",
        InC + "C3 Eighth no beam, D3 Eighth no beam, E3 Eighth no beam with {C3 Quarter,"
            + " C3 Quarter}, F3 Eighth no beam, G3 Quarter, G3 Eighth, A3 Eighth")]
    [TestCase(
        @"\new Staff { \stemDown c4 << { \voiceOne e f }" + Second + " g }",
        InC + "C3 Quarter stem (below), E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter,"
            + " G3 Quarter")]
    // With \new Voice for the first one too, it is another voice, which sings nothing
    [TestCase(
        @"\new Staff { c2 << \new Voice { \voiceOne e4 f } \new Voice { \voiceTwo c c } >> g1 }"
            + @" \addlyrics { a b }",
        InC + "C3 Half sings 'a', E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter,"
            + " G3 Whole sings 'b'")]
    [TestCase(
        @"\new Staff { c2 << { \voiceOne e4 f } \new Voice { \voiceTwo c c } >> g1 }",
        @"1:79: write \oneVoice after this >>, as the voice in the first { } goes on: <<"
            + @" { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >> \oneVoice")]
    [TestCase(
        @"\new Staff { c2 << { e4 f } \\ { c c } >> \oneVoice g1 }",
        @"1:54: a \oneVoice comes right after several voices, as in << { \voiceOne c''4 }"
            + @" \new Voice { \voiceTwo e'4 } >> \oneVoice")]
    [TestCase(
        @"\new Staff { c2 << { e4 f }" + Second + " }",
        @"1:31: this is voice 1 of its staff: start it with \voiceOne, as in { \voiceOne c'4 }")]
    [TestCase(
        @"\new Staff { c2 << { \voiceOne e4 f } \new Voice = ""x"" { \voiceTwo c c } >>"
            + @" \oneVoice }",
        @"1:63: only a \new Voice that lasts as long as its staff can have a name, for its lyrics:"
            + " leave this one out")]
    [TestCase(
        @"\new Staff { c8[ << { \voiceOne e8] e4. }" + Second + " }",
        "1:27: a beam cannot go into or out of the voices of a << >>")]
    public void PassingVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
