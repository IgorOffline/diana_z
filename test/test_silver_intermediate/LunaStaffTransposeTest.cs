using NUnit.Framework;

/// <summary>Longer ways to write music, as in old scores, which mean the same as the usual ones,
/// first of all a \transpose around staves</summary>
[TestFixture]
public class LunaStaffTransposeTest : LunaTranslatorTest
{
    // A \transpose around staves is for the music of each of them, but not for drums and lyrics
    [TestCase(
        @"\transpose c d << \new Staff { c'4 } \new Staff \relative c' { e4 } >>",
        @"\new Staff \transpose c d { c'4 } \new Staff \transpose c d \relative c' { e4 }")]
    [TestCase(
        @"\transpose c d << \new Staff << \clef bass { \key g \major } { c4 } >> >>",
        @"\new Staff << \clef bass \transpose c d { \key g \major } \transpose c d { c4 } >>")]
    [TestCase(
        @"\transpose c d \new PianoStaff << \new Staff \with { \omit Clef } { c'4 } \new Staff {"
            + @" \clef bass \new Voice { c4 } } >>",
        @"\new PianoStaff << \new Staff \with { \omit Clef } { d'4 } \new Staff { \clef bass \new"
            + @" Voice { d4 } } >>")]
    [TestCase(
        @"\transpose c d << \new Staff << \key g \major \new Voice { c'4 } >> >>",
        @"\new Staff << \transpose c d { \key g \major } \new Voice { d'4 } >>")]
    [TestCase(
        @"\transpose c d { << \new DrumStaff \drummode { bd4 } \new Staff { c'4 } \new Lyrics"
            + @" \lyricmode { la4 } >> }",
        @"\new DrumStaff \drummode { bd4 } \new Staff { d'4 } \new Lyrics \lyricmode { la4 }")]
    [TestCase(
        @"\transpose c d << \new ChordNames \chordmode { c1 } \new Staff { c'1 } >>",
        @"\new ChordNames \chordmode { d1 } \new Staff { d'1 }")]
    [TestCase(
        @"\transpose c d << \transpose c e \new Staff { c'4 } \new Staff { c'4 } >>",
        @"\new Staff { fis'4 } \new Staff { d'4 }")]
    // The beam of a chord at one of its notes
    [TestCase(
        @"\new Staff { <c'[ e'>8\p <d' f']>8. }", @"\new Staff { <c' e'>8[\p <d' f'>8.] }")]
    // A syllable without letters only takes the place of one
    [TestCase(
        @"\new Staff { c'4 d' e' } \addlyrics { la "" "" lo }",
        @"\new Staff { c'4 d' e' } \addlyrics { la _ lo }")]
    [TestCase(
        @"\new Staff { c'4 d' e' } \new Lyrics \lyricmode { la4 """"2 }",
        @"\new Staff { c'4 d' e' } \new Lyrics \lyricmode { la4 _2 }")]
    // The beats of 3/4 are quarters anyway
    [TestCase(
        @"\new Staff { \time 3/4 \set beatLength = \musicLength 16*4 c'8 d' e' f' }",
        @"\new Staff { \time 3/4 c'8 d' e' f' }")]
    [TestCase(
        @"\new Staff { \set Timing.baseMoment = \musicLength 4 c'8 d' e' f' }",
        @"\new Staff { c'8 d' e' f' }")]
    public void LongerForms(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Does.StartWith("one()"));
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(
        @"\transpose c d << \new Staff << c'4 >> >>",
        @"a \transpose around staves is only for music in braces: write it inside of the staff"
            + @" here, as in \new Staff \transpose c d { c'4 e' }")]
    [TestCase(
        @"\new Staff { \time 6/8 \set beatLength = \musicLength 4 c'8 }",
        @"this has another name now: write \set Timing.beatBase = #1/8, and a \set"
            + " Timing.beatStructure too")]
    public void Mistakes(string staves, string expected)
    {
        Assert.That(TranslateTwo(staves, @"\new Staff { c'4 }")[0], Does.Contain(expected));
    }
}
