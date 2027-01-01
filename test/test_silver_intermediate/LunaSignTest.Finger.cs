using NUnit.Framework;

/// <summary>
/// Fingers, breath marks, strings, signs for feet, thumbs, and dynamics while a note goes on
/// </summary>
public partial class LunaSignTest
{
    // Fingers: after a note or chord, and in a chord also after each of its notes
    [TestCase("c4-1 d-0 e -5", "C3 Quarter finger 1, D3 Quarter finger 0, E3 Quarter finger 5")]
    // Several, in the order they are written, and with the other marks in any order
    [TestCase(
        @"c4-1-3 <c e>-.-3\upbow-1 c2-2~\p( c4)",
        "C3 Quarter finger 1 finger 3, <C3 E3> Quarter Up bow finger 3 finger 1 Staccato,"
            + " C3 Half~( p finger 2, C3 Quarter)")]
    [TestCase(
        "<c-1 e g'-4>4 <c-2>-1",
        "<C3 E3 G4> Quarter finger 1 for note 0 finger 4 for note 2,"
            + " C3 Quarter finger 1 finger 2 for note 0")]
    [TestCase(
        @"\relative c' { <c-1 e-3>4 g-5 }",
        "<C4 E4> Quarter finger 1 for note 0 finger 3 for note 1, G3 Quarter finger 5")]
    [TestCase("c4-6", "1:13: a finger is 0 to 5, like c4-1, not 6")]
    [TestCase("<c-12 e>4", "1:13: a finger is 0 to 5, like c4-1, not 12")]
    [TestCase(
        "<c-1-2 e>4",
        "1:15: a note in a chord has at most one finger: write more after the chord,"
            + " like <c e>4-1-3")]
    [TestCase("r4-1", "1:13: a rest cannot have a -1, only a note can")]
    // Without a length it needs one, whatever the finger is
    [TestCase(
        "c-1 d4",
        "1:11: 'c' needs a length, like c4: it is the first in its staff or music block,"
            + " so there is no length to repeat")]
    public void Fingers(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \breathe: a breath mark after a note or rest
    [TestCase(
        @"c4 \breathe <d f>\p \breathe r2 \breathe | R1 \breathe \bar ""||"" c1",
        "C3 Quarter breath, <D3 F3> Quarter p breath, - Half breath,"
            + " - Bar4_Quarter breath then Double, C3 Whole")]
    [TestCase(
        @"c1 | \breathe \tuplet 3/2 { c8 \breathe d e } \breathe \grace f8 g4",
        "C3 Whole breath, C3 Eighth/3 breath, D3 Eighth/3, E3 Eighth/3! breath,"
            + " {F3 Eighth} G3 Quarter")]
    [TestCase(@"\repeat volta 2 { c1 \breathe } d", "|: C3 Whole breath :| 2, D3 Whole")]
    [TestCase(@"\breathe c1", @"1:11: a \breathe comes after a note or rest, not at the start")]
    [TestCase(
        @"c1 \breathe | \breathe d", @"1:25: there is a \breathe here already: one is enough")]
    public void Breathe(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \caesura: two strokes after a note or rest, in the same places
    [TestCase(
        @"c4\fermata \caesura <d f>\p \caesura r2 \breathe | R1 \caesura \bar ""||"" c1 |"
            + @" \caesura",
        "C3 Quarter fermata caesura, <D3 F3> Quarter p caesura, - Half breath,"
            + " - Bar4_Quarter caesura then Double, C3 Whole caesura")]
    [TestCase(
        @"\repeat unfold 2 { \afterGrace c2 d8 \caesura }",
        "C3 Half caesura ends with {D3 Eighth}, C3 Half caesura ends with {D3 Eighth}")]
    [TestCase(
        @"<< { c'2 \caesura } \\ { e4 \caesura f \breathe } >> r2",
        "C4 Half caesura with {E3 Quarter caesura, F3 Quarter breath}, - Half")]
    [TestCase(@"\caesura c1", @"1:11: a \caesura comes after a note or rest, not at the start")]
    [TestCase(@"c1 \caesura \caesura", @"1:23: there is a \caesura here already: one is enough")]
    [TestCase(@"c1 \caesura \breathe", @"1:23: there is a \caesura here already: one is enough")]
    [TestCase(@"c1 \breathe \caesura", @"1:23: there is a \breathe here already: one is enough")]
    [TestCase(
        @"c1 \caesura \fermata",
        @"1:23: a \caesura cannot have a \fermata: write it at the note before,"
            + @" like c4\fermata \caesura")]
    [TestCase(
        @"c1 \breathe\p",
        @"1:22: a \breathe cannot have a \p: write it at the note before, like c4\p \breathe")]
    [TestCase(
        @"\grace { c8 \caesura d } e1",
        @"1:11: \grace can only have plain notes and chords in its { }")]
    public void Caesura(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The strings of a guitar, for a note and for the notes of a chord
    [TestCase(
        @"c4\5 e^\4\p g_\10 a-\3-1",
        "C3 Quarter string 5 for note 0, E3 Quarter p string 4 for note 0 (above),"
            + " G3 Quarter string 10 for note 0 (below), A3 Quarter finger 1 string 3 for note 0")]
    [TestCase(
        @"<c\5 e-2\4 g^\3-0>4",
        "<C3 E3 G3> Quarter finger 2 for note 1 finger 0 for note 2 string 5 for note 0"
            + " string 4 for note 1 string 3 for note 2 (above)")]
    [TestCase(@"<c\5 e\4>4 q", "<C3 E3> Quarter string 5 for note 0 string 4 for note 1, <C3 E3> Quarter")]
    [TestCase(@"c4\0", @"1:13: a string is 1 to 14, like c4\5, not 0")]
    [TestCase(@"c4\15", @"1:13: a string is 1 to 14, like c4\5, not 15")]
    [TestCase(@"c4\3\2", @"1:15: a note has at most one string, and this one has \3 already")]
    [TestCase(@"<c\3\2 e>4", "1:15: a note in a chord has at most one string")]
    [TestCase(@"<c e>4\3", "1:17: " + StringOfOneNote)]
    [TestCase(@"<c e>4 q\3", "1:19: " + StringOfOneNote)]
    [TestCase(@"<c e>4 8\3", "1:19: " + StringOfOneNote)]
    [TestCase(@"r4\3", @"1:13: a rest cannot have a \3, only a note can")]
    public void Strings(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string StringOfOneNote =
        @"in a chord a string is for one note, so write it after that one, as in <c\5 e\4>4";

    [TestCase(
        @"c4\espressivo d^\espressivo e\halfopen f_\halfopen",
        "C3 Quarter Espressivo, D3 Quarter Espressivo (above), E3 Quarter HalfOpen,"
            + " F3 Quarter HalfOpen (below)")]
    [TestCase(
        @"c4\heel d_\toe e\lheel f\ltoe g\rheel a-\rtoe",
        "C3 Quarter Heel, D3 Quarter Toe (below), E3 Quarter LeftHeel, F3 Quarter LeftToe,"
            + " G3 Quarter RightHeel, A3 Quarter RightToe")]
    [TestCase(
        @"c4\segno d\coda\fermata e_\varcoda",
        "C3 Quarter Segno, D3 Quarter fermata Coda, E3 Quarter SquareCoda (below)")]
    [TestCase(
        @"c4^\lheel",
        @"1:14: a \lheel is always under its note, for the left foot: only signs like \heel can"
            + " have a ^ or _")]
    [TestCase(
        @"c4_\rtoe",
        @"1:14: a \rtoe is always over its note, for the right foot: only signs like \heel can"
            + " have a ^ or _")]
    [TestCase(
        @"c4\varheel d_\vartoe e\heelcircle f_\signumcongruentiae",
        "C3 Quarter UpsideDownHeel, D3 Quarter UpsideDownToe (below), E3 Quarter RoundHeel,"
            + " F3 Quarter SignumCongruentiae (below)")]
    [TestCase(@"<c e>4\bachschleifer", "<C3 E3> Quarter Schleifer")]
    [TestCase(
        @"c4^\bachschleifer",
        @"1:14: a \bachschleifer is always in front of its note: leave out the ^ or _")]
    [TestCase(
        @"\grace c8\bachschleifer d4", "{C3 Eighth Schleifer} D3 Quarter")]
    // Where players go to can also be a rest, or nothing at all
    [TestCase(@"r4\segno s2._\coda R1\varcoda",
        "- Quarter Segno, s Half. Coda (below), - Bar4_Quarter SquareCoda")]
    [TestCase(@"c4\heel\heel", @"1:18: a note has at most one \heel")]
    public void SignsForFeetAndPlaces(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The thumb is a finger, so there may be one at each note of a chord
    [TestCase(
        @"c4\thumb d_\thumb e-1\thumb",
        "C3 Quarter finger THUMB, D3 Quarter finger THUMB (below), E3 Quarter finger 1 finger THUMB")]
    [TestCase(
        @"<c\thumb g-3>4 <c^\thumb>",
        "<C3 G3> Quarter finger THUMB for note 0 finger 3 for note 1,"
            + " C3 Quarter finger THUMB for note 0 (above)")]
    [TestCase(@"r4\thumb", @"1:13: a rest cannot have a \thumb, only a note can")]
    [TestCase(
        @"<c\thumb-2 e>4",
        "1:19: a note in a chord has at most one finger: write more after the chord,"
            + " like <c e>4-1-3")]
    public void Thumbs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The fingers of the right hand, for a note and for the notes of a chord
    [TestCase(
        @"c4\rightHandFinger 1 e^\rightHandFinger #2\p g_\rightHandFinger 5 a-\rightHandFinger 3-1",
        "C3 Quarter plucked by 1 for note 0, E3 Quarter p plucked by 2 for note 0 (above),"
            + " G3 Quarter plucked by 5 for note 0 (below),"
            + " A3 Quarter finger 1 plucked by 3 for note 0")]
    [TestCase(
        @"<c\rightHandFinger 1\5 e g-2\rightHandFinger 3>4 q",
        "<C3 E3 G3> Quarter finger 2 for note 2 string 5 for note 0 plucked by 1 for note 0"
            + " plucked by 3 for note 2, <C3 E3 G3> Quarter")]
    [TestCase(@"c4\rightHandFinger 0", "1:13: " + RightHandFingers + "0")]
    [TestCase(@"c4\rightHandFinger 6", "1:13: " + RightHandFingers + "6")]
    [TestCase(@"c4\rightHandFinger 12", "1:13: " + RightHandFingers + "12")]
    [TestCase(
        @"c4\rightHandFinger d",
        @"1:13: a \rightHandFinger needs its number, 1 to 5 for p, i, m, a and x, like"
            + @" c4\rightHandFinger 1")]
    [TestCase(
        @"c4\rightHandFinger 1\rightHandFinger 2",
        @"1:31: a note has at most one \rightHandFinger, and this one has \rightHandFinger 1 already")]
    [TestCase(
        @"<c\rightHandFinger 1\rightHandFinger 2 e>4",
        @"1:31: a note in a chord has at most one \rightHandFinger")]
    [TestCase(
        @"<c e>4\rightHandFinger 1",
        @"1:17: in a chord a \rightHandFinger is for one note, so write it after that one, as in"
            + @" <c\rightHandFinger 1 e>4")]
    [TestCase(
        @"r4\rightHandFinger 1", @"1:13: a rest cannot have a \rightHandFinger 1, only a note can")]
    public void FingersOfTheRightHand(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string RightHandFingers =
        @"a \rightHandFinger is 1 to 5, for p, i, m, a and x, like c4\rightHandFinger 1, not ";

    // An \after goes in front of its note, and has a length and one sign
    [TestCase(@"\after 8 \f c4 d", "C3 Quarter later {s Eighth f}, D3 Quarter")]
    [TestCase(@"c2 \after 8 \f c d", "C3 Half, C3 Half later {s Eighth f}, D3 Half")]
    [TestCase(
        @"\after 8 \f \after 8 \< c4\p d\!",
        "C3 Quarter p later {s Eighth f <}, D3 Quarter !")]
    [TestCase(@"\after 2. \! \after 4 \< c1", "C3 Whole later {s Quarter <} later {s Half. !}")]
    [TestCase(@"\after 2 \! c1\<", "C3 Whole < later {s Half !}")]
    [TestCase(
        @"\tuplet 3/2 { \after 8 \f c4 d8 }",
        "C3 Quarter/3 later {s Eighth f}, D3 Eighth/3!")]
    [TestCase(@"\after 8 \cresc r4 d\!", "- Quarter later {s Eighth cresc.}, D3 Quarter !")]
    [TestCase(@"\after 8 \f s4", "s Quarter later {s Eighth f}")]
    [TestCase(@"\after 8 \f \xNote c4", "C3 Quarter Cross later {s Eighth f}")]
    [TestCase(
        @"\after 8 \f \hide <c e>4 q",
        "<C3 E3> Quarter no head 0 no head 1 later {s Eighth f}, <C3 E3> Quarter no head"
            + " 0 no head 1")]
    [TestCase(@"\after 8*3/2 \mf c4*7/8", "C3 Quarter*7/8 later {s Eighth*3/2 mf}")]
    [TestCase(
        @"\afterGrace \after 4 \f c2 { d16 }",
        "C3 Half later {s Quarter f} ends with {D3 Sixteenth}")]
    [TestCase(
        @"\after 4 \f \afterGrace c2 { d16 }",
        "C3 Half later {s Quarter f} ends with {D3 Sixteenth}")]
    [TestCase(@"\tiny \after 8 \f c4", "C3 Quarter size -2 later {s Eighth size -2 f}")]
    [TestCase(@"\once \tiny \after 8 \f c4", "C3 Quarter size -2 later {s Eighth f}")]
    [TestCase(
        @"\dynamicUp \after 8 \f \after 8 \< c4 d\!",
        "C3 Quarter later {s Eighth f (above) < (above)}, D3 Quarter !")]
    [TestCase(@"\after 2 \f s1*2", "s Whole later {s Half f}, s Whole")]
    [TestCase(@"<< { c'1 } \\ { \after 2 \p e1 } >>", "C4 Whole with {E3 Whole later {s Half p}}")]
    public void DynamicsWhileANoteGoesOn(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\after 4 \f c4 d",
        @"1:18: this \f comes when its note is over: write a length after the \after that"
            + @" is shorter than the note, or the \f at the next note")]
    [TestCase(
        @"\after 2 \! c4\< d",
        @"1:18: this \! comes when its note is over: write a length after the \after that"
            + @" is shorter than the note, or the \! at the next note")]
    [TestCase(
        @"\after 4 \f c4*2/3",
        @"1:18: this \f comes when its note is over: write a length after the \after that"
            + @" is shorter than the note, or the \f at the next note")]
    [TestCase(
        @"\after 8 ^\f c4",
        @"1:20: an \after is only for a dynamic, \<, \>, \cresc, \decresc, \dim or \!,"
            + @" without a ^ or _ in front of it, not for ^\f")]
    [TestCase(
        @"\after 8 -. c4",
        @"1:20: an \after is only for a dynamic, \<, \>, \cresc, \decresc, \dim or \!,"
            + " without a ^ or _ in front of it, not for -.")]
    [TestCase(
        @"\after 8 \sustainOff c4",
        @"1:20: an \after is only for a dynamic, \<, \>, \cresc, \decresc, \dim or \!,"
            + @" without a ^ or _ in front of it, not for \sustainOff")]
    [TestCase(
        @"\after 8 \f\> c4",
        @"1:22: an \after is for one sign: write another one for this \>, as in \after 8"
            + @" \f \after 8 \> c4")]
    [TestCase(
        @"\after \f c4",
        @"1:11: an \after says first how long after the start of the note its sign comes,"
            + @" as in \after 8 \f c4")]
    [TestCase(
        @"\after 8 c4",
        @"1:11: an \after needs a sign between its length and the note, as in \after 8 \f"
            + " c4")]
    [TestCase(
        @"\after 8 \f",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 8 \f { c4 d }",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 8 \f R1",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 8 \f \grace d8 c4",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 8 \f \tuplet 3/2 { c8 d e }",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 8 \f \stemUp c4",
        @"1:11: an \after goes in front of one note, chord, r or s, as in \after 8 \f c4:"
            + " write it right before that one")]
    [TestCase(
        @"\after 1 \f s1*2",
        @"1:18: this \f comes when its note is over: write a length after the \after that"
            + @" is shorter than the note, or the \f at the next note")]
    [TestCase(
        @"\grace { \after 32 \f d16 } c4",
        @"1:20: a grace note cannot have an \after: write its signs after it")]
    [TestCase(
        @"\repeat tremolo 4 { \after 32 \f c16 e }",
        @"1:11: a note in a \repeat tremolo cannot have an \after")]
    [TestCase(
        @"\after 8 \f \after 8 \p c4",
        "1:32: a moment after the start of a note has at most one dynamic, and this one"
            + @" has \f already")]
    [TestCase(
        @"\after 8 \< \after 8 \> c4 d\!",
        @"1:32: a moment after the start of a note has at most one \<, \>, \cresc,"
            + @" \decresc or \dim, and this one has \< already")]
    [TestCase(
        @"\after 8 \! c4",
        @"1:20: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like"
            + @" d4\< e\!")]
    [TestCase(
        @"\after 8 \< c4",
        @"1:20: this \< never ends: a later note or rest needs a \! or a dynamic, like"
            + @" d4\< e\f")]
    [TestCase(
        @"\afterGrace \after 4 \f \afterGrace c2 { d16 } { e16 }",
        @"1:11: write only one \afterGrace for a note")]
    [TestCase(
        @"\after 8 \f \afterGrace \after 4 \p c2 { d16 }",
        @"1:11: this note has an \after on both sides of its \afterGrace: write them all on one,"
            + @" as in \afterGrace \after 8 \p \after 4 \f c2 { d16 }")]
    public void MistakesInDynamicsWhileANoteGoesOn(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
