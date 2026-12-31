using NUnit.Framework;

/// <summary>Notes, chords and rests, and how high and long they are</summary>
[TestFixture]
public partial class LunaNoteTest : LunaTranslatorTest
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
    [TestCase("<c4 e>", "1:13: extraneous input '4' expecting {CROSS, '\\hide', TWEAK_COLOR, NOTE_NAME,"
        + " DRUM_NAME, '>',"
        + " '\\parenthesize'}")]
    [TestCase("<>4", "1:12: mismatched input '>' expecting {CROSS, '\\hide', TWEAK_COLOR, NOTE_NAME,"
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
}
