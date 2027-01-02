using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Chord names: chords of a \chordmode or as notes, named over or under a staff and played
/// </summary>
[TestFixture]
public class LunaChordNameTest : LunaTranslatorTest
{
    private const string Staff = @"\new Staff { c'1 c' }";
    private const string Kinds =
        " is not supported: after the : come m, dim, aug, maj or sus, and steps from 1 to 13 with"
        + " dots between them, each with a + or - when it is raised or lowered, as in c:m7.5-";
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
    // Those over that note go down with it when they are under the root then
    [TestCase(
        @"\chords { c1:9/e c/c }",
        "<E3 G3 Bb3 C4 D5> Whole C^9/E, <C3 E4 G4> Whole C/C")]
    [TestCase(
        @"\chords { c1/e/+d c:7.8/c }",
        "<D3 E3 G3 C4> Whole C/E, <C3 E4 G4 Bb4> Whole C^7/C")]
    // The first number stacks thirds; without an 11 of its own a 13 has none
    [TestCase(
        @"\chords { c1:13 c:m13 }",
        "<C4 E4 G4 Bb4 D5 A5> Whole C^9 add13, <C4 Eb4 G4 Bb4 D5 F5 A5> Whole Cm^13")]
    [TestCase(
        @"\chords { c1:13.11 c:maj13 }",
        "<C4 E4 G4 Bb4 D5 F5 A5> Whole C^13, <C4 E4 G4 B4 D5 A5> Whole C^Δ 9 add13")]
    // Others are added, or take the place of the same step
    [TestCase(
        @"\chords { c1:7.9- c:7.5+.9+ }",
        "<C4 E4 G4 Bb4 Db5> Whole C^7 b9, <C4 E4 G#4 Bb4 D#5> Whole C^7 #5 #9")]
    [TestCase(
        @"\chords { c1:6.9 c:5- }",
        "<C4 E4 G4 A4 D5> Whole C^6 add9, <C4 E4 Gb4> Whole C^b5")]
    [TestCase(@"\chords { c1:m7+ c:min }", "<C4 Eb4 G4 B4> Whole Cm^Δ, <C4 Eb4 G4> Whole Cm")]
    [TestCase(
        @"\chords { c1:dim9 c:7aug }",
        "<C4 Eb4 Gb4 Bbb4 D5> Whole Cm^b7 b5 9, <C4 E4 G#4 Bb4> Whole C^7 #5")]
    [TestCase(
        @"\chords { c1:7.9-.10-.11+.13- c:5.8 }",
        "<C4 E4 G4 Bb4 Db5 Eb5 F#5 Ab5> Whole C^alt, <C4 G4 C5> Whole C^5")]
    [TestCase(
        @"\chords { c1:sus c:sus4.3 }",
        "<C4 F4 G4> Whole C^sus4, <C4 E4 F4 G4> Whole C^sus4 add3")]
    [TestCase(
        @"\chords { c1:7sus4.9- c:9sus }",
        "<C4 F4 G4 Bb4 Db5> Whole C^7 b9 sus4, <C4 G4 Bb4 D5> Whole C^9")]
    // ^ takes steps out
    [TestCase(@"\chords { c1:9^7 c^3 }", "<C4 E4 G4 D5> Whole C^add9, <C4 G4> Whole C^5")]
    [TestCase(
        @"\chords { c1:13^9.11 c:9^7/e }",
        "<C4 E4 G4 Bb4 A5> Whole C^7 add13, <E3 G3 C4 D5> Whole C^add9/E")]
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
    [TestCase(
        @"\chords { c2. g4:7 | c1 } \new Staff { c2. g4 | c1 }",
        InC + "C3 Half., G3 Quarter, C3 Whole\nchords over 0: <C4 E4 G4> Half. C,"
            + " <G4 B4 D5 F5> Quarter G^7, <C4 E4 G4> Whole C")]
    // A chord may start inside a note at a barline, where the note is cut
    [TestCase(
        @"\chords { c2 d1 e2 } \new Staff { c2 d1 e2 }",
        InC + "C3 Half, D3 Whole, E3 Half\nchords over 0: <C4 E4 G4> Half C,"
            + " <D4 F#4 A4> Whole D, <E4 G#4 B4> Half E")]
    // Or anywhere after the music of its staff has ended
    [TestCase(
        @"\chords { c2 d4 e } \new Staff { c2 } \new Staff { c1 }",
        InC + "C3 Half\n" + InC + "C3 Whole\nchords over 0: <C4 E4 G4> Half C,"
            + " <D4 F#4 A4> Quarter D, <E4 G#4 B4> Quarter E")]
    public void ChordNamesAreOverTheNextStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // \chordmode in a staff writes the same chords as notes; there too a c is middle C
    [TestCase(
        @"c8 \chordmode { c g:7/b } d",
        "C3 Eighth, <C4 E4 G4> Eighth, <B3 D4 F4 G4> Eighth, D3 Eighth")]
    [TestCase(
        @"\chordmode { c4:m r s c:1 } r",
        "<C4 Eb4 G4> Quarter, - Quarter, s Quarter, C4 Quarter, - Quarter")]
    // A q or a length alone repeats them
    [TestCase(@"\chordmode { c2 } q4 8", "<C4 E4 G4> Half, <C4 E4 G4> Quarter, <C4 E4 G4> Eighth")]
    // \relative and \fixed do not change them, but \transpose does
    [TestCase(
        @"\relative c' { c4 \chordmode { a } d }",
        "C4 Quarter, <A4 C#5 E5> Quarter, D4 Quarter")]
    [TestCase(@"\fixed c'' \chordmode { a4 }", "<A4 C#5 E5> Quarter")]
    [TestCase(@"\transpose c d \chordmode { a4:m/c }", "<D4 F#4 B4> Quarter")]
    [TestCase(@"\repeat unfold 2 { \chordmode { c4 } }", "<C4 E4 G4> Quarter, <C4 E4 G4> Quarter")]
    [TestCase(@"\chordmode { c2 | }", "1:27: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"\chordmode { c:m }",
        "1:24: 'c' needs a length, like c4: it is the first in its staff or music block, so there"
            + " is no length to repeat")]
    [TestCase(
        @"\chordmode { c4\trill }",
        @"1:26: '\trill' is not allowed among named chords: write chords like c1, g4:7, a:m/c,"
            + " fis2:m7.5- or c:9^7, r for no chord, s for nothing, bar checks | and the"
            + @" \germanChords, for example, that the names follow")]
    // They can be loud and soft, as can the rests between them
    [TestCase(
        @"\chordmode { c2:6^5\p r\f }",
        "<C4 E4 A4> Half p, - Half f")]
    [TestCase(
        @"\chordmode { c2:7\cr g\! } q1",
        "<C4 E4 G4 Bb4> Half <, <G4 B4 D5> Half !, <G4 B4 D5> Whole")]
    [TestCase(
        @"\chordmode { c1\p\f }",
        @"1:28: a note has at most one dynamic, and this one has \p already")]
    public void ChordsAsNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"\new Staff \chordmode { c1 }", InC + "<C4 E4 G4> Whole")]
    [TestCase(
        @"\new Staff { \new Voice \chordmode { c1 } }",
        InC + "<C4 E4 G4> Whole")]
    [TestCase(
        @"\new DrumStaff { \chordmode { c1 } }",
        @"1:29: drums have no chords, so there is no \chordmode for them")]
    public void StaffOfChords(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase("c1:foo", "1:24: chord :foo" + Kinds)]
    [TestCase("c1:m.7", "1:24: chord :m.7" + Kinds)]
    [TestCase("c1:7.", "1:24: chord :7." + Kinds)]
    [TestCase("c1:7.sus4", "1:24: chord :7.sus4" + Kinds)]
    [TestCase("c1:15", "1:24: chord :15" + Kinds)]
    [TestCase("c1:1-", "1:24: chord :1-" + Kinds)]
    [TestCase("c1:7.9-.9+", "1:24: the step 9 is in this chord twice")]
    [TestCase("c1:7.1", "1:24: every chord has its root, so leave out this 1")]
    [TestCase("c1:7^9", "1:26: this chord has no step 9 that could be taken out")]
    [TestCase(
        "c1:7^1",
        "1:26: a chord is named after its root, so it cannot be taken out")]
    [TestCase(
        "c1:7^5-",
        "1:26: after the ^ come the steps to take out of the chord, as in c:9^7 or c:13^9.11")]
    [TestCase(
        "c1/+d/e",
        "1:27: a chord has one note after a /, and after that one more after a /+, as in c/e/+d")]
    [TestCase(
        "c1/f/+d",
        "1:26: the note after the / is not in this chord, so it is added under it already: leave"
            + " out this /+d")]
    [TestCase("c1/e/+g", "1:26: G3 is already in this chord")]
    public void MistakesInOneChord(string chord, string expected)
    {
        Assert.That(
            TranslateScore(@"\chords { " + chord + @" } \new Staff { c1 }"),
            Is.EqualTo(expected));
    }

    [TestCase(
        @"\chords { c } \new Staff { c1 }",
        "1:22: 'c' needs a length, like c4: it is the first in its staff or music block, so there is no"
            + " length to repeat")]
    [TestCase(
        @"\chords { c1 d } \new Staff { c1 }",
        "1:12: these chord names last longer than the music of the staves")]
    [TestCase(
        @"\chords { c2 | d } \new Staff { c2 c }",
        "1:25: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"\chords { c4 d2. } \new Staff { c2. d4 }",
        "1:25: this chord starts inside a note or rest of the staff next to it: a chord name"
            + " starts where one of them does, or at a barline, so write that note as tied notes,"
            + " as in c2~ c")]
    [TestCase(
        @"\chords { c4 d2. } \new Staff { c2. } \new Staff { c1 }",
        "1:25: this chord starts inside a note or rest of the staff next to it: a chord name"
            + " starts where one of them does, or at a barline, so write that note as tied notes,"
            + " as in c2~ c")]
    [TestCase(
        @"\chords { c1\p } \new Staff { c1 }",
        "1:24: the names of chords have no signs: write this one at a note of a staff")]
    [TestCase(
        @"\new ChordNames \new Staff { c1 }",
        @"1:28: the names of chords are after a \new ChordNames, as in \new ChordNames \chordmode {"
            + @" c1 g:7 } or \new ChordNames { <c e g>1 }")]
    [TestCase(
        @"\chords { c1 }",
        @"1:12: chord names need a \new Staff { } that they are over or under")]
    [TestCase(
        @"\new Staff { c1 } \new Dynamics { s1\p } \chords { c1 }",
        @"1:53: chord names are under a staff with notes: write them before this \new Dynamics, and"
            + " that before the staff")]
    [TestCase(
        @"\new ChordNames { <c e g>1\p } \new Staff { c1 }",
        "1:38: the names of chords have no signs: write this one at a note of a staff")]
    [TestCase(
        @"\new ChordNames { <c~ e>2 <c e> } \new Staff { c1 }",
        "1:32: the names of chords have no ties: leave out this ~")]
    [TestCase(
        @"\new ChordNames { \repeat volta 2 { c1 } } \new Staff { \repeat volta 2 { c1 } }",
        "1:30: the names of chords follow the repeats of the staves: write them once here, or use"
            + @" \repeat unfold")]
    [TestCase(@"\new ChordNames { \key d \major c1 } \new Staff { c1 }", "1:30: " + OnlyChords)]
    [TestCase(@"\new ChordNames { R1 } \new Staff { c1 }", "1:30: " + OnlyChords)]
    [TestCase(
        @"\new ChordNames { <c g>1 <e geses> } \new Staff { c1 c }",
        "1:37: there is no name for this chord, whose lowest note is E3, with Gbb3")]
    [TestCase(
        @"\new Staff { \germanChords c1 }",
        @"1:25: a \germanChords is for the names of chords: write it in a \new ChordNames { } or"
            + @" \chords { }")]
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

    private const string OnlyChords =
        @"a \new ChordNames has only chords such as <c e g>1 or \chordmode { c1 g:7 }, notes, r for"
        + " no chord, s for nothing, and bar checks |: write anything else in a staff";

    // The lowest note is the root, in whatever order they are written
    [TestCase("<c e g>1", "C3 E3 G3", "C")]
    [TestCase("<g' c' e'>1", "G4 C4 E4", "C")]
    [TestCase("<e g c'>1", "E3 G3 C4", "Em^b6")]
    [TestCase("<c es ges beses>1", "C3 Eb3 Gb3 Bbb3", "C^° 7")]
    [TestCase("<c d e f g>1", "C3 D3 E3 F3 G3", "C^sus4 sus2 add3")]
    [TestCase("<c e gisis b dis'>1", "C3 E3 G##3 B3 D#4", "C^Δ ##5 #9")]
    [TestCase("<c e g b d'>1", "C3 E3 G3 B3 D4", "C^Δ 9")]
    [TestCase("<c e g c'>1", "C3 E3 G3 C4", "C^add8")]
    [TestCase("<c e g b''>1", "C3 E3 G3 B5", "C^add21")]
    [TestCase(@"\relative c' { <c e g>1 }", "C4 E4 G4", "C")]
    [TestCase(@"\transpose c d { <c e g>1 }", "D3 F#3 A3", "D")]
    [TestCase(@"\transpose c d { \chordmode { c1:m/g } }", "A3 D4 F4", "Dm/A")]
    public void ChordIsNamedByItsNotes(string chord, string pitches, string name)
    {
        Assert.That(
            TranslateScore(@"\new ChordNames { " + chord + @" } \new Staff { c1 }"),
            Is.EqualTo(InC + "C3 Whole\nchords over 0: <" + pitches + "> Whole " + name));
    }

    // Notes, repeated chords and rests have names too, and a skip has none
    [TestCase("c1 r", "C3 Whole C, - Whole N.C.")]
    [TestCase("<c e>1 q", "<C3 E3> Whole C, <C3 E3> Whole C")]
    [TestCase(@"\repeat unfold 2 { d1 }", "D3 Whole D, D3 Whole D")]
    [TestCase(@"\chordmode { c1/e } q", "<E3 G3 C4> Whole C/E, <E3 G3 C4> Whole C/E")]
    public void ChordLineHasNotesAndRests(string chords, string expected)
    {
        Assert.That(
            TranslateScore(@"\new ChordNames { " + chords + @" } \new Staff { c1 c }"),
            Is.EqualTo(InC + "C3 Whole, C3 Whole\nchords over 0: " + expected));
    }

    // From where it is written on, also inside a \chordmode
    [TestCase(@"\germanChords", "B", "H", "Hbb", "Fm/as")]
    [TestCase(@"\semiGermanChords", "Bb", "H", "Hbb", "Fm/as")]
    [TestCase(@"\italianChords", "Sib", "Si", "Sibb", "Fam/Lab")]
    [TestCase(@"\frenchChords", "Sib", "Si", "Sibb", "Fam/Lab")]
    [TestCase(@"\englishChords", "Bb", "B", "Bbb", "Fm/Ab")]
    public void NamesOfOtherCountries(string style, params string[] names)
    {
        string rust = TranslateScore(
            @"\chords { " + style + @" bes1 b beses f:m/as } \new Staff { c1 c c c }");
        List<string> found = new List<string>();
        foreach (Match name in Regex.Matches(rust, @"(?<=> Whole )[^,\n]+"))
        {
            found.Add(name.Value);
        }
        Assert.That(found, Is.EqualTo(names));
    }

    [Test]
    public void SecondOfAFrenchChordHasAnAccent()
    {
        Assert.That(
            TranslateScore(@"\chords { d1 \frenchChords d } \new Staff { c1 c }"),
            Does.EndWith("<D4 F#4 A4> Whole D, <D4 F#4 A4> Whole Ré"));
    }

    // Each line is over the staff after it, and those after the last staff are under it
    [TestCase(@"\chords { c1 } \chords { d1 } \new Staff { c1 }", "over 0", "over 0")]
    [TestCase(@"\chords { c1 } \new Staff { c1 } \chords { d1 }", "over 0", "under 0")]
    [TestCase(@"\new Staff { c1 } \chords { c1 } \new Staff { c1 }", "over 1")]
    [TestCase(@"\new Staff { c1 } \chords { c1 } \chords { d1 }", "under 0", "under 0")]
    [TestCase(
        @"\new ChoirStaff << \new Staff { c1 } \chords { c1 } >> \new Staff { c1 }", "over 1")]
    public void PlacesOfChordLines(string staves, params string[] places)
    {
        List<string> found = new List<string>();
        foreach (Match line in Regex.Matches(TranslateScore(staves), @"chords (\w+ \d+):"))
        {
            found.Add(line.Groups[1].Value);
        }
        Assert.That(found, Is.EqualTo(places));
    }
}
