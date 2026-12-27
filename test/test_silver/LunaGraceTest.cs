using NUnit.Framework;

/// <summary>Grace notes, and the small notes at the end of a note</summary>
[TestFixture]
public class LunaGraceTest : LunaTranslatorTest
{
    // Grace notes belong to the note after them, and their length goes on to it
    [TestCase(@"c4 \grace d8 e", "C3 Quarter, {D3 Eighth} E3 Eighth")]
    [TestCase(
        @"\acciaccatura { c16[ d] } <e g>4 \appoggiatura <c e>8 d2",
        "{/( C3 Sixteenth [, D3 Sixteenth ]} <E3 G3> Quarter, {( <C3 E3> Eighth} D3 Half")]
    [TestCase(
        @"\slashedGrace c8 d4 \grace c8( d4)",
        "{/ C3 Eighth} D3 Quarter, {( C3 Eighth} D3 Quarter)")]
    [TestCase(@"c4( \appoggiatura d8 e4)", "C3 Quarter(, {( D3 Eighth} E3 Quarter)")]
    [TestCase(
        @"\tuplet 3/2 { c8 \grace d16 e8 f }",
        "C3 Eighth/3, {D3 Sixteenth} E3 Eighth/3, F3 Eighth/3!")]
    [TestCase(
        @"\repeat unfold 2 { c4 \grace d8 } e4",
        "C3 Quarter, {D3 Eighth} C3 Quarter, {D3 Eighth} E3 Quarter")]
    [TestCase(
        @"\relative { b4 \grace c8 d4 } \transpose c d { \grace e8 f4 }",
        "B3 Quarter, {C4 Eighth} D4 Quarter, {F#3 Eighth} G3 Quarter")]
    [TestCase(
        @"c1 \grace d8 | \clef treble \grace e8 c1",
        "1:14: a note or chord must be right after this \\grace: write a \\clef, for example,"
            + " before it, and all its notes in one { }")]
    [TestCase(
        @"c1 \grace d8 | c1 | \clef treble \grace e8 c1",
        "C3 Whole, {D3 Eighth} C3 Whole, {E3 Eighth} C3 Whole in Treble")]
    [TestCase(
        @"c4 \grace d8",
        "1:14: a note or chord must be right after this \\grace: write a \\clef, for example,"
            + " before it, and all its notes in one { }")]
    [TestCase(
        @"\grace d8 r4",
        "1:11: a note or chord must be right after this \\grace: write a \\clef, for example,"
            + " before it, and all its notes in one { }")]
    [TestCase(@"\grace { } c4", "1:11: this \\grace has no notes in its { }")]
    [TestCase(
        @"\grace { c8 r } c4", "1:11: \\grace can only have plain notes and chords in its { }")]
    [TestCase(
        @"\grace c8-. d4", "1:20: a grace note cannot have a -., only a ( or beams like d16[ e]")]
    [TestCase(
        @"\grace <c-1 e>8 d4",
        "1:20: a grace note cannot have a -1, only a ( or beams like d16[ e]")]
    [TestCase(
        @"\grace c8( d4 e)",
        @"1:20: this slur must end at the note after the grace notes, like \grace d8( c4)")]
    [TestCase(
        @"c4( \grace c8( d4)",
        "1:24: this ( starts a slur inside the one from line 1: that one must end with a ) first")]
    [TestCase(
        @"\appoggiatura c8( d4)", "1:27: \\appoggiatura has a slur already: leave out this (")]
    [TestCase(
        @"\grace { c16 d( } e4)",
        "1:25: only the first grace note can start a slur: it goes over all")]
    [TestCase(
        @"\grace { c16[ d } e4]",
        "1:23: this beam never ends: a later note needs a ], like d8[ e]")]
    [TestCase(
        @"\grace { c8[ d4] } e4",
        "1:22: a beam joins only eighths and shorter notes: something under this one is longer")]
    public void GraceNotesBelongToTheNoteAfterThem(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Small notes at the end of a note: a length or octave goes on from it to them, and from them
    // to what follows
    [TestCase(
        @"\afterGrace c2\trill { d16[ e] } f",
        "C3 Half Trill ends with {D3 Sixteenth [, E3 Sixteenth ]}, F3 Sixteenth")]
    [TestCase(
        @"\afterGrace <c e>2 g8 q4 \afterGrace q { q8 8 } 4",
        "<C3 E3> Half ends with {G3 Eighth}, <C3 E3> Quarter, <C3 E3> Quarter ends with {<C3 E3>"
            + " Eighth, <C3 E3> Eighth}, <C3 E3> Quarter")]
    [TestCase(
        @"\relative { \afterGrace c'1 { g'16 a } d1 }",
        "C4 Whole ends with {G4 Sixteenth, A4 Sixteenth}, D5 Whole")]
    [TestCase(
        @"\transpose c d { \afterGrace e2 fis8 } \repeat unfold 2 { \afterGrace c4 d8 }",
        "F#3 Half ends with {G#3 Eighth}, C3 Quarter ends with {D3 Eighth},"
            + " C3 Quarter ends with {D3 Eighth}")]
    // With other signs at its end, under a tie or a slur, in a triplet and before a grace note
    [TestCase(
        @"\afterGrace c1~ d16 | \breathe c2 \afterGrace e( { f16 } \grace g8 a2)",
        "C3 Whole~ breath ends with {D3 Sixteenth}, C3 Half, E3 Half( ends with {F3 Sixteenth},"
            + " {G3 Eighth} A3 Half)")]
    [TestCase(
        @"\tuplet 3/2 { c8 d \afterGrace e { f16 } } \repeat volta 2 { \afterGrace c2. d8 }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3! ends with {F3 Sixteenth},"
            + " |: C3 Half. :| 2 ends with {D3 Eighth}")]
    [TestCase(
        @"<< { \afterGrace c'2 d'8 } \\ { \afterGrace e2 { f16 } } >> r2",
        "C4 Half ends with {D4 Eighth} with {E3 Half ends with {F3 Sixteenth}}, - Half")]
    [TestCase(
        @"\afterGrace c2",
        @"1:24: an \afterGrace needs small notes after its note, like \afterGrace c2 { d16 e };"
            + @" a length alone can only be inside the { }")]
    [TestCase(
        @"c4 \afterGrace d2 4",
        @"1:29: an \afterGrace needs small notes after its note, like \afterGrace c2 { d16 e };"
            + @" a length alone can only be inside the { }")]
    [TestCase(@"\afterGrace c2 { } d", @"1:11: this \afterGrace has no notes in its { }")]
    [TestCase(
        @"\afterGrace c2 { d16 r } e2",
        @"1:11: \afterGrace can only have plain notes and chords in its { }")]
    [TestCase(
        @"\afterGrace r2 { d16 } e2",
        @"1:11: an \afterGrace starts with the note or chord that its small notes belong to,"
            + @" like \afterGrace c2 { d16 e }")]
    [TestCase(
        @"c4 \afterGrace 2 { d16 } e4",
        @"1:14: an \afterGrace starts with the note or chord that its small notes belong to,"
            + @" like \afterGrace c2 { d16 e }")]
    [TestCase(
        @"\afterGrace 15/16 c2 { d16 } e2",
        @"1:23: leave out this 15/16: the small notes of an \afterGrace always come right before"
            + @" what follows them")]
    // Slurs that start or end at them, or both, also in one of several voices
    [TestCase(
        @"\afterGrace c2( { d16 e) } f2",
        "C3 Half( ends with {D3 Sixteenth, E3 Sixteenth)}, F3 Half")]
    [TestCase(
        @"\afterGrace c2 { d16( e } f2)",
        "C3 Half ends with {D3 Sixteenth(, E3 Sixteenth}, F3 Half)")]
    [TestCase(
        @"c4( \afterGrace c) { d16[( e)] } c2",
        "C3 Quarter(, C3 Quarter) ends with {D3 Sixteenth( [, E3 Sixteenth) ]}, C3 Half")]
    [TestCase(
        @"\afterGrace c2( { d16)( e } \grace f8 g2)",
        "C3 Half( ends with {D3 Sixteenth)(, E3 Sixteenth}, {F3 Eighth} G3 Half)")]
    [TestCase(
        @"\slurUp \afterGrace c2( { d16) e( } f2)",
        "C3 Half( (above) ends with {D3 Sixteenth), E3 Sixteenth(}, F3 Half)")]
    [TestCase(
        @"<< { c'2 } \\ { \afterGrace e2( <d f>16) } >> \afterGrace c2 d16( | c1)",
        "C4 Half with {E3 Half( ends with {<D3 F3> Sixteenth)}},"
            + " C3 Half ends with {D3 Sixteenth(}, C3 Whole)")]
    [TestCase(
        @"\afterGrace c2 { d16 e) } f2",
        "1:33: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase(
        @"\afterGrace c2 { d16( e } f2",
        "1:31: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(
        @"\afterGrace c2( { d16( e) } f2)",
        "1:32: this ( starts a slur inside the one from line 1: that one must end with a ) first")]
    [TestCase(
        @"<< { \afterGrace c'2 d'16( } \\ { e2 } >> f2)",
        "1:36: a ( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"\afterGrace c2 { d16^( e } f2)",
        @"1:31: a small note of an \afterGrace cannot have a ^(,"
            + @" only slurs like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\afterGrace c2 { d16-. } f2",
        @"1:31: a small note of an \afterGrace cannot have a -.,"
            + @" only slurs like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\afterGrace c2 { <d-1 f>16 } f2",
        @"1:30: a small note of an \afterGrace cannot have a -1,"
            + @" only slurs like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\afterGrace c2\glissando { d16 } f2",
        @"1:25: a \glissando to grace notes is not supported")]
    public void SmallNotesAtTheEndOfANote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
