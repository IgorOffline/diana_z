using NUnit.Framework;

/// <summary>Notes between two keys of a piano, such as cih, half a sharp above c</summary>
[TestFixture]
public class LunaQuarterToneTest : LunaTranslatorTest
{
    // + is half a sharp, and - half a flat
    [TestCase(
        "cih4 cisih ceh ceseh", "C+3 Quarter, C#+3 Quarter, C-3 Quarter, Cb-3 Quarter")]
    [TestCase(
        "eeh4 eeseh aeh aeseh bih beh",
        "E-3 Quarter, Eb-3 Quarter, A-3 Quarter, Ab-3 Quarter, B+3 Quarter, B-3 Quarter")]
    [TestCase(
        @"\language ""english"" cqs4 ctqs cqf ctqf",
        "C+3 Quarter, C#+3 Quarter, C-3 Quarter, Cb-3 Quarter")]
    // h is B there, and eh and ah are short
    [TestCase(
        @"\language ""deutsch"" hih4 hisih heh heseh eh eeh eseh",
        "B+3 Quarter, B#+3 Quarter, B-3 Quarter, Bb-3 Quarter, E-3 Quarter, E-3 Quarter,"
            + " Eb-3 Quarter")]
    [TestCase(
        @"\language ""deutsch"" ah4 aeh asah aseh aih",
        "A-3 Quarter, A-3 Quarter, Ab-3 Quarter, Ab-3 Quarter, A+3 Quarter")]
    [TestCase(
        @"\language ""italiano"" dosd4 dodsd solsb solbsb",
        "C+3 Quarter, C#+3 Quarter, G-3 Quarter, Gb-3 Quarter")]
    public void NamesOfQuarterTones(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase("<c eeh g>4", "<C3 E-3 G3> Quarter")]
    [TestCase("<c cih>4", "<C3 C+3> Quarter")]
    [TestCase(@"\relative { cih'4 gih eeh' }", "C+4 Quarter, G+3 Quarter, E-4 Quarter")]
    [TestCase(@"\transpose c cih { c4 cih ceh ees }",
        "C+3 Quarter, C#3 Quarter, C3 Quarter, E-3 Quarter")]
    [TestCase(@"\transpose cih d { cih4 c }", "D3 Quarter, D-3 Quarter")]
    [TestCase(@"\transpose c d { \key c \major cih4 }", "D+3 Quarter in D major")]
    [TestCase(@"\chordmode { cih4:m }", "<C+4 E-4 G+4> Quarter")]
    [TestCase(@"\chordmode { c4/eeh }", "<E-3 C4 E4 G4> Quarter")]
    [TestCase(
        @"\pitchedTrill cih4\startTrillSpan deh c\stopTrillSpan",
        "C+3 Quarter wave with D-3, C3 Quarter wave ends")]
    public void QuarterTonesAreLikeOtherNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\chords { cih1:m c/eeh } \new Staff { c'1 c' }",
        InC + "C4 Whole, C4 Whole\n"
            + "chords over 0: <C+4 E-4 G+4> Whole C+m, <E-3 C4 E4 G4> Whole C/E-")]
    public void ChordNamesWithQuarterTones(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // No key signature has them, and a note still has at most two sharps or flats
    [TestCase(
        @"\key cih \major c4",
        "1:16: a key cannot start on cih: no key signature has quarter tones")]
    [TestCase(
        @"\transpose c cih { \key d \major d4 }",
        @"1:30: \transpose gives this key a quarter tone, which no key signature has: leave the"
            + @" \key out, or transpose by semitones")]
    [TestCase(
        @"\transpose c cih { cisis4 }",
        @"1:30: \transpose gives this cisis 2.5 sharps, but a note has at most 2: transpose to the"
            + " same pitch by another name, such as des for cis")]
    [TestCase(
        @"\chordmode { cisih4:aug }",
        "1:24: a note of this chord would have 2.5 sharps: write its root by another name, such as"
            + " des for cis")]
    [TestCase("<cih cih>4", "1:16: C half sharp 3 is already in this chord")]
    [TestCase(
        "cqs4",
        @"1:11: cqs is not a note name in ""nederlands"", but it is one in ""english"":"
            + @" write \language ""english"" before it")]
    public void MistakesWithQuarterTones(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
