using NUnit.Framework;

/// <summary>Signs at a note, such as dynamics, articulations, fingers and breath marks</summary>
[TestFixture]
public partial class LunaSignTest : LunaTranslatorTest
{
    // Tremolos: "by Sixteenth" is struck again for every sixteenth
    [TestCase(
        "c4:16 c c8:32 <c e>2:8",
        "C3 Quarter by Sixteenth, C3 Quarter, C3 Eighth by ThirtySecond, <C3 E3> Half by Eighth")]
    // With other marks in any order, spaces, and no length
    [TestCase(
        "c4-.:16~ c :64\\p", "C3 Quarter~ by Sixteenth Staccato, C3 Quarter p by SixtyFourth")]
    [TestCase("c4. : 8 c1:32", "C3 Quarter. by Eighth, C3 Whole by ThirtySecond")]
    [TestCase(
        @"\tuplet 3/2 { c4:16 d e:8 }",
        "C3 Quarter/3 by Sixteenth, D3 Quarter/3, E3 Quarter/3! by Eighth")]
    [TestCase("c8..:32 c16.:32", "C3 Eighth.. by ThirtySecond, C3 Sixteenth. by ThirtySecond")]
    [TestCase("c4:", "1:13: a : needs a number, like c4:16 for repeated sixteenths")]
    [TestCase("c4:12", "1:13: a tremolo is :8, :16, :32 or :64, not :12")]
    [TestCase("c1:4", "1:13: a tremolo is :8, :16, :32 or :64, not :4")]
    [TestCase("c4:128", "1:13: a tremolo is :8, :16, :32 or :64, not :128")]
    [TestCase("c8:8", "1:13: this :8 must be shorter than its note, like c4:16 or c8:32")]
    [TestCase("c8..:16", "1:15: this :16 does not fill its note: use a shorter one, or fewer dots")]
    [TestCase("c4:16:32", "1:16: a note has at most one :")]
    [TestCase("r4:16", "1:13: a rest cannot have a :16, only a note can")]
    [TestCase("R1:16", "1:13: a rest cannot have a :16, only a note can")]
    [TestCase(
        @"\grace { c8:16 d:32 } d4 \afterGrace e { f16:64 }",
        "{C3 Eighth by Sixteenth, D3 Eighth by ThirtySecond} D3 Quarter,"
            + " E3 Quarter ends with {F3 Sixteenth by SixtyFourth}")]
    [TestCase(
        @"\grace c1:16 d4", @"1:20: a grace note needs a stem for a tremolo, like \grace d8:32 e4")]
    [TestCase(
        @"\tuplet 16/1 { \repeat unfold 16 { c4:64 } }",
        @"1:19: the strokes of a tremolo do not come out even in \tuplet 16/1: write it on notes"
            + " without this tuplet")]
    public void Tremolos(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \repeat tremolo: one note becomes one like c4:16, and two are each written as long as both of
    // them last, "by Sixteenth to" and "by Sixteenth and fro"
    [TestCase(@"\repeat tremolo 4 c16", "C3 Quarter by Sixteenth")]
    [TestCase(@"\repeat tremolo 6 { <c e>32\p } d", "<C3 E3> Eighth. p by ThirtySecond, D3 ThirtySecond")]
    [TestCase(@"\repeat tremolo 2 <c e>8", "<C3 E3> Quarter by Eighth")]
    [TestCase(
        @"\repeat tremolo 8 { c16 e }", "C3 Whole by Sixteenth to, E3 Whole by Sixteenth and fro")]
    [TestCase(
        @"c2. \repeat tremolo 2 { c16-. <e g> }",
        "C3 Half., C3 Quarter by Sixteenth to Staccato, <E3 G3> Quarter by Sixteenth and fro")]
    [TestCase(
        @"\time 3/4 \repeat tremolo 12 { c32( e) }",
        "C3 Half.( by ThirtySecond to in 3/4, E3 Half.) by ThirtySecond and fro")]
    [TestCase(
        @"\repeat percent 2 { \repeat tremolo 4 { c16 e } }",
        "C3 Half by Sixteenth to, E3 Half by Sixteenth and fro, - Slashes2_2of2")]
    [TestCase(
        @"\repeat tremolo 4 { c16 d e }",
        @"1:11: a \repeat tremolo has one or two notes or chords, and nothing else" + LikeTremolo)]
    [TestCase(
        @"\repeat tremolo 4 { c16 r }",
        @"1:11: a \repeat tremolo has one or two notes or chords, and nothing else" + LikeTremolo)]
    [TestCase(
        @"\repeat tremolo 4 { }",
        @"1:11: a \repeat tremolo has one or two notes or chords, and nothing else" + LikeTremolo)]
    [TestCase(
        @"\repeat tremolo 4 { c16 d8 }",
        @"1:11: both notes of a \repeat tremolo are equally long" + LikeTremolo)]
    [TestCase(
        @"\repeat tremolo 2 { c4 d }",
        @"1:11: the notes of a \repeat tremolo are 8, 16, 32 or 64, without a dot" + LikeTremolo)]
    [TestCase(
        @"\repeat tremolo 5 { c16 d }",
        "1:27: no note is as long as 5 passes of this: use 2, 4, 8 or 16, or 3, 6 or 12")]
    [TestCase(@"\repeat tremolo 1 c16", @"1:27: \repeat tremolo needs 2 to 9999 passes, not 1")]
    [TestCase(
        @"c2. \repeat tremolo 4 { c16 d }",
        @"1:15: this \repeat tremolo crosses a barline: it must stay within one 4/4 bar")]
    [TestCase(
        @"\repeat tremolo 4 { c16[ d] }",
        @"1:11: a \repeat tremolo has beams of its own: leave out the [, ] or \noBeam")]
    [TestCase(
        @"\repeat tremolo 4 c16:32",
        @"1:11: a note in a \repeat tremolo cannot have another tremolo of its own")]
    [TestCase(
        @"\tuplet 3/2 { \repeat tremolo 3 c16 }",
        @"1:25: \repeat tremolo inside \tuplet is not supported")]
    [TestCase(
        @"\repeat tremolo 4 { c16 d } \alternative { { e1 } { f1 } }",
        @"1:39: a \repeat tremolo has no \alternative")]
    public void RepeatTremolo(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string LikeTremolo = @", like \repeat tremolo 4 { c16 e }";

    // Arpeggios: the notes of a chord one after another
    [TestCase(
        @"<c e g>4\arpeggio <d f>8 \arpeggio\p <d f>-.\arpeggio~ <d f>",
        "<C3 E3 G3> Quarter arpeggio, <D3 F3> Eighth arpeggio p,"
            + " <D3 F3> Eighth~ arpeggio Staccato, <D3 F3> Eighth")]
    [TestCase(@"c4\arpeggio", "C3 Quarter arpeggio")]
    [TestCase(@"r4\arpeggio", @"1:13: a rest cannot have a \arpeggio, only a note can")]
    [TestCase(
        @"\grace <c e>8\arpeggio c4 \afterGrace d { e16\arpeggio }",
        "{<C3 E3> Eighth arpeggio} C3 Quarter, D3 Quarter ends with {E3 Sixteenth arpeggio}")]
    [TestCase(
        @"\arpeggioArrowUp \grace <c e>8\arpeggio c4\arpeggio",
        "{<C3 E3> Eighth arpeggio ArrowUp} C3 Quarter arpeggio ArrowUp")]
    [TestCase(@"<c e>4\arpeggio\arpeggio", @"1:26: a note has at most one \arpeggio")]
    public void Arpeggios(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Dynamics and hairpins over or under the staff, each for itself or all from there on
    [TestCase(
        @"c4^\p_\< d\! e^\cresc f-\f",
        "C3 Quarter p (above) < (below), D3 Quarter !, E3 Quarter cresc. (above), F3 Quarter f")]
    [TestCase(
        @"\dynamicUp c4\p\< d_\f e \dynamicDown f\dim \dynamicNeutral g\mf",
        "C3 Quarter p (above) < (above), D3 Quarter f (below), E3 Quarter,"
            + " F3 Quarter dim. (below), G3 Quarter mf")]
    [TestCase(
        @"\dynamicUp R1\f r4\p s4\mf",
        "- Bar4_Quarter f (above), - Quarter p (above), s Quarter mf (above)")]
    [TestCase(
        @"\dynamicUp << { c'4\p } \\ { e4\f \dynamicNeutral } >> d\mf",
        "C4 Quarter p with {E3 Quarter f}, D3 Quarter mf (above)")]
    [TestCase(
        @"\dynamicUp << { \voiceOne c'4\p } \new Voice { \voiceTwo e4\f } >> \oneVoice d\mf",
        "C4 Quarter p (above) with {E3 Quarter f}, D3 Quarter mf (above)")]
    [TestCase(@"c4^\p_\f", @"1:17: a note has at most one dynamic, and this one has \p already")]
    public void SidesOfDynamics(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \textSpannerUp and the like also go on in the voice that passes through others
    [Test]
    public void SideOfWordsWithALineGoesThroughOtherVoices()
    {
        string line = @"\tweak bound-details.left.text ""rit."" \startTextSpan";
        string music = @"\textSpannerDown << { \voiceOne c'4" + line
            + @" } \new Voice { \voiceTwo e4 } >> \oneVoice d\stopTextSpan";
        Assert.That(TranslateMusic(music), Does.Contain("'rit.' - - - (below)"));
    }

    // Notes and rests that sound but are not drawn, until \unHideNotes
    [TestCase(
        @"\hideNotes c4 r <d f>8\p s8 r4 R1 \unHideNotes e4",
        "C3 Quarter hidden, - Quarter hidden, <D3 F3> Eighth hidden p, s Eighth, - Quarter hidden, - Bar4_Quarter, E3 Quarter")]
    [TestCase(
        @"\hideNotes \hideNotes c4 \unHideNotes \unHideNotes d",
        "C3 Quarter hidden, D3 Quarter")]
    [TestCase(@"c8[ \hideNotes d] \unHideNotes e4", "C3 Eighth [, D3 Eighth hidden ], E3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { c4 \hideNotes d } e",
        "C3 Quarter, D3 Quarter hidden, C3 Quarter hidden, D3 Quarter hidden, E3 Quarter hidden")]
    [TestCase(
        @"\hideNotes << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice d",
        "C4 Quarter hidden with {E3 Quarter}, D3 Quarter hidden")]
    public void HiddenNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [Test]
    public void GraceNotesAreHiddenLikeTheNotesAroundThem()
    {
        string rust = Answer(@"music m { \hideNotes \grace d8 c4 \unHideNotes \grace d8 c4 }");
        Assert.That(rust.Split(".hidden()").Length - 1, Is.EqualTo(2));
    }

    // Heads of other shapes, until the ...Off
    [TestCase(
        @"\xNotesOn c4 <d f>8 r \xNotesOff e4 \harmonicsOn f \harmonicsOff g \deadNotesOn a",
        "C3 Quarter Cross, <D3 F3> Eighth Cross, - Eighth, E3 Quarter, F3 Quarter Diamond,"
            + " G3 Quarter, A3 Quarter Cross")]
    // Either Off ends both kinds, and one without an On is nothing
    [TestCase(
        @"\xNotesOff c4 \harmonicsOn d \xNotesOff e", "C3 Quarter, D3 Quarter Diamond, E3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { \xNotesOn c4 \xNotesOff d }",
        "C3 Quarter Cross, D3 Quarter, C3 Quarter Cross, D3 Quarter")]
    // Other voices start with the usual heads, and after them it is as it was
    [TestCase(
        @"\xNotesOn << { c'4 } \\ { \harmonicsOn e4 } >> d",
        "C4 Quarter with {E3 Quarter Diamond}, D3 Quarter Cross")]
    [TestCase(
        @"\xNotesOn << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice d",
        "C4 Quarter Cross with {E3 Quarter}, D3 Quarter Cross")]
    // One note of a chord, or a note alone; what repeats them has the usual heads again
    [TestCase(
        @"<c f\harmonic>4 q <c-1 g-4\harmonic>8 <c\harmonic-1>4 4 e\harmonic 8",
        "<C3 F3> Quarter harmonic 1, <C3 F3> Quarter,"
            + " <C3 G3> Eighth harmonic 1 finger 1 for note 0 finger 4 for note 1,"
            + " C3 Quarter harmonic 0 finger 1 for note 0, C3 Quarter, E3 Quarter harmonic 0, E3 Eighth")]
    [TestCase(
        @"\xNotesOn c4 \harmonicsOn d", @"1:24: the \xNotesOn" + StillHolds + @"\xNotesOff first")]
    [TestCase(
        @"\repeat unfold 2 { \harmonicsOn c4 }",
        @"1:30: the \harmonicsOn" + StillHolds + @"\harmonicsOff first")]
    [TestCase(@"<c f>4\harmonic", @"1:17: " + OneNoteOfTheChord)]
    [TestCase(@"<c f>4 q\harmonic", @"1:19: " + OneNoteOfTheChord)]
    [TestCase(@"<c f>4 8\harmonic", @"1:19: " + OneNoteOfTheChord)]
    [TestCase(
        @"<c f\harmonic\harmonic>4", @"1:24: a note in a chord has at most one \harmonic")]
    [TestCase(@"r4\harmonic", @"1:13: a rest cannot have a \harmonic, only a note can")]
    [TestCase(
        @"\grace <c f\harmonic>8 c4",
        @"1:22: a grace note cannot have a \harmonic" + GraceNoteMarks)]
    public void HeadsOfOtherShapes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \xNote is for one note, chord or { }, and \deadNote is the same
    [TestCase(
        @"\xNote c4 d \deadNote <c e> q", "C3 Quarter Cross, D3 Quarter, <C3 E3> Quarter Cross,"
            + " <C3 E3> Quarter")]
    [TestCase(@"c4 \xNote 8 8", "C3 Quarter, C3 Eighth Cross, C3 Eighth")]
    [TestCase(
        @"<c e>4 \xNote q \xNote { 8 d r } e",
        "<C3 E3> Quarter, <C3 E3> Quarter Cross, <C3 E3> Eighth Cross, D3 Eighth Cross,"
            + " - Eighth, E3 Eighth")]
    // For one note of a chord it goes on, as a \parenthesize there does
    [TestCase(
        @"<\xNote c e>4 q <c \parenthesize \xNote e> 8",
        "<C3 E3> Quarter cross 0, <C3 E3> Quarter cross 0,"
            + " <C3 E3> Eighth cross 1 note 1 in parentheses")]
    [TestCase(
        @"\harmonicsOn c4 \xNote d e", "C3 Quarter Diamond, D3 Quarter Cross, E3 Quarter Diamond")]
    [TestCase(@"\xNote <c\harmonic e>4", "<C3 E3> Quarter Cross harmonic 0")]
    [TestCase(@"\xNote \parenthesize c4", "C3 Quarter Cross in parentheses")]
    [TestCase(@"\parenthesize \xNote c4", "C3 Quarter Cross in parentheses")]
    [TestCase(
        @"\xNote \tuplet 3/2 { c8 d e } \xNote \relative c' { c4 }",
        "C3 Eighth/3 Cross, D3 Eighth/3 Cross, E3 Eighth/3! Cross, C4 Quarter Cross")]
    [TestCase(
        @"<c e>4 \xNote 8",
        @"1:25: a length alone after this \xNote cannot repeat a chord: write a q")]
    [TestCase(
        @"\xNote r4", @"1:18: this \xNote goes in front of a note, a chord or { }, not a rest")]
    [TestCase(@"\xNote a4\rest", @"1:11: this \xNote goes in front of a note, not a rest")]
    [TestCase(
        @"\xNote { << { c4 } \\ { d } >> }",
        @"1:20: this \xNote { } cannot have several voices: write one in each of them")]
    [TestCase(
        @"\deadNote { \harmonicsOn c4 }",
        @"1:23: a \harmonicsOn cannot be in the { } of this \deadNote: write it before or"
            + " after them")]
    [TestCase(
        @"\improvisationOn c4 \xNote d",
        @"1:11: notes after this cannot have an \xNote: write \improvisationOff before them")]
    [TestCase(@"\xNote c4\harmonic", @"1:20: " + NotBothHeads)]
    [TestCase(@"<\xNote c\harmonic e>4", @"1:20: " + NotBothHeads)]
    [TestCase(
        @"\parenthesize \xNote { c4 }",
        @"1:25: only one note or chord can be here after this \xNote, without { }")]
    public void CrossesOfOneNote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \hide is for one note, chord or rest, and a q repeats it as a \parenthesize
    [TestCase(
        @"\hide c4 d \hide r8 \hide a\rest",
        "C3 Quarter no head 0, D3 Quarter, - Eighth only dots, - at A3 Eighth only dots")]
    [TestCase(
        @"\hide <c e>4 q 8 d",
        "<C3 E3> Quarter no head 0 no head 1, <C3 E3> Eighth no head 0 no head 1, D3"
            + " Eighth")]
    [TestCase(
        @"<c \hide e>4 q \hide q q",
        "<C3 E3> Quarter no head 1, <C3 E3> Quarter no head 1, <C3 E3> Quarter no head 0"
            + " no head 1, <C3 E3> Quarter no head 0 no head 1")]
    [TestCase(@"c4 \hide 8 8", "C3 Quarter, C3 Eighth no head 0, C3 Eighth")]
    [TestCase(
        @"<c e>4 \parenthesize q q",
        "<C3 E3> Quarter, <C3 E3> Quarter in parentheses, <C3 E3> Quarter in parentheses")]
    [TestCase(
        @"\hide \parenthesize c4 \parenthesize \hide d \hide \xNote e \xNote \hide f",
        "C3 Quarter no head 0 in parentheses, D3 Quarter no head 0 in parentheses, E3"
            + " Quarter Cross no head 0, F3 Quarter Cross no head 0")]
    [TestCase(
        @"<\parenthesize \hide \xNote c e>4 \hide <\hide c e>",
        "<C3 E3> Quarter no head 0 cross 0 note 0 in parentheses, <C3 E3> Quarter no"
            + " head 0 no head 1")]
    [TestCase(
        @"\pitchedTrill \hide c4\startTrillSpan d e\stopTrillSpan",
        "C3 Quarter wave with D3 no head 0, E3 Quarter wave ends")]
    [TestCase(
        @"<c e>4 \hide 8",
        @"1:24: a length alone after this \hide cannot repeat a chord: write a q")]
    [TestCase(
        @"<c \hide e>",
        @"1:11: '<c \hide e>' needs a length, like <c \hide e>4: it is the first in its staff or"
            + " music block, so there is no length to repeat")]
    [TestCase(
        @"\hide s4",
        @"1:17: a \hide goes in front of one note, chord or rest, as in \hide c4, or of"
            + @" one note in a chord, as in <c \hide e>4; \hideNotes hides all from there on,"
            + @" and \omit Stem only the stems")]
    [TestCase(
        @"\hide R1",
        @"1:11: a \hide R is not supported: " + SignNames)]
    [TestCase(
        @"\hide { c4 }",
        @"1:17: a \hide goes in front of one note, chord or rest, as in \hide c4, or of"
            + @" one note in a chord, as in <c \hide e>4; \hideNotes hides all from there on,"
            + @" and \omit Stem only the stems")]
    [TestCase(
        @"\hide \hide c4",
        @"1:17: a \hide goes in front of one note, chord or rest, as in \hide c4, or of"
            + @" one note in a chord, as in <c \hide e>4; \hideNotes hides all from there on,"
            + @" and \omit Stem only the stems")]
    [TestCase(
        @"\hide \xNote { c4 }",
        @"1:17: only one note or chord can be here after this \xNote, without { }")]
    [TestCase(@"<\xNote \xNote c e>4", @"1:19: a note in a chord has at most one \xNote")]
    [TestCase(
        @"\once \hide c4",
        @"1:11: a \once is only for a size, a color, an \omit or a \hide, as in"
            + @" \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    [TestCase(
        @"\undo \hide c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    public void HeadsThatAreHidden(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
