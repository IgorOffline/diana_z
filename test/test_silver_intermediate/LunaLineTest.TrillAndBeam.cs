using NUnit.Framework;

/// <summary>
/// Slurs with labels, dashed and dotted curves, trills, words with a dashed line, and beams set by
/// hand
/// </summary>
public partial class LunaLineTest
{
    // With labels they can overlap: each one ends at the next ) with the same label, and one
    // without a label is another one again
    [TestCase(
        @"c4\=1( d\=2( e\=1) f\=2)",
        @"C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(@"c4( d\=2( e) f\=2)", @"C3 Quarter(, D3 Quarter \=2(, E3 Quarter), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1(\=2( d e\=1) f\=2)",
        @"C3 Quarter \=1( \=2(, D3 Quarter, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1( d\=1)\=1( e f\=1)",
        @"C3 Quarter \=1(, D3 Quarter \=1) \=1(, E3 Quarter, F3 Quarter \=1)")]
    [TestCase(@"c4\= 01 ( d\=1 )", @"C3 Quarter \=1(, D3 Quarter \=1)")]
    [TestCase(
        @"c4\=1\( d\=1( e\=1\) f\=1)",
        @"C3 Quarter \=1\(, D3 Quarter \=1(, E3 Quarter \=1\), F3 Quarter \=1)")]
    [TestCase(
        @"c4\=1^( d_\=2( e\=1) f\=2)",
        @"C3 Quarter \=1( (above), D3 Quarter \=2( (below), E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"\slurUp c4\=1( \slurDashed d\=2_( e\=1) f\=2)",
        @"C3 Quarter \=1( (above), D3 Quarter \=2( (below) Dashed,"
            + @" E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"<c\=1( e\=2(>4 <d\=1) f\=2)> r2",
        @"<C3 E3> Quarter \=1( 0 \=2( 1, <D3 F3> Quarter \=1) 0 \=2) 1, - Half")]
    [TestCase(@"\grace c8\=1( d4\=1) r2.", @"{( C3 Eighth} D3 Quarter \=1), - Half.")]
    [TestCase(
        @"\grace c8\=1( d4\=2( e\=1) f\=2) r",
        @"{C3 Eighth \=1(} D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2), - Quarter")]
    [TestCase(
        @"\grace c8\=1(\=2( d4\=1) e\=2) r2",
        @"{C3 Eighth \=1( \=2(} D3 Quarter \=1), E3 Quarter \=2), - Half")]
    [TestCase(
        @"\repeat unfold 2 { c4\=1( d\=2( e\=1) f\=2) }",
        @"C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)"
            + @", C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1( d\=1( e\=1) f",
        @"1:22: this \=1( starts a slur inside the one from line 1:"
            + @" that one must end with a \=1) first")]
    [TestCase(
        @"c4\=1\( d\=1\( e\=1\) f",
        @"1:23: this \=1\( is inside the one from line 1: that one must end with a \=1\) first")]
    [TestCase(@"c4\=1(\=1( d\=1)", @"1:20: a note has at most one \=1(")]
    [TestCase(
        @"<c\=1( e\=1(>4 d\=1)",
        @"1:22: a chord has at most one \=1(, whether it is inside its < > or after them")]
    [TestCase(
        @"c4\=1( d",
        @"1:16: this slur never ends: a later note needs a \=1), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1( d\=2)",
        @"1:16: this slur never ends: a later note needs a \=1), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1\( d\=1)",
        @"1:23: this \=1) ends no slur: an earlier note needs a \=1(, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1( << { d'4\=1) } \\ { c4 } >>",
        "1:29: a ) cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"\acciaccatura c8\=1( d4\=1)",
        @"1:30: \acciaccatura has a slur already: leave out this \=1(")]
    [TestCase(@"r4\=1( d\=1)", @"1:13: a rest cannot have a \=1(, only a note can")]
    // Only slurs have them, and they are numbers
    [TestCase(
        @"c4\=1~ c",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"<c\=1 e>4",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"\grace c8\=1 d4",
        @"1:20: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1\=2( d\=2)",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=""a""( d\=""a"")",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=( d\=)",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1000( d\=1000)",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    public void SlursWithLabelsCanOverlap(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // How they are drawn, until a solid one: what counts is where a slur or tie starts
    [TestCase(
        @"\slurDashed c4( d) \slurSolid c( d)",
        "C3 Quarter( Dashed, D3 Quarter), C3 Quarter(, D3 Quarter)")]
    [TestCase(
        @"\slurDotted c4( \slurHalfDashed d)( \slurHalfSolid e)( f)",
        "C3 Quarter( Dotted, D3 Quarter)( HalfDashed, E3 Quarter)( HalfSolid, F3 Quarter)")]
    [TestCase(
        @"\slurDashed c4\( d( e) f\)",
        @"C3 Quarter\(, D3 Quarter( Dashed, E3 Quarter), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDotted c4\( d( e) f\)",
        @"C3 Quarter\( Dotted, D3 Quarter(, E3 Quarter), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDashed \phrasingSlurSolid c4\( d e f\)",
        @"C3 Quarter\(, D3 Quarter, E3 Quarter, F3 Quarter\)")]
    [TestCase(
        @"\tieDashed c4~ c \tieSolid c~ c",
        "C3 Quarter~ tie Dashed, C3 Quarter, C3 Quarter~, C3 Quarter")]
    [TestCase(
        @"\tieDotted <c~ e>4 <c e> r2",
        "<C3~ E3> Quarter tie Dotted, <C3 E3> Quarter, - Half")]
    // The side is another thing, and stays as it was
    [TestCase(
        @"\slurUp \slurDashed c4( d) \slurNeutral c( d)",
        "C3 Quarter( (above) Dashed, D3 Quarter), C3 Quarter( Dashed, D3 Quarter)")]
    [TestCase(
        @"\slurDashed <c^( e>4 <d) f> r2",
        "<C3 E3> Quarter( 0 (above) Dashed, <D3 F3> Quarter) 0, - Half")]
    [TestCase(@"\slurDashed \grace c8( d4) r2.", "{( C3 Eighth slur Dashed} D3 Quarter), - Half.")]
    [TestCase(
        @"\slurDashed \appoggiatura { c16 d } e4 r2.",
        "{( C3 Sixteenth slur Dashed, D3 Sixteenth} E3 Quarter, - Half.")]
    [TestCase(
        @"\tieDotted \grace { c16~ c d } e4 r2.",
        "{C3 Sixteenth~ tie Dotted, C3 Sixteenth, D3 Sixteenth} E3 Quarter, - Half.")]
    // Several voices start with solid ones, but one that goes on keeps its style
    [TestCase(
        @"\slurDashed << { e'4( f') } \\ { c4( d) } >> e( f)",
        "E4 Quarter( with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter( Dashed, F3 Quarter)")]
    [TestCase(
        @"<< { \slurDashed e'4( f') } \\ { c4( d) } >> e( f)",
        "E4 Quarter( Dashed with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter(, F3 Quarter)")]
    [TestCase(
        @"\slurDashed << { \voiceOne e'4( f') } \new Voice { \voiceTwo c4( d) } >> \oneVoice e( f)",

        "E4 Quarter( Dashed with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter( Dashed, F3 Quarter)")]
    [TestCase(
        @"\repeat volta 2 { \slurDashed \slurUp c4( d) } e( f)",
        "|: C3 Quarter( (above) Dashed, D3 Quarter) :| 2, E3 Quarter( (above) Dashed, F3 Quarter)")]
    [TestCase(
        @"\repeat unfold 2 { c4( d) \slurDashed }",
        "C3 Quarter(, D3 Quarter), C3 Quarter( Dashed, D3 Quarter)")]
    [TestCase(@"\slurdashed c1", @"1:11: '\slurdashed'" + NotInMusic)]
    [TestCase(@"\slurDashPattern c1", @"1:11: '\slurDashPattern'" + NotInMusic)]
    public void CurvesCanBeDashedOrDotted(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Longer slurs, which can have others inside; a note ends one before it starts the next,
    // whichever is written first
    [TestCase(@"c4\( d( e) f\)", @"C3 Quarter\(, D3 Quarter(, E3 Quarter), F3 Quarter\)")]
    [TestCase(@"c4(\( d e)\) f", @"C3 Quarter(\(, D3 Quarter, E3 Quarter)\), F3 Quarter")]
    [TestCase(@"c4\( d\(\) e\) f", @"C3 Quarter\(, D3 Quarter\)\(, E3 Quarter\), F3 Quarter")]
    [TestCase(
        @"c4^\( d\) e_\( f\)",
        @"C3 Quarter\( (above), D3 Quarter\), E3 Quarter\( (below), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDown c4\( d(\) \phrasingSlurNeutral e)\( f\)",
        @"C3 Quarter\( (below), D3 Quarter(\), E3 Quarter)\(, F3 Quarter\)")]
    [TestCase(
        @"c4\( << { d'4 } \\ { e } >> f2\)",
        @"C3 Quarter\(, D4 Quarter with {E3 Quarter}, F3 Half\)")]
    [TestCase(
        @"c4\(\( d\)",
        @"1:15: a note has at most one \(; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(
        @"c4\( d\( e\) f\)",
        @"1:17: this \( is inside the one from line 1: that one must end with a \) first"
            + @"; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(@"c4\( d", @"1:13: this \( never ends: a later note needs a \), like d4\( e\)")]
    [TestCase(@"c4 d\)", @"1:15: this \) ends nothing: an earlier note needs a \(, like d4\( e\)")]
    [TestCase(@"r4\( c\)", @"1:13: a rest cannot have a \(, only a note can")]
    [TestCase(@"c4\( r\)", @"1:17: a rest cannot have a \), only a note can")]
    [TestCase(
        @"\grace c8\( d4\) \grace { e16_\( f( } g4) a\)",
        @"{C3 Eighth\(} D3 Quarter\), {E3 Sixteenth\( (below), F3 Sixteenth(} G3 Quarter),"
            + @" A3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurUp \grace c8\( d4\) \afterGrace e4\( { f16\) }",
        @"{C3 Eighth\( (above)} D3 Quarter\), E3 Quarter\( (above) ends with {F3 Sixteenth\)}")]
    [TestCase(
        @"\acciaccatura { c16\( d\) } e4", @"{/( C3 Sixteenth\(, D3 Sixteenth\)} E3 Quarter")]
    [TestCase(
        @"\grace c8\( d4", @"1:20: this \( never ends: a later note needs a \), like d4\( e\)")]
    [TestCase(
        @"c4\( \grace d8\( e4\)",
        @"1:25: this \( is inside the one from line 1: that one must end with a \) first"
            + @"; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(
        @"<< { c'2\( } \\ { c2 } >> d'2\)",
        @"1:19: a \( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"c4\( << { d4 e\) } \\ { d4 e } >> f4",
        @"1:25: a \) cannot go into or out of the voices of a << >>")]
    public void LongerSlurs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Trills over several notes; the end may be at a rest
    [TestCase(
        @"c4\startTrillSpan d e\stopTrillSpan f",
        "C3 Quarter wave, D3 Quarter, E3 Quarter wave ends, F3 Quarter")]
    [TestCase(
        @"c4_\startTrillSpan d^\startTrillSpan\stopTrillSpan r2\stopTrillSpan",
        "C3 Quarter wave (below), D3 Quarter wave ends wave (above), - Half wave ends")]
    [TestCase(@"c1\startTrillSpan R1\stopTrillSpan", "C3 Whole wave, - Bar4_Quarter wave ends")]
    [TestCase(
        @"c4\startTrillSpan d",
        @"1:13: this \startTrillSpan never ends: a later note needs a \stopTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    // One note is not enough
    [TestCase(
        @"c4\startTrillSpan\stopTrillSpan d",
        @"1:28: this \stopTrillSpan ends nothing: an earlier note needs a \startTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    [TestCase(
        @"r4\startTrillSpan d\stopTrillSpan",
        @"1:13: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"c4 d^\stopTrillSpan",
        @"1:16: this \stopTrillSpan ends nothing: an earlier note needs a \startTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    public void TrillsOverSeveralNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The second note of a trill is only a pitch; inside \relative it is near its own note, or the
    // last one inside the < > of a chord, and what follows is near its own note
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter wave with Eb3, D3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es! d\stopTrillSpan",
        "C3 Quarter wave with Eb3!, D3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill <c e>4\startTrillSpan f? d\stopTrillSpan",
        "<C3 E3> Quarter wave with F3!, D3 Quarter wave ends")]
    [TestCase(
        @"c4 \pitchedTrill 8\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter, C3 Eighth wave with Eb3, D3 Eighth wave ends")]
    [TestCase(
        @"<c e>4 \pitchedTrill q8\startTrillSpan es d\stopTrillSpan",
        "<C3 E3> Quarter, <C3 E3> Eighth wave with Eb3, D3 Eighth wave ends")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan g' f\stopTrillSpan }",
        "C4 Quarter wave with G4, F4 Quarter wave ends")]
    [TestCase(
        @"\relative c' { \pitchedTrill <c g'>4\startTrillSpan a' f\stopTrillSpan }",
        "<C4 G4> Quarter wave with A5, F4 Quarter wave ends")]
    [TestCase(
        @"\transpose c d { \pitchedTrill c4\startTrillSpan es d\stopTrillSpan }",
        "D3 Quarter wave with F3, E3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill \parenthesize c4\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter wave with Eb3 in parentheses, D3 Quarter wave ends")]
    [TestCase(
        @"\afterGrace \pitchedTrill c2\startTrillSpan es { b,16 c } d2\stopTrillSpan",
        "C3 Half wave with Eb3 ends with {B2 Sixteenth, C3 Sixteenth}, D3 Half wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es \pitchedTrill d\stopTrillSpan\startTrillSpan e"
            + @" f\stopTrillSpan",
        "C3 Quarter wave with Eb3, D3 Quarter wave ends wave with E3, F3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es d",
        @"1:27: this \startTrillSpan never ends: a later note needs a \stopTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4 es d",
        @"1:11: a \pitchedTrill needs a note with a \startTrillSpan"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\trill es d",
        @"1:11: a \pitchedTrill needs a note with a \startTrillSpan"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan | es d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es8 d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es 8\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es-. d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es\stopTrillSpan d",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan <d f> d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan r d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill r4\startTrillSpan es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill \parenthesize r4\startTrillSpan es d\stopTrillSpan",
        @"1:41: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"\pitchedTrill { c4\startTrillSpan } es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill \pitchedTrill c4\startTrillSpan es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\grace { \pitchedTrill c8\startTrillSpan es } d4\stopTrillSpan",
        @"1:36: a grace note cannot have a \startTrillSpan, only signs like d16-. or d16\p, slurs"
            + " like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\pitchedTrill es c4\startTrillSpan d\stopTrillSpan",
        "1:25: 'es' needs a length, like es4: it is the first in its staff or music block, so there"
            + " is no length to repeat")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es!! d\stopTrillSpan",
        "1:46: a note has at most one ! or ?")]
    [TestCase(
        @"\pitchedTrill",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\tuplet 3/2 { \pitchedTrill c8\startTrillSpan es d e\stopTrillSpan }",
        "C3 Eighth/3 wave with Eb3, D3 Eighth/3, E3 Eighth/3! wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan \pitchedTrill es d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan es g\stopTrillSpan }",
        "C4 Quarter wave with Eb4, G3 Quarter wave ends")]
    [TestCase(
        @"\relative c' { <c g'>4 \pitchedTrill q\startTrillSpan a b\stopTrillSpan }",
        "<C4 G4> Quarter, <C4 G4> Quarter wave with A3, B3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\rest\startTrillSpan es d\stopTrillSpan",
        @"1:32: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan es \pitchedTrill d\stopTrillSpan"
            + @"\startTrillSpan es' f\stopTrillSpan }",
        @"1:106: inside \relative this second note cannot have a ' or ,, as its trill starts where"
            + " another one ends: write these notes in absolute octaves, after the }")]
    public void TrillsWithASecondNote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string Rit = @"\tweak bound-details.left.text ""rit."" \startTextSpan";

    // Words with a dashed line, also at rests, and over the end of a line
    private static readonly TestCaseData[] WordsWithADashedLineCases =
    {
        new TestCaseData(
            "c4" + Rit + @" d e\stopTextSpan f",
            "C3 Quarter 'rit.' - - -, D3 Quarter, E3 Quarter dashes end, F3 Quarter"),
        new TestCaseData(
            "c4_" + Rit + " r" + Rit + @"\stopTextSpan s2\stopTextSpan",
            "C3 Quarter 'rit.' - - - (below), - Quarter dashes end 'rit.' - - -,"
                + " s Half dashes end"),
        new TestCaseData(
            @"\textSpannerDown c2" + Rit.Replace(" ", "\n") + @" d\stopTextSpan",
            "C3 Half 'rit.' - - - (below), D3 Half dashes end"),
        new TestCaseData(
            "c1" + Rit + @" R1\stopTextSpan", "C3 Whole 'rit.' - - -, - Bar4_Quarter dashes end"),
        new TestCaseData(
            "R1" + Rit + @" c1\stopTextSpan",
            @"1:51: an R cannot have a \startTextSpan: write it after a note, or after an r or s"),
        new TestCaseData(
            @"c4\startTextSpan d\stopTextSpan",
            @"1:13: a \startTextSpan needs words in front of it, like c4\tweak bound-details.left.text "
            + @"""rit."" \startTextSpan"),
        new TestCaseData(
            @"c4 \tweak bound-details.left.text ""rit."" d",
            @"1:14: these words need a \startTextSpan after them, like c4\tweak bound-details.left.text "
            + @"""rit."" \startTextSpan"),
        new TestCaseData(
            @"c4\tweak bound-details.left.text """" \startTextSpan d\stopTextSpan",
            @"1:44: there are no words between these quotes, as in ""Allegro"""),
        new TestCaseData(
            "c4" + Rit + " d",
            @"1:51: this \startTextSpan never ends: a later note needs a \stopTextSpan,"
                + @" like d4\tweak bound-details.left.text ""rit."" \startTextSpan"
                + @" e\stopTextSpan"),
        new TestCaseData(
            @"c4\stopTextSpan",
            @"1:13: this \stopTextSpan ends nothing: an earlier note needs a \startTextSpan,"
                + @" like d4\tweak bound-details.left.text ""rit."" \startTextSpan"
                + @" e\stopTextSpan"),
        new TestCaseData(
            @"c4\tweak font-size \startTextSpan",
            @"1:13: a \tweak is only for the color of a note, chord or rest, as in \tweak color"
                + @" ""red"" c4, or for words with a line, as in"
                + @" d4\tweak bound-details.left.text ""rit."" \startTextSpan, or for where a"
                + @" sign is, as in c4-\tweak padding #2 ^""a"""),
    };

    [TestCaseSource(nameof(WordsWithADashedLineCases))]
    public void WordsWithADashedLine(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase("c8[ d] e [ r f ]", "C3 Eighth [, D3 Eighth ], E3 Eighth [, - Eighth, F3 Eighth ]")]
    [TestCase(@"c8-.[ d]\p e\noBeam", "C3 Eighth [ Staccato, D3 Eighth ] p, E3 Eighth no beam")]
    [TestCase(
        @"\tuplet 3/2 { c8[ d e } f]", "C3 Eighth/3 [, D3 Eighth/3, E3 Eighth/3!, F3 Eighth ]")]
    [TestCase("c8 d]", "C3 Eighth, D3 Eighth")]
    [TestCase("c8[ d] e]", "C3 Eighth [, D3 Eighth ], E3 Eighth")]
    [TestCase(@"\grace { c16 d] } e4]", "{C3 Sixteenth, D3 Sixteenth} E3 Quarter")]
    [TestCase("c8[]", "1:14: a beam joins at least two notes: write this ] after a later one")]
    [TestCase("c8[ d", "1:13: this beam never ends: a later note needs a ], like d8[ e]")]
    [TestCase(
        "c8[ d[ e]",
        "1:16: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
            + " earlier note")]
    [TestCase(
        "c8[ d][ e]",
        "1:17: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
            + " earlier note")]
    [TestCase(
        "c8[ d4 e8]",
        "1:13: a beam joins only eighths and shorter notes: something under this one is longer")]
    [TestCase(
        "c8[ r4 e8]",
        "1:13: a beam joins only eighths and shorter notes: something under this one is longer")]
    [TestCase("r8[ d] d4", "- Eighth [, D3 Eighth ], D3 Quarter")]
    [TestCase("d8[ r] d4", "D3 Eighth [, - Eighth ], D3 Quarter")]
    [TestCase("s8[ d e s]", "s Eighth [, D3 Eighth, E3 Eighth, s Eighth ]")]
    [TestCase("r8[ r]", "1:13: a beam joins notes, and there are only rests under this one")]
    [TestCase(
        "s8[ d]",
        "1:13: a beam joins a note and at least one more note or r: an s cannot be seen")]
    [TestCase(
        "d8[ r4]",
        "1:13: a beam joins only eighths and shorter notes: something under this one is longer")]
    [TestCase(
        "d2. c8 d[ e f]", "D3 Half., C3 Eighth, D3 Eighth [, E3 Eighth, F3 Eighth ]")]
    [TestCase(@"c8[ d\noBeam e]", @"1:16: a note under a beam cannot have a \noBeam")]
    [TestCase("c8[[ d]", "1:14: a note has at most one [")]
    public void BeamsSetByHand(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"\grace c8~ c4", "{C3 Eighth~} C3 Quarter")]
    [TestCase(@"\grace <c~ e>8 <c g>4", "{<C3~ E3> Eighth} <C3 G3> Quarter")]
    [TestCase(
        @"\grace { <c~ e>16 <c f> } d4", "{<C3~ E3> Sixteenth, <C3 F3> Sixteenth} D3 Quarter")]
    [TestCase(
        @"\grace <c~ e>8 <d g>4",
        "1:20: this ~ ties C3 to <D3 G3>: a tie needs the same pitch on both sides")]
    [TestCase(@"\grace { c16~ c } d4", "{C3 Sixteenth~, C3 Sixteenth} D3 Quarter")]
    [TestCase(
        @"\afterGrace c4 { d16~ } d4", "C3 Quarter ends with {D3 Sixteenth~}, D3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { \grace c8~ c4 }",
        "{C3 Eighth~} C3 Quarter, {C3 Eighth~} C3 Quarter")]
    [TestCase(
        @"\grace c8~ d4",
        "1:20: this ~ ties C3 to D3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\grace { c16~ d } c4",
        "1:23: this ~ ties C3 to D3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\afterGrace c4 { d16~ } r4",
        "1:31: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase(
        @"\afterGrace c4 { d16~ }",
        "1:31: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase(
        @"\afterGrace c4 { d16~ } \grace d8 d4",
        "1:31: a ~ from one group of grace notes to another is not supported")]
    public void TiesOfGraceNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
