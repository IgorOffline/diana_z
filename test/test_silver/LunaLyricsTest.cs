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
        "lyrics have only syllables, --, __ and _: commands and braces are not supported there,"
        + @" and a number needs quotes, as in ""3""";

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
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a __ b c d }",
        InC + "C3 Quarter sings 'a', D3 Quarter sings 'b', E3 Quarter sings 'c',"
            + " F3 Quarter sings 'd'")]
    [TestCase(
        @"\new Staff { c4( d) e f } \addlyrics { x __ _ y }",
        InC + "C3 Quarter( sings 'x' __, D3 Quarter) holds, E3 Quarter holds,"
            + " F3 Quarter sings 'y'")]
    // Rests and grace notes get none, and a chord gets one
    [TestCase(
        @"\new Staff { c4 r \grace d8 e4 <f a> } \addlyrics { a b c }",
        InC + "C3 Quarter sings 'a', - Quarter, {D3 Eighth} E3 Quarter sings 'b',"
            + " <F3 A3> Quarter sings 'c'")]
    // Each \addlyrics is a verse
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a b c d } \addlyrics { e -- f }",
        InC + "C3 Quarter sings 'a' sings 2 'e' --, D3 Quarter sings 'b' sings 2 'f',"
            + " E3 Quarter sings 'c', F3 Quarter sings 'd'")]
    // a_b and "c d" are one syllable each, and _ skips a note
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a_b ""c d"" _ e }",
        InC + "C3 Quarter sings 'a b', D3 Quarter sings 'c d', E3 Quarter, F3 Quarter sings 'e'")]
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
    public void Lyrics(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
