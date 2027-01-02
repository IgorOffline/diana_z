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
    // What is set for the next note can be between them, but not what the small notes need as well
    [TestCase(
        @"c4 \grace d8 \stemUp e4 \acciaccatura d8 \stemNeutral c4",
        "C3 Quarter, {D3 Eighth} E3 Quarter stem (above), {/( D3 Eighth} C3 Quarter")]
    [TestCase(
        @"c4 \grace d8 \voiceTwo e4",
        "1:14: a note or chord must be right after this \\grace: write a \\clef, for example,"
            + " before it, and all its notes in one { }")]
    [TestCase(@"c4 \grace s8 \grace { s16 s } d4", "C3 Quarter, D3 Quarter")]
    // The side of a slur, which they do not set themselves, is also for what comes after them
    [TestCase(
        @"\grace { \slurUp c16( d } e4) f( g)",
        "{( C3 Sixteenth slur (above), D3 Sixteenth} E3 Quarter), F3 Quarter( (above), G3 Quarter)")]
    [TestCase(
        @"\slurUp \grace { c16( d } e4 f)",
        "{C3 Sixteenth( (above), D3 Sixteenth} E3 Quarter, F3 Quarter)")]
    [TestCase(
        @"\grace { \stemUp c16 } d4",
        "1:11: \\grace can only have plain notes and chords in its { }")]
    [TestCase(
        @"\afterGrace c4 { \slurUp d16 } e4",
        "1:11: \\afterGrace can only have plain notes and chords in its { }")]
    [TestCase(@"\grace { s16 d } c4", "{D3 Sixteenth} C3 Quarter")]
    [TestCase(
        @"\grace { d16 s } c4", "1:11: \\grace can only have plain notes and chords in its { }")]
    [TestCase(
        @"\grace s8\p c4",
        "1:20: an s among grace notes cannot have signs: write them at a note")]
    [TestCase(@"\grace { } c4", "1:11: this \\grace has no notes in its { }")]
    [TestCase(
        @"\grace { c8 r } c4", "1:11: \\grace can only have plain notes and chords in its { }")]
    [TestCase(
        @"\grace { c16-.\prall d^>\upbow } e4",
        "{C3 Sixteenth ShortTrill Staccato, D3 Sixteenth Up bow Accent (above)} E3 Quarter")]
    [TestCase(
        @"\grace c8_\fermata d4", "{C3 Eighth fermata (below)} D3 Quarter")]
    [TestCase(@"\grace c8-.-. d4", "1:22: a note has at most one -.")]
    [TestCase(@"\grace { c16\p d^\f } e4", "{C3 Sixteenth p, D3 Sixteenth f (above)} E3 Quarter")]
    [TestCase(@"\dynamicUp \grace c8\p d4", "{C3 Eighth p (above)} D3 Quarter")]
    [TestCase(
        @"\dynamicUp \grace \parenthesize c8\p d4",
        "{C3 Eighth p (above) in parentheses} D3 Quarter")]
    [TestCase(@"\grace c8^""a""_""b"" d4", "{C3 Eighth over 'a' under 'b'} D3 Quarter")]
    [TestCase(@"\grace c8\< d4\f", "{C3 Eighth <} D3 Quarter f")]
    [TestCase(
        @"\grace { c16\p^\< d\> e\! } f4",
        "{C3 Sixteenth p < (above), D3 Sixteenth >, E3 Sixteenth !} F3 Quarter")]
    [TestCase(@"\dynamicUp \grace c8\< d4\!", "{C3 Eighth < (above)} D3 Quarter !")]
    [TestCase(
        @"\afterGrace c4\< { d16 e\! } f4",
        "C3 Quarter < ends with {D3 Sixteenth, E3 Sixteenth !}, F3 Quarter")]
    [TestCase(
        @"\grace c8( d4) \grace e8\<( f4)\!",
        "{( C3 Eighth} D3 Quarter), {( E3 Eighth <} F3 Quarter) !")]
    [TestCase(
        @"\grace c8\! d4",
        @"1:20: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    [TestCase(
        @"\grace c8\< d4",
        @"1:20: this \< never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f")]
    [TestCase(
        @"\grace c8\sustainOn d4", @"1:20: a grace note cannot have a \sustainOn" + GraceNoteMarks)]
    [TestCase(@"c4\< \grace d8\f e4", "C3 Quarter <, {D3 Eighth f} E3 Quarter")]
    [TestCase(
        @"c4\< \grace d8\f e4\!",
        @"1:30: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    [TestCase(
        @"c4\< \grace d8 e4",
        @"1:13: this \< never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f")]
    [TestCase(
        @"\grace <c-1 e\2>8 d4",
        "{<C3 E3> Eighth finger 1 for note 0 string 2 for note 1} D3 Quarter")]
    [TestCase(
        @"\grace { c16-1^\2 d\thumb_3 } e4-1",
        "{C3 Sixteenth finger 1 string 2 for note 0 (above), D3 Sixteenth finger THUMB finger 3"
            + " (below)} E3 Quarter finger 1")]
    [TestCase(
        @"\acciaccatura <c\rightHandFinger 1 e^\rightHandFinger 2>8 d4",
        "{/( <C3 E3> Eighth plucked by 1 for note 0 plucked by 2 for note 1 (above)}"
            + " D3 Quarter")]
    [TestCase(@"\grace c8-6 d4", "1:20: a finger is 0 to 5, like c4-1, not 6")]
    [TestCase(
        @"\grace c8( d4 e)",
        "{C3 Eighth(} D3 Quarter, E3 Quarter)")]
    [TestCase(
        @"\grace { c16( d) e( } f4) \grace { g16_( a) } b4",
        "{C3 Sixteenth(, D3 Sixteenth), E3 Sixteenth(} F3 Quarter),"
            + " {G3 Sixteenth( (below), A3 Sixteenth)} B3 Quarter")]
    [TestCase(
        @"c4( \grace { d16 e)( } f4)",
        "C3 Quarter(, {D3 Sixteenth, E3 Sixteenth)(} F3 Quarter)")]
    [TestCase(
        @"\grace { c16 d) } e4",
        "1:25: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase(
        @"\grace { c16( d } e4) f)",
        "1:34: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase(
        @"\acciaccatura { c16 d) } e4",
        "1:32: \\acciaccatura has a slur already: leave out this )")]
    [TestCase(
        @"\grace { c16( d } e4",
        "1:23: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(
        @"c4( \grace c8( d4)",
        "1:24: this ( starts a slur inside the one from line 1: that one must end with a ) first"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase(
        @"\appoggiatura c8( d4)", "1:27: \\appoggiatura has a slur already: leave out this (")]
    [TestCase(
        @"\grace { c16 d( } e4)", "{C3 Sixteenth, D3 Sixteenth(} E3 Quarter)")]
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

    // Small notes at the end of a note: a length or octave goes on from it to them and after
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
        @"\afterGrace 1/4 c2 { d16 } e2",
        @"1:23: the small notes of an \afterGrace are drawn right before what follows them, so this"
            + @" can only be from 3/4 up to less than 1, like 15/16")]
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
        "1:32: this ( starts a slur inside the one from line 1: that one must end with a ) first"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase(
        @"<< { \afterGrace c'2 d'16( } \\ { e2 } >> f2)",
        "1:36: a ( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"\afterGrace c2 { d16^( e } f2)",
        "C3 Half ends with {D3 Sixteenth( (above), E3 Sixteenth}, F3 Half)")]
    [TestCase(
        @"\afterGrace c2 { d16\sustainOn } f2",
        @"1:31: a small note of an \afterGrace cannot have a \sustainOn,"
            + @" only signs like d16-. or d16\p, slurs like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\afterGrace c2 { <d-1 f>16 e\3 } f2",
        "C3 Half ends with {<D3 F3> Sixteenth finger 1 for note 0,"
            + " E3 Sixteenth string 3 for note 0}, F3 Half")]
    [TestCase(
        @"\afterGrace c2\glissando { d16 } f2",
        "C3 Half slides ends with {D3 Sixteenth}, F3 Half")]
    public void SmallNotesAtTheEndOfANote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
