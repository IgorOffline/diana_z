using NUnit.Framework;

/// <summary>Chord names: \chordmode chords named over the staff after them, and played</summary>
[TestFixture]
public class LunaChordNameTest : LunaTranslatorTest
{
    private const string Staff = @"\new Staff { c'1 c' }";
    private const string TwoWholes = InC + "C4 Whole, C4 Whole";

    // The root is in the octave of middle C, and each kind has its notes from the root up
    [TestCase(
        @"\new ChordNames \chordmode { c1 a:m }",
        "<C4 E4 G4> Whole C, <A4 C5 E5> Whole Am")]
    [TestCase(@"\chords { g1:7 f:maj7 }", "<G4 B4 D5 F5> Whole G^7, <F4 A4 C5 E5> Whole F^Δ")]
    [TestCase(@"\chords { d1:m7 e:dim }", "<D4 F4 A4 C5> Whole Dm^7, <E4 G4 Bb4> Whole E^°")]
    [TestCase(@"\chords { b1:dim7 c:aug }", "<B4 D5 F5 Ab5> Whole B^° 7, <C4 E4 G#4> Whole C+")]
    [TestCase(@"\chords { d1:sus4 d:sus2 }", "<D4 G4 A4> Whole D^sus4, <D4 E4 A4> Whole D^sus2")]
    [TestCase(@"\chords { c1:6 a:m6 }", "<C4 E4 G4 A4> Whole C^6, <A4 C5 E5 F#5> Whole Am^6")]
    [TestCase(
        @"\chords { c1:9 b:m7.5- }",
        "<C4 E4 G4 Bb4 D5> Whole C^9, <B4 D5 F5 A5> Whole B^ø")]
    [TestCase(
        @"\chords { c1:maj9 c:7sus4 }",
        "<C4 E4 G4 B4 D5> Whole C^Δ 9, <C4 F4 G4 Bb4> Whole C^7 sus4")]
    [TestCase(@"\chords { c1:5 c:1 }", "<C4 G4> Whole C^5, C4 Whole C")]
    [TestCase(
        @"\chords { c1:m9 c:11 }",
        "<C4 Eb4 G4 Bb4 D5> Whole Cm^9, <C4 E4 G4 Bb4 D5 F5> Whole C^11")]
    // ' and , move the root by an octave, and accidentals stay in the chord
    [TestCase(
        @"\chords { c'1 fis,:m }",
        "<C5 E5 G5> Whole C, <F#3 A3 C#4> Whole F#m")]
    [TestCase(@"\chords { bes1 ees:7 }", "<Bb4 D5 F5> Whole Bb, <Eb4 G4 Bb4 Db5> Whole Eb^7")]
    // /e: a note of the chord in the bass, an octave lower with those over it
    [TestCase(@"\chords { c1/e a:m/c }", "<E3 G3 C4> Whole C/E, <C4 E4 A4> Whole Am/C")]
    [TestCase(@"\chords { ees1:7/g }", "<G3 Bb3 Db4 Eb4> Whole Eb^7/G")]
    // /f, or /+e: that note added under the root
    [TestCase(@"\chords { c1/f c/+e }", "<F3 C4 E4 G4> Whole C/F, <E3 C4 E4 G4> Whole C/E")]
    [TestCase(@"\chords { g1/f g/+c }", "<F4 G4 B4 D5> Whole G/F, <C4 G4 B4 D5> Whole G/C")]
    // r is no chord, and s nothing at all
    [TestCase(@"\chords { r1 s }", "- Whole N.C., s Whole")]
    public void ChordsHaveTheirNotesAndNames(string chords, string expected)
    {
        Assert.That(
            TranslateScore(chords + " " + Staff),
            Is.EqualTo(TwoWholes + "\nchords over 0: " + expected));
    }

    // They are over the staff right after them
    [TestCase(
        @"\new Staff { c1 } \chords { d1 } \new Staff { e1 }",
        InC + "C3 Whole\n" + InC + "E3 Whole\nchords over 1: <D4 F#4 A4> Whole D")]
    [TestCase(
        @"\chords { c1 } \new PianoStaff << \new Staff { c1 } \new Staff { e1 } >>",
        InC + "C3 Whole\n" + InC + "E3 Whole\nchords over 0: <C4 E4 G4> Whole C\npiano from 0 to 1")]
    // A length goes on as with notes
    [TestCase(
        @"\chords { c2. g4:7 | c1 } \new Staff { c2. g4 | c1 }",
        InC + "C3 Half., G3 Quarter, C3 Whole\nchords over 0: <C4 E4 G4> Half. C,"
            + " <G4 B4 D5 F5> Quarter G^7, <C4 E4 G4> Whole C")]
    // A chord may start inside a note at a barline, where the note is cut
    [TestCase(
        @"\chords { c2 d1 e2 } \new Staff { c2 d1 e2 }",
        InC + "C3 Half, D3 Whole, E3 Half\nchords over 0: <C4 E4 G4> Half C,"
            + " <D4 F#4 A4> Whole D, <E4 G#4 B4> Half E")]
    public void ChordNamesAreOverTheNextStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(@"\chords { c1:m13 } \new Staff { c1 }", "1:24: chord :m13 is not supported: use m,"
        + " 7, maj7, m7, 6, m6, 9, m9, maj9, dim, dim7, aug, m7.5-, sus2, sus4, 7sus4, 5, 11 and 1")]
    [TestCase(
        @"\chords { c } \new Staff { c1 }",
        "1:22: the first chord needs a length, as in c1 or c2:m")]
    [TestCase(
        @"\chords { c1 d } \new Staff { c1 }",
        "1:12: these chord names last longer than the music of the staves")]
    [TestCase(
        @"\chords { c2 | d } \new Staff { c2 c }",
        "1:25: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"\chords { c4 d2. } \new Staff { c2. d4 }",
        "1:25: this chord starts inside a note or rest of the staff under it: a chord name starts"
            + " where one of them does, or at a barline, so write that note as tied notes, as in"
            + " c2~ c")]
    [TestCase(
        @"\chords { c1 } \chords { d1 } \new Staff { c1 }",
        "1:27: a staff has one line of chord names at most: join these to the ones before")]
    [TestCase(
        @"\new Staff { c1 } \chords { d1 }",
        "1:30: chord names go right before the staff that they are over, not after it")]
    [TestCase(
        @"\chords { c1\p } \new Staff { c1 }",
        @"1:24: '\p' is not allowed in chord names: write chords like c1, g4:7, a:m/c or"
            + " fis2:m7.5-, r for no chord, s for nothing, and bar checks |")]
    [TestCase(
        @"\new ChordNames { c1 } \new Staff { c1 }",
        @"1:28: chord names are in \chordmode, as in \new ChordNames \chordmode { c1 g:7 }")]
    [TestCase(
        @"\chords c1 \new Staff { c1 }",
        @"1:12: \chords has its chords in braces, as in \chords { c1 g:7 }")]
    [TestCase(
        @"\chords { geses1:dim7 } \new Staff { c1 }",
        "1:22: a note of this chord would have 3 flats: write its root by another name, such as"
            + " des for cis")]
    public void MistakesInChordNames(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
