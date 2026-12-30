using NUnit.Framework;

/// <summary>Notes, chords and rests, and how high and long they are</summary>
[TestFixture]
public class LunaNoteTest : LunaTranslatorTest
{
    // The notes, their lengths and ties
    [TestCase("d4 fis", "D3 Quarter, F#3 Quarter")]
    [TestCase("d'4 d'' d, d,,", "D4 Quarter, D5 Quarter, D2 Quarter, D1 Quarter")]
    [TestCase("c1 c2 c4 c8 c16", "C3 Whole, C3 Half, C3 Quarter, C3 Eighth, C3 Sixteenth")]
    [TestCase(
        "c32 c64 r32. <c e>64..",
        "C3 ThirtySecond, C3 SixtyFourth, - ThirtySecond., <C3 E3> SixtyFourth..")]
    // A missing length repeats the one before, dots included
    [TestCase("c4. d r e2.. f", "C3 Quarter., D3 Quarter., - Quarter., E3 Half.., F3 Half..")]
    [TestCase("d2~ d4", "D3 Half~, D3 Quarter")]
    [TestCase("d2~ | d4", "1:15: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(@"\repeat unfold 2 { d8 r }", "D3 Eighth, - Eighth, D3 Eighth, - Eighth")]
    [TestCase(
        @"\repeat unfold 2 { \repeat unfold 2 { d4 } e }",
        "D3 Quarter, D3 Quarter, E3 Quarter, D3 Quarter, D3 Quarter, E3 Quarter")]
    public void NotesTheirLengthsAndTies(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The longest and the shortest notes, a breve being as long as two whole ones
    [TestCase(
        @"\time 4/2 c\breve <c e> r | R\breve | s\breve |",
        "C3 DoubleWhole in 4/2, <C3 E3> DoubleWhole, - DoubleWhole, - Bar4_Half, s DoubleWhole")]
    [TestCase(@"\time 6/2 c\breve. \breve d1", "C3 DoubleWhole. in 6/2, C3 DoubleWhole, D3 Whole")]
    [TestCase(
        "c128 d128. r128 <c e>128",
        "C3 HundredTwentyEighth, D3 HundredTwentyEighth., - HundredTwentyEighth,"
            + " <C3 E3> HundredTwentyEighth")]
    [TestCase(@"\time 3/2 \tuplet 3/2 { c\breve 4 }", "C3 DoubleWhole/3 in 3/2, C3 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 { c128 d e } \tuplet 5/4 { c128 d e f g }",
        "C3 HundredTwentyEighth/3, D3 HundredTwentyEighth/3, E3 HundredTwentyEighth/3!,"
            + " C3 HundredTwentyEighth/5:4, D3 HundredTwentyEighth/5:4,"
            + " E3 HundredTwentyEighth/5:4, F3 HundredTwentyEighth/5:4,"
            + " G3 HundredTwentyEighth/5:4!")]
    [TestCase(@"c\breve:32", "C3 DoubleWhole by ThirtySecond")]
    [TestCase(
        @"\acciaccatura d128 c4 \grace { d128[ e] } c4",
        "{/( D3 HundredTwentyEighth} C3 Quarter, {D3 HundredTwentyEighth [,"
            + " E3 HundredTwentyEighth ]} C3 Quarter")]
    [TestCase(
        "c128 d r64 r32 r16 r8 r2. |",
        "C3 HundredTwentyEighth, D3 HundredTwentyEighth, - SixtyFourth, - ThirtySecond,"
            + " - Sixteenth, - Eighth, - Half.")]
    [TestCase("c128 |", "1:16: bar check failed: this | comes 1/128 into a 4/4 bar")]
    [TestCase("s1*3/128 c4", "s SixtyFourth, s HundredTwentyEighth, C3 Quarter")]
    [TestCase("s1*3/256 c4", "s HundredTwentyEighth, s TwoHundredFiftySixth, C3 Quarter")]
    [TestCase("c128..", "1:16: a 128th has at most one dot, like d128.")]
    [TestCase("c128:64", "1:15: this :64 must be shorter than its note, like c4:16 or c8:32")]
    [TestCase(
        @"\time 4/1 c\longa <c e> r | s\longa | \time 6/1 c\longa. |",
        "C3 Longa in 4/1, <C3 E3> Longa, - Longa, s Longa, C3 Longa. in 6/1")]
    [TestCase(@"c\longa:32", "C3 Longa by ThirtySecond")]
    [TestCase(
        "c256 d r256 <c e>256",
        "C3 TwoHundredFiftySixth, D3 TwoHundredFiftySixth, - TwoHundredFiftySixth,"
            + " <C3 E3> TwoHundredFiftySixth")]
    [TestCase(
        @"\tuplet 3/2 { c256 d e }",
        "C3 TwoHundredFiftySixth/3, D3 TwoHundredFiftySixth/3, E3 TwoHundredFiftySixth/3!")]
    [TestCase("c256 |", "1:16: bar check failed: this | comes 1/256 into a 4/4 bar")]
    [TestCase("c256.", "1:15: a 256th has no dots, like d256")]
    [TestCase(
        "c512", @"1:12: duration 512 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    public void LongestAndTheShortestNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase("d e4", "1:11: 'd' needs a length, like d4" + NoLength)]
    [TestCase("fis'~ fis'", "1:11: 'fis'' needs a length, like fis'4" + NoLength)]
    [TestCase("r d4", "1:11: 'r' needs a length, like r4" + NoLength)]
    [TestCase(@"\repeat unfold 2 { d } e4", "1:30: 'd' needs a length, like d4" + NoLength)]
    [TestCase(@"\relative c' { d } e4", "1:26: 'd' needs a length, like d4" + NoLength)]
    public void LengthsThatAreMissingOrWrong(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Sharps and flats; a and e can drop the second vowel, so as is aes and es is ees
    [TestCase("fis4 fisis bes beses", "F#3 Quarter, F##3 Quarter, Bb3 Quarter, Bbb3 Quarter")]
    [TestCase("aes4 as ees es", "Ab3 Quarter, Ab3 Quarter, Eb3 Quarter, Eb3 Quarter")]
    [TestCase("aeses4 ases eeses eses", "Abb3 Quarter, Abb3 Quarter, Ebb3 Quarter, Ebb3 Quarter")]
    // The octave is that of the letter, though ces' sounds like b
    [TestCase("ces'4 bis", "Cb4 Quarter, B#3 Quarter")]
    [TestCase("ees4~ es", "Eb3 Quarter~, Eb3 Quarter")]
    [TestCase(
        "cis4~ des", "1:15: this ~ ties C#3 to Db3: a tie needs the same pitch on both sides")]
    public void SharpsAndFlats(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Comments: % to the end of the line, and %{ ... %}
    [TestCase("d4 % e f\n g", "D3 Quarter, G3 Quarter")]
    [TestCase(
        "d4 % ends with the line, whichever way it ends\r e %\n f",
        "D3 Quarter, E3 Quarter, F3 Quarter")]
    [TestCase("d4 %{ e\n f %} g", "D3 Quarter, G3 Quarter")]
    // Between any two things, even a note and its length
    [TestCase("d%{%}8 %{ 50 %%} e", "D3 Eighth, E3 Eighth")]
    // The first %} ends it, so the second one here only starts a % comment
    [TestCase("d4 %{ %{ %} e %} f\n g", "D3 Quarter, E3 Quarter, G3 Quarter")]
    [TestCase("d4 % { \n e", "D3 Quarter, E3 Quarter")]
    [TestCase("d4 % čujemo se\n", "D3 Quarter")]
    [TestCase("d4 %{ e", "1:14: this %{ comment never ends: close it with %}")]
    public void Comments(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Chords: notes that start and end together
    [TestCase("<c e g>4 d", "<C3 E3 G3> Quarter, D3 Quarter")]
    // In the order they are written, and with a length like any note
    [TestCase(
        "d8 < g' bes, > <c e>4. r <d f>",
        "D3 Eighth, <G4 Bb2> Eighth, <C3 E3> Quarter., - Quarter., <D3 F3> Quarter.")]
    [TestCase("<c>4", "C3 Quarter")]
    [TestCase(@"\repeat unfold 2 { <c e>4 }", "<C3 E3> Quarter, <C3 E3> Quarter")]
    // Inside \relative each note follows the one before it, and the next note the chord's first one
    [TestCase(
        @"\relative { <c e g>4 <e g c> b }", "<C3 E3 G3> Quarter, <E3 G3 C4> Quarter, B2 Quarter")]
    [TestCase(@"\relative c' { <e g c,>4 a }", "<E4 G4 C4> Quarter, A4 Quarter")]
    [TestCase("<c e>4~ <c g>", "<C3 E3> Quarter~, <C3 G3> Quarter")]
    [TestCase("c4~ <c e>", "C3 Quarter~, <C3 E3> Quarter")]
    [TestCase(
        "<c e>4~ <d f>",
        "1:17: this ~ ties <C3 E3> to <D3 F3>: a tie needs the same pitch on both sides")]
    [TestCase("<c e>4~ r", "1:17: this ~ ties to a rest: a note of the same pitch must follow")]
    // A ~ inside a chord holds only its own note on, and that note must come next
    [TestCase("<c~ e>4 <c f>", "<C3~ E3> Quarter, <C3 F3> Quarter")]
    [TestCase("<c e~ g>4 <d e f>", "<C3 E3~ G3> Quarter, <D3 E3 F3> Quarter")]
    [TestCase(
        "<c~ e~>4 <c e> <c~ e>~ <c e>",
        "<C3~ E3~> Quarter, <C3 E3> Quarter, <C3~ E3> Quarter~, <C3 E3> Quarter")]
    [TestCase("<c~ e>4 c", "<C3~ E3> Quarter, C3 Quarter")]
    [TestCase(@"\relative { <c~ e>4 <c f> }", "<C3~ E3> Quarter, <C3 F3> Quarter")]
    [TestCase(
        @"<c-1~ e>4 <c~\harmonic e> <c e>",
        "<C3~ E3> Quarter finger 1 for note 0, <C3~ E3> Quarter harmonic 0, <C3 E3> Quarter")]
    [TestCase(@"\tieUp <c~ e>4 <c f>", "<C3~ E3> Quarter tie (above), <C3 F3> Quarter tie (above)")]
    // q and a length alone repeat the notes, but not their ties
    [TestCase("<c~ e>4 q q", "<C3~ E3> Quarter, <C3 E3> Quarter, <C3 E3> Quarter")]
    [TestCase("<c~ e>4 8 8", "<C3~ E3> Quarter, <C3 E3> Eighth, <C3 E3> Eighth")]
    [TestCase(
        "<c~ e>4 <d f>",
        "1:13: this ~ ties C3 to <D3 F3>: a tie needs the same pitch on both sides")]
    [TestCase(
        "<c~ e~>4 <c f>",
        "1:16: this ~ ties E3 to <C3 F3>: a tie needs the same pitch on both sides")]
    [TestCase("<c~ e>4 r", "1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase("<c~ e>4", "1:13: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase("<c~~ e>4 <c e>", "1:14: a note in a chord has at most one ~")]
    [TestCase(
        @"<c~ e>4\laissezVibrer <c e>",
        @"1:18: a \laissezVibrer is a tie to nothing, but this note is tied to the next one"
            + " already")]
    [TestCase(
        @"<c~ e>4 <c e>\repeatTie",
        @"1:24: a \repeatTie is a tie from nothing, but this note is tied to the one before"
            + " already")]
    // Open ties too; a note that is really tied has none on that side, but the others may
    [TestCase(@"<c\laissezVibrer e>4 q", "<C3 E3> Quarter rings 0, <C3 E3> Quarter")]
    [TestCase(@"<c e\repeatTie\laissezVibrer>4", "<C3 E3> Quarter rings 1 tied from nothing 1")]
    [TestCase(
        @"<c~ e\laissezVibrer>4 <c e\repeatTie>",
        "<C3~ E3> Quarter rings 1, <C3 E3> Quarter tied from nothing 1")]
    [TestCase(
        @"<c e\laissezVibrer>4~ <c f>", "<C3 E3> Quarter~ rings 1, <C3 F3> Quarter")]
    [TestCase(
        @"<c\laissezVibrer e>4~ <c f>",
        @"1:13: a \laissezVibrer is a tie to nothing, but this note is tied to the next one"
            + " already")]
    [TestCase(
        @"<c~ e>4 <c\repeatTie e>",
        @"1:21: a \repeatTie is a tie from nothing, but this note is tied to the one before"
            + " already")]
    [TestCase(
        @"<c\laissezVibrer\laissezVibrer e>4",
        @"1:27: a note in a chord has at most one \laissezVibrer")]
    [TestCase(
        @"<c\laissezVibrer e>4\bendAfter -4",
        @"1:31: a note has only one line after it: a \bendAfter or a \laissezVibrer")]
    [TestCase(
        @"<c\glissando e>4 <d f>",
        @"1:13: a \glissando is for the whole chord: write it after the chord, like"
            + @" <c e>4\glissando")]
    [TestCase(
        @"<c\p e>4",
        @"1:13: a \p is for the whole chord: write it after the chord, like <c e>4\p")]
    [TestCase(
        @"<c e^\<>4 d\!",
        @"1:15: a ^\< is for the whole chord: write it after the chord, like <c e>4^\<")]
    [TestCase(
        "<c[ e>8 d]",
        "1:13: a [ is for the whole chord: write it after the chord, like <c e>4[")]
    [TestCase(
        "<c^\"solo\" e>4",
        "1:13: a ^\"solo\" is for the whole chord: write it after the chord, like <c e>4^\"solo\"")]
    // A slur goes from the note it is after to the note that its end is after
    [TestCase(
        "<c( e>4 d) <c e(>4 <d) f>",
        "<C3 E3> Quarter( 0, D3 Quarter), <C3 E3> Quarter( 1, <D3 F3> Quarter) 0")]
    [TestCase(
        "<c^( e>4 <d)( f> e)",
        "<C3 E3> Quarter( 0 (above), <D3 F3> Quarter) 0( 0, E3 Quarter)")]
    [TestCase(@"<c\(( e>4 <d) f> e\)", @"<C3 E3> Quarter( 0\( 0, <D3 F3> Quarter) 0, E3 Quarter\)")]
    [TestCase("<c( e>4 q) 4", "<C3 E3> Quarter( 0, <C3 E3> Quarter), <C3 E3> Quarter")]
    [TestCase(@"\grace <c( e>8 d4)", "{<C3 E3> Eighth( 0} D3 Quarter)")]
    [TestCase(@"\grace c8( <d) f>4", "{C3 Eighth(} <D3 F3> Quarter) 0")]
    [TestCase(@"\grace <c e>8( d4)", "{( <C3 E3> Eighth} D3 Quarter)")]
    [TestCase(
        "<c( e(>4 d)",
        "1:16: a chord has at most one (, whether it is inside its < > or after them"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase(
        "<c( e>4( d)",
        "1:13: a chord has at most one (, whether it is inside its < > or after them"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase("<c() e>4 d", "1:14: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase("<c) e>4 d", "1:13: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase("<c( e>4 d", "1:13: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase("<c e c>4", "1:16: C3 is already in this chord")]
    [TestCase("<c e'> d4", "1:11: '<c e'>' needs a length, like <c e'>4" + NoLength)]
    // Articulations inside a chord are for one note, those after it for all; q leaves them out
    [TestCase("<c-. e>4 q", "<C3 E3> Quarter Staccato for note 0, <C3 E3> Quarter")]
    [TestCase(
        "<c-. e-. g-- >4-^",
        "<C3 E3 G3> Quarter Marcato Staccato for note 0 Staccato for note 1 Tenuto for note 2")]
    [TestCase(
        @"<c-.-> e^\staccato g_!>4",
        "<C3 E3 G3> Quarter Staccato for note 0 Accent for note 0 Staccato for note 1 (above)"
            + " Staccatissimo for note 2 (below)")]
    [TestCase(
        "<c-1-.~ e-> >4 <c e>",
        "<C3~ E3> Quarter finger 1 for note 0 Staccato for note 0 Accent for note 1,"
            + " <C3 E3> Quarter")]
    [TestCase(
        @"\grace <c-. e>8 <c e_- >4",
        "{<C3 E3> Eighth Staccato for note 0} <C3 E3> Quarter Tenuto for note 1 (below)")]
    [TestCase(@"<c e\accent>4 8", "<C3 E3> Quarter Accent for note 1, <C3 E3> Eighth")]
    [TestCase(
        "<c-. e->>4",
        "1:19: a > right after the accent -> needs a space in front of it, as in <c e-> >4")]
    [TestCase(
        "<c e^>>4",
        "1:17: a > right after the accent ^> needs a space in front of it, as in <c e^> >4")]
    [TestCase(@"<c-.\staccato e>4", "1:15: a note in a chord has at most one staccato")]
    // A fermata or bow stroke is for the whole chord, but an ornament knows its note
    [TestCase(@"<c\fermata e>4 q", "<C3 E3> Quarter fermata, <C3 E3> Quarter")]
    [TestCase(@"<c e_\downbow>4", "<C3 E3> Quarter Down bow (below)")]
    [TestCase(
        @"<c\trill e-.^\open>4\prall",
        "<C3 E3> Quarter ShortTrill Trill for note 0 Open for note 1 (above) Staccato for note 1")]
    [TestCase(
        @"\grace <c\mordent e>8 c4", "{<C3 E3> Eighth Mordent for note 0} C3 Quarter")]
    [TestCase(
        @"<c\fermata e\shortfermata>4",
        "1:23: a chord has at most one fermata, whether it is inside its < > or after them")]
    [TestCase(
        @"<c\upbow e>4\downbow",
        "1:13: a chord has at most one bow stroke, whether it is inside its < > or after them")]
    [TestCase(
        @"<c\trill e\trill>4",
        @"1:21: a chord has at most one \trill, whether it is inside its < > or after them")]
    // The length belongs to the whole chord
    [TestCase("<c4 e>", "1:13: extraneous input '4' expecting {CROSS, '\\hide', NOTE_NAME,"
        + " DRUM_NAME, '>',"
        + " '\\parenthesize'}")]
    [TestCase("<>4", "1:12: mismatched input '>' expecting {CROSS, '\\hide', NOTE_NAME,"
        + " DRUM_NAME, '\\parenthesize'}")]
    public void Chords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Accidentals to show in any case, with a ! or ?: only for the note that has it
    [TestCase(
        "cis'!4 cis'? c!4 8",
        "C#4 Quarter shown 0, C#4 Quarter shown 0 in parentheses, C3 Quarter shown 0, C3 Eighth")]
    [TestCase(
        "<c! e g?-5>4 q8 4 c ?4",
        "<C3 E3 G3> Quarter finger 5 for note 2 shown 0 shown 2 in parentheses,"
            + " <C3 E3 G3> Eighth, <C3 E3 G3> Quarter, C3 Quarter shown 0 in parentheses")]
    // A -! is still a wedge
    [TestCase("c!4-! c-!", "C3 Quarter shown 0 Staccatissimo, C3 Quarter Staccatissimo")]
    [TestCase(
        @"\relative c' { b!4 c'? } \transpose c d { c!4 }",
        "B3 Quarter shown 0, C5 Quarter shown 0 in parentheses, D3 Quarter shown 0")]
    [TestCase(@"\grace cis!8 cis4", "{C#3 Eighth shown 0} C#3 Quarter")]
    [TestCase("c!!4", "1:13: a note has at most one ! or ?")]
    [TestCase("<c e!?>4", "1:16: a note has at most one ! or ?")]
    [TestCase(
        "c4!",
        "1:13: a ! or ? comes after the name of a note and its ' or , marks,"
            + " and before its length, like cis'!4")]
    [TestCase(
        "c!'4",
        "1:13: a ! or ? comes after the name of a note and its ' or , marks,"
            + " and before its length, like cis'!4")]
    [TestCase(
        "r?4",
        "1:12: a ! or ? comes after the name of a note and its ' or , marks,"
            + " and before its length, like cis'!4")]
    [TestCase(
        "<c e>?4",
        "1:16: a ! or ? comes after the name of a note and its ' or , marks,"
            + " and before its length, like cis'!4")]
    public void AccidentalsShownInAnyCase(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NothingForParentheses =
        @"a \parenthesize goes in front of a note, chord or rest, as in \parenthesize c4, or of one"
        + @" note in a chord, as in <c \parenthesize e>4";

    // Around a note, a rest, or a chord and some of its notes; a length alone repeats only the note
    [TestCase(
        @"\parenthesize c4\p 4 \parenthesize r8 \parenthesize 8 d4",
        "C3 Quarter p in parentheses, C3 Quarter, - Eighth in parentheses,"
            + " C3 Eighth in parentheses, D3 Quarter")]
    [TestCase(
        @"<c \parenthesize e! \parenthesize g>2 \parenthesize <c e>2",
        "<C3 E3 G3> Half note 1 in parentheses note 2 in parentheses shown 1,"
            + " <C3 E3> Half in parentheses")]
    // But a repeated chord has the same ones
    [TestCase(
        @"\parenthesize <c e>4 q <c \parenthesize e>4 8 \parenthesize q",
        "<C3 E3> Quarter in parentheses, <C3 E3> Quarter in parentheses,"
            + " <C3 E3> Quarter note 1 in parentheses, <C3 E3> Eighth note 1 in parentheses,"
            + " <C3 E3> Eighth in parentheses note 1 in parentheses")]
    [TestCase(
        @"\grace \parenthesize d8 \afterGrace \parenthesize c2 { \parenthesize e16 } \parenthesize"
            + @" a2\rest",
        "{D3 Eighth in parentheses} C3 Half in parentheses ends with {E3 Sixteenth in parentheses},"
            + " - at A3 Half in parentheses")]
    [TestCase(@"\parenthesize R1", "1:25: " + NothingForParentheses)]
    [TestCase(@"\parenthesize { c4 d }", "1:25: " + NothingForParentheses)]
    [TestCase(@"c4 \parenthesize", "1:28: " + NothingForParentheses)]
    [TestCase(
        @"\afterGrace \parenthesize r2 { d16 } e2",
        @"1:11: an \afterGrace starts with a note or chord, not a rest")]
    public void NotesInParentheses(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Rests for whole bars, however long they are: one event for each bar
    [TestCase("R1 c2 d", "- Bar4_Quarter, C3 Half, D3 Half")]
    [TestCase(
        "R1*3 R c1",
        "1:16: 'R' needs a length, like R4: the one before it has a *, which is not repeated")]
    [TestCase(
        "c1 R R2*4 R1 * 1",
        "C3 Whole, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\time 3/4 R2.*2 R1*3/4 \time 5/4 R1*5/4",
        "- Bar3_Quarter in 3/4, - Bar3_Quarter, - Bar3_Quarter, - Bar5_Quarter in 5/4")]
    // The marks are at the first bar, and the changes before it too
    [TestCase(
        @"\key d \major R1*2\p\< c1\f",
        "- Bar4_Quarter p < in D major, - Bar4_Quarter, C3 Whole f")]
    [TestCase(@"\repeat volta 2 { R1*2 }", "|: - Bar4_Quarter, - Bar4_Quarter :| 2")]
    [TestCase(@"R1\fermata", "- Bar4_Quarter fermata")]
    [TestCase(
        @"R1*2\fermata",
        @"1:15: this R rests for 2 bars: write the one with the \fermata by itself")]
    [TestCase(
        @"R1*2\longfermata",
        @"1:15: this R rests for 2 bars: write the one with the \longfermata by itself")]
    [TestCase("R1 d", "- Bar4_Quarter, D3 Whole")]
    [TestCase(
        "R1*2 d",
        "1:16: 'd' needs a length, like d4: the one before it has a *, which is not repeated")]
    [TestCase("R2", "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        "c4 R1", "1:14: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        @"\time 3/4 R1",
        "1:21: an R rests for whole bars, like R1*3/4 in 3/4: write r for any other rest")]
    // The second ending starts a bar inside the one before it
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { R2 } { c1 } }",
        "1:51: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1*0", "1:14: a length can be multiplied by 1 to 9999, not 0")]
    [TestCase("R1*1/0", "1:14: a length can be multiplied by 1 to 9999, not 1/0")]
    [TestCase("R1*10000", "1:14: a length can be multiplied by 1 to 9999, not 10000")]
    [TestCase(
        "R1*5/7", "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1*5/11", "1:14: an R rests for whole bars, and no bar is this long")]
    [TestCase(
        @"\tuplet 3/2 { R1 c2 }",
        "1:25: a tuplet cannot have an R, which rests for whole bars: use r")]
    // Several bars in one: each later bar goes on from the one before, for all staves to agree on
    [TestCase(
        @"\compressMMRests { R1*3 c1 R1 } R1*2",
        "- Bar4_Quarter, - Bar4_Quarter goes on, - Bar4_Quarter goes on, C3 Whole, - Bar4_Quarter,"
            + " - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\compressMMRests R1*2\fermata R1*2",
        "- Bar4_Quarter fermata, - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\compressEmptyMeasures R1*2 \compressMMRests { R1 } R1*2 \expandEmptyMeasures R1*2",
        "- Bar4_Quarter, - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter,"
            + " - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\relative \compressMMRests { c'1 R1*2 g }",
        "1:49: 'g' needs a length, like g4: the one before it has a *, which is not repeated")]
    [TestCase(
        @"\relative \compressMMRests { c'1 R1*2 g1 }",
        "C4 Whole, - Bar4_Quarter, - Bar4_Quarter goes on, G3 Whole")]
    [TestCase(
        @"\compressMMRests R2",
        "1:28: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1-.", "1:13: a rest cannot have a -., only a note can")]
    public void RestsForWholeBars(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A length alone: the last note or chord again, but not its marks
    [TestCase(@"c4-1\p 8. 16\f 2", "C3 Quarter p finger 1, C3 Eighth., C3 Sixteenth f, C3 Half")]
    [TestCase("<c e>4 8 d 4~ 4", "<C3 E3> Quarter, <C3 E3> Eighth, D3 Quarter~, D3 Quarter")]
    // This 4 belongs to the r, as spaces do not matter
    [TestCase(
        "c8 r 4 4 <d f>8 e q 8 8",
        "C3 Eighth, - Quarter, C3 Quarter, <D3 F3> Eighth, E3 Eighth, <D3 F3> Eighth,"
            + " <D3 F3> Eighth")]
    [TestCase(
        @"\relative { c'4 4 g'4 4 \transpose c d { 4 } a }",
        "C4 Quarter, C4 Quarter, G4 Quarter, G4 Quarter, G4 Quarter, A4 Quarter")]
    [TestCase(
        @"\tuplet 3/2 { c8 8 8 } 8[ 8] \grace 8 4 \grace { 8 8 } d4",
        "C3 Eighth/3, C3 Eighth/3, C3 Eighth/3!, C3 Eighth [, C3 Eighth ],"
            + " {C3 Eighth} C3 Quarter, {C3 Eighth, C3 Eighth} D3 Quarter")]
    [TestCase(
        @"e4 \repeat unfold 2 { 8 d } 4",
        "E3 Quarter, E3 Eighth, D3 Eighth, E3 Eighth, D3 Eighth, D3 Quarter")]
    [TestCase(
        "r4 4 c",
        "1:14: a length alone repeats the last note or chord, as in c4 8,"
            + " but there is none before it")]
    [TestCase(
        @"c4 \grace { 8 d } c4",
        "1:23: this length could mean the note before these grace notes or the one after it:"
            + " write out its notes")]
    [TestCase(
        @"c4 \tempo ""Allegro"" 4 c",
        @"1:31: a length right after the words of a \tempo is for its speed, as in \tempo ""Allegro"""
        + " 4 = 90: write out the note, like c4")]
    [TestCase(
        "c4 5", @"1:14: duration 5 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    public void LengthAlone(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // q: the notes of the last chord again, but not its marks
    [TestCase(
        @"<c e-3>4-.\p q q8\f q-1",
        "<C3 E3> Quarter p finger 3 for note 1 Staccato, <C3 E3> Quarter, <C3 E3> Eighth f,"
            + " <C3 E3> Eighth finger 1")]
    [TestCase("<c e>4 d r q", "<C3 E3> Quarter, D3 Quarter, - Quarter, <C3 E3> Quarter")]
    [TestCase(
        @"<c e>4~ q \grace q8 <d f>4 \grace <e g>8 q4",
        "<C3 E3> Quarter~, <C3 E3> Quarter, {<C3 E3> Eighth} <D3 F3> Quarter,"
            + " {<E3 G3> Eighth} <E3 G3> Quarter")]
    // As high as they were, and \relative goes on from the note before the q
    [TestCase(
        @"\transpose c d { <c e>4 q } \transpose c g { q } q",
        "<D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter")]
    [TestCase(
        @"\relative { <c' e g>4 a' q f }",
        "<C4 E4 G4> Quarter, A4 Quarter, <C4 E4 G4> Quarter, F4 Quarter")]
    // The first q is the same in both passes, though another chord is before the second one
    [TestCase(
        @"<g b>4 \repeat unfold 2 { q8 <c e> } q4",
        "<G3 B3> Quarter, <G3 B3> Eighth, <C3 E3> Eighth, <G3 B3> Eighth, <C3 E3> Eighth,"
            + " <C3 E3> Quarter")]
    [TestCase(
        "c4 q", "1:14: a q repeats the last chord, as in <c e g>4 q, but there is none before it")]
    [TestCase(
        @"\grace { <c e>8 q d q } c4",
        "{<C3 E3> Eighth, <C3 E3> Eighth, D3 Eighth, <C3 E3> Eighth} C3 Quarter")]
    [TestCase(
        @"<c e>4 \grace { d8 q q <d f> } c4",
        "1:30: this q could mean the chord before these grace notes or the one after it: write"
            + " out its notes")]
    [TestCase(@"<c e>8 q:8", "1:19: this :8 must be shorter than its note, like c4:16 or c8:32")]
    public void QRepeatsTheLastChord(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A rest as high as a note, which is written like it
    [TestCase(@"c'4\rest d fis8.\rest\p", "- at C4 Quarter, D3 Quarter, - at F#3 Eighth. p")]
    [TestCase(
        @"\relative { c'4\rest g\rest e }", "- at C4 Quarter, - at G3 Quarter, E3 Quarter")]
    [TestCase(@"\transpose c d { c4\rest\fermata }", "- at D3 Quarter fermata")]
    [TestCase(@"\fixed c' { c4\rest d }", "- at C4 Quarter, D4 Quarter")]
    [TestCase(@"c4 d\rest 8", "C3 Quarter, - at D3 Quarter, C3 Eighth")]
    [TestCase(
        @"<< { c'4 b\rest } \\ { a,\rest e } >>",
        "C4 Quarter with {- at A2 Quarter, E3 Quarter}, - at B3 Quarter")]
    [TestCase(@"c8[ d\rest e]", "C3 Eighth [, - at D3 Eighth, E3 Eighth ]")]
    [TestCase(@"c4\rest-.", "1:18: a rest cannot have a -., only a note can")]
    [TestCase(@"c4~ c\rest", "1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase("c!4\\rest", "1:12: a rest has no accidental, so leave out this !")]
    [TestCase(@"<c e>4\rest", "1:17: " + MisplacedRest)]
    [TestCase(@"r4\rest", "1:13: " + MisplacedRest)]
    [TestCase(@"c4\p\rest", "1:15: " + MisplacedRest)]
    [TestCase(@"c4\rest\rest", "1:18: " + MisplacedRest)]
    [TestCase(
        @"\grace c8\rest d4",
        @"1:20: a grace note cannot have a \rest" + GraceNoteMarks)]
    [TestCase(
        @"\afterGrace c4\rest { d16 } e4",
        @"1:11: an \afterGrace starts with a note or chord, not a rest")]
    public void RestsAsHighAsNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string MisplacedRest =
        @"a \rest makes one note a rest at its height, so it comes right after that note and its"
        + @" length, like c4\rest or c4\rest\p";

    private const string NoFirstPart =
        "this crosses a barline, but starts where no note could be as long as its first part: end"
        + " it there, and go on in the next bar";

    // s: time in which no rest is drawn
    [TestCase(
        @"c4 s s8. s16\p s4^""a""\< | s1\! d",
        "C3 Quarter, s Quarter, s Eighth., s Sixteenth p, s Quarter < over 'a', s Whole !,"
            + " D3 Whole")]
    [TestCase(@"s1*3\f c1", "s Whole f, s Whole, s Whole, C3 Whole")]
    [TestCase(
        @"\tuplet 3/2 { c8 s d } c8[ s c]",
        "C3 Eighth/3, s Eighth/3, D3 Eighth/3!, C3 Eighth [, s Eighth, C3 Eighth ]")]
    [TestCase(
        @"s1*2 c",
        @"1:16: 'c' needs a length, like c4: the one before it has a *, which is not repeated")]
    [TestCase(@"s4~ c", @"1:13: a rest cannot have a ~, only a note can")]
    [TestCase(@"c4~ s c", @"1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase(@"s1*0 c1", @"1:14: a length can be multiplied by 1 to 9999, not 0")]
    // As few of them as possible, from the longest to the shortest
    [TestCase(
        @"s1*3/4\p c4 s4*1/16 s4.*2/3 s1*9/8 c2 s8 s32. s64",
        "s Half p, s Quarter, C3 Quarter, s SixtyFourth, s Quarter, s Whole, s Eighth, C3 Half,"
            + " s Eighth, s ThirtySecond., s SixtyFourth")]
    [TestCase(
        @"s4*2/3 c1",
        "1:18: " + NoFirstPart)]
    [TestCase(@"s1*3/0 c1", @"1:14: a length can be multiplied by 1 to 9999, not 3/0")]
    public void SIsTimeWithoutARest(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \skip: the same, but later notes do not repeat its length, and it has no marks
    [TestCase(
        @"c4 \skip 2 d \skip 8*2 8 \skip 1*3/8 s",
        "C3 Quarter, s Half, D3 Quarter, s Eighth, s Eighth, D3 Eighth, s Quarter, s Eighth,"
            + " s Eighth")]
    [TestCase(@"\tuplet 3/2 { c8 \skip 8 d }", "C3 Eighth/3, s Eighth/3, D3 Eighth/3!")]
    [TestCase(
        @"\skip 4 c",
        @"1:19: 'c' needs a length, like c4: it is the first in its staff or music block,"
            + @" so there is no length to repeat")]
    [TestCase(
        @"c4 \skip 4*2/3",
        "C3 Quarter, s Quarter*2/3")]
    [TestCase(
        @"c4 \skip 3",
        @"1:20: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    public void Skip(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Its length and pitch count for what follows, but a q does not repeat its chord
    [TestCase(@"c4 \skip c8 d e", "C3 Quarter, s Eighth, D3 Eighth, E3 Eighth")]
    [TestCase(@"c4 \skip d8 4 e", "C3 Quarter, s Eighth, D3 Quarter, E3 Quarter")]
    [TestCase(@"c8 \skip c d", "C3 Eighth, s Eighth, D3 Eighth")]
    [TestCase(@"\relative c' { c4 \skip g' a }", "C4 Quarter, s Quarter, A4 Quarter")]
    [TestCase(
        @"<c e>4 \skip <d f>8 q \skip q2",
        "<C3 E3> Quarter, s Eighth, <C3 E3> Eighth, s Half")]
    [TestCase(
        @"<c \parenthesize e>4 \skip <d f>8 4 q",
        "<C3 E3> Quarter note 1 in parentheses, s Eighth, <D3 F3> Quarter,"
            + " <C3 E3> Quarter note 1 in parentheses")]
    [TestCase(@"\skip r8 d \skip s4*2 e2", "s Eighth, D3 Eighth, s Quarter, s Quarter, E3 Half")]
    [TestCase(@"\skip c4*2/3 d", "s Quarter*2/3, D3 Quarter*2/3")]
    [TestCase(@"\skip c4\p d", @"1:19: " + NoSkipSigns)]
    [TestCase(@"\skip c!4 d", @"1:18: " + NoSkipSigns)]
    [TestCase(@"\skip <c-. e>4 d", @"1:18: " + NoSkipSigns)]
    public void SkipOfANote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NoSkipSigns =
        @"nothing is played or drawn for a \skip, so its note has only a pitch and a length";

    // c4*2/3: written as a quarter, but shorter, and so are the notes after it
    [TestCase(
        "c4*2/3 d r <c e> q q c8 c",
        "C3 Quarter*2/3, D3 Quarter*2/3, - Quarter*2/3, <C3 E3> Quarter*2/3, <C3 E3> Quarter*2/3,"
            + " <C3 E3> Quarter*2/3, C3 Eighth, C3 Eighth")]
    [TestCase(
        "c4*4/6 c2.*1/3 c8*2 c4*3/3",
        "C3 Quarter*2/3, C3 Half.*1/3, C3 Eighth*2/1, C3 Quarter")]
    [TestCase(
        "c8[*2/3 d e] c4", "1:14: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase(
        "c8*2/3[ d e] c8*2/3-.( d e)",
        "C3 Eighth*2/3 [, D3 Eighth*2/3, E3 Eighth*2/3 ], C3 Eighth*2/3( Staccato,"
            + " D3 Eighth*2/3, E3 Eighth*2/3)")]
    [TestCase("c4*2/3 s d", "C3 Quarter*2/3, s Quarter*2/3, D3 Quarter*2/3")]
    [TestCase("s4*2/3 d4", "s Quarter*2/3, D3 Quarter")]
    [TestCase("c1*1/2 d | e1", "C3 Whole*1/2, D3 Whole*1/2, E3 Whole")]
    [TestCase(
        @"\tuplet 3/2 { c4*3/2 d e }",
        "C3 Quarter*3/2/3, D3 Quarter*3/2/3, E3 Quarter*3/2/3!")]
    [TestCase("c4*2/3 d e | f1", "1:22: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase("c4*0", "1:14: a length can be multiplied by 1 to 9999, not 0")]
    [TestCase(
        "c4*1/11",
        "1:14: with this * its length does not come out even: use a fraction such as 2/3 or 4/5")]
    [TestCase(
        "c128*1/3", "1:16: with this * it is too short: it lasts at least as long as a 256th")]
    [TestCase("c1*65", "1:14: with this * it is too long: at most 64 whole notes")]
    [TestCase(
        "c4*2/3*3/2", "1:17: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase("c*2/3", "1:12: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase("c4*2/3:16", "1:17: a note with a * cannot have a tremolo")]
    [TestCase(
        "r2 c1*2/3",
        "1:14: this lasts longer or shorter than written and crosses a barline: it must stay within"
            + " one 4/4 bar")]
    [TestCase("c4*2/3 d1", "1:18: " + NoFirstPart)]
    public void LengthsWithAFactor(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Relative octaves
    // Up or down a fourth at most: a fifth up goes down a fourth instead
    [TestCase(@"\relative c' { c4 f b, g' }", "C4 Quarter, F4 Quarter, B3 Quarter, G4 Quarter")]
    [TestCase(@"\relative c { g4 }", "G2 Quarter")]
    [TestCase(@"\relative { d4 b' }", "D3 Quarter, B3 Quarter")]
    [TestCase(@"\relative { ceses4 bisis ges, }", "Cbb3 Quarter, B##2 Quarter, Gb1 Quarter")]
    // The octave marks are absolute again after it
    [TestCase(@"\relative c'' { c4 } c", "C5 Quarter, C3 Quarter")]
    // One inside another starts anew, and the outer one goes on from its own last note
    [TestCase(
        @"\relative c'' { c4 \relative { d f } b }",
        "C5 Quarter, D3 Quarter, F3 Quarter, B4 Quarter")]
    public void RelativeOctaves(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \fixed: the octave marks count from the octave of its pitch
    [TestCase(@"\fixed c' { c4 e' g, }", "C4 Quarter, E5 Quarter, G3 Quarter")]
    [TestCase(@"\fixed fis, { c4 b }", "C2 Quarter, B2 Quarter")]
    [TestCase(
        @"\fixed c' { <c e>4 \fixed c'' { c } c } c",
        "<C4 E4> Quarter, C5 Quarter, C4 Quarter, C3 Quarter")]
    // \relative does not go by it, nor does what is in it count for \relative
    [TestCase(@"\fixed c' { \relative { c4 g' } c }", "C3 Quarter, G3 Quarter, C4 Quarter")]
    [TestCase(@"\relative c' { c4 \fixed c''' { c } g }", "C4 Quarter, C6 Quarter, G3 Quarter")]
    [TestCase(@"\fixed c,' { c4 }", "1:20: a note goes up with ' or down with , but not both")]
    public void Fixed(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \transpose: as far up or down as from its first pitch to its second one
    [TestCase(
        @"\transpose c d { c4 e fis b } c",
        "D3 Quarter, F#3 Quarter, G#3 Quarter, C#4 Quarter, C3 Quarter")]
    [TestCase(@"\transpose c' a { c'4 f' }", "A3 Quarter, D4 Quarter")]
    // Moved as many semitones, but to another letter
    [TestCase(@"\transpose c cis { d4 } \transpose c des { d }", "D#3 Quarter, Eb3 Quarter")]
    [TestCase(
        @"\transpose c c' { c4 r <c e>-. }", "C4 Quarter, - Quarter, <C4 E4> Quarter Staccato")]
    // Octaves are read before the notes move
    [TestCase(
        @"\transpose c g { \relative { c4 f b } \fixed c' { c } }",
        "G3 Quarter, C4 Quarter, F#4 Quarter, G4 Quarter")]
    [TestCase(@"\fixed c' { \transpose c d { c4 } }", "D4 Quarter")]
    [TestCase(
        @"\relative c' { c4 \transpose c d { c g' } b }",
        "C4 Quarter, D3 Quarter, A4 Quarter, B3 Quarter")]
    [TestCase(@"\transpose c g \relative c' { c4 f }", "G4 Quarter, C5 Quarter")]
    [TestCase(@"\relative c' \transpose c d \fixed c'' { c4 }", "D5 Quarter")]
    // One inside another moves the notes on
    [TestCase(@"\transpose c d { \transpose c d { c4 } c }", "E3 Quarter, D3 Quarter")]
    // On the way a note may have more than two sharps, as long as it does not end with them
    [TestCase(@"\transpose cis c { \transpose c cisis { cis4 } }", "C##3 Quarter")]
    // Keys go with the notes
    [TestCase(@"c4 \transpose c ees { \key a \minor a }", "C3 Quarter, C4 Quarter in C minor")]
    // A tie holds the note on, whether it is written the same or not
    [TestCase(@"\transpose c d { c4~ } d", "D3 Quarter~, D3 Quarter")]
    [TestCase(
        @"\transpose c d { c4~ } c",
        "1:30: this ~ ties D3 to C3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\transpose c cis { cisis4 }",
        @"1:30: \transpose gives this cisis 3 sharps, but a note has at most 2: transpose to the"
            + @" same pitch by another name, such as des for cis")]
    [TestCase(
        @"\transpose c ces { \key ceses \major c4 }",
        @"1:35: \transpose gives this ceses 3 flats, but a note has at most 2: transpose to the"
            + @" same pitch by another name, such as des for cis")]
    public void Transpose(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Mistakes in music
    // Only a and e can drop a vowel: cs is only C sharp in "english"
    [TestCase(
        "cs4",
        @"1:11: cs is not a note name in ""nederlands"", but it is one in ""english"": write"
            + @" \language ""english"" before it")]
    [TestCase("c4 cd", "1:14: 'cd'" + NotInMusic)]
    [TestCase(@"\relativec' { c4 }", @"1:11: '\relativec'" + NotInMusic)]
    [TestCase(@"\afterGraces c8 d4", @"1:11: '\afterGraces'" + NotInMusic)]
    [TestCase("c4 &d e", "1:14: '&'" + NotInMusic)]
    [TestCase("c,'4", "1:13: a note goes up with ' or down with , but not both")]
    [TestCase(
        "d3", @"1:12: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    [TestCase("d4...", "1:15: at most 2 dots, like d4..")]
    [TestCase("d4 e f |", "1:18: bar check failed: this | comes 3/4 into a 4/4 bar")]
    [TestCase("d8 |", "1:14: bar check failed: this | comes 2/16 into a 4/4 bar")]
    [TestCase("d16. |", "1:16: bar check failed: this | comes 3/32 into a 4/4 bar")]
    [TestCase("d32 |", "1:15: bar check failed: this | comes 1/32 into a 4/4 bar")]
    [TestCase("d64 d32 |", "1:19: bar check failed: this | comes 3/64 into a 4/4 bar")]
    [TestCase("d64. |", "1:16: bar check failed: this | comes 3/128 into a 4/4 bar")]
    [TestCase("d64.. |", "1:17: bar check failed: this | comes 7/256 into a 4/4 bar")]
    [TestCase("d4~", "1:13: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase("d4~ r", "1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase("d4~ d'", "1:13: this ~ ties D3 to D4: a tie needs the same pitch on both sides")]
    [TestCase(@"\repeat unfold 0 { d }", "1:26: a repeat needs 1 to 9999 passes, not 0")]
    [TestCase(@"\repeat unfold 10000 { d }", "1:26: a repeat needs 1 to 9999 passes, not 10000")]
    [TestCase("d4 X", "1:14: 'X'" + NotInMusic)]
    public void MistakesInMusic(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
