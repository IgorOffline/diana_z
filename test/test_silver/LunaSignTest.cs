using NUnit.Framework;

/// <summary>Signs at a note, such as dynamics, articulations, fingers and breath marks</summary>
[TestFixture]
public class LunaSignTest : LunaTranslatorTest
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
        @"1:11: a \once is only for a size, an \omit or a \hide, as in \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    [TestCase(
        @"\undo \hide c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    public void HeadsThatAreHidden(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // From there on, up to a \normalsize, or after a \once only at the next note or rest
    [TestCase(
        @"c4 \teeny d \tiny e8 r \small <c e>4 \normalsize f \large g \huge a",
        "C3 Quarter, D3 Quarter size -3, E3 Eighth size -2, - Eighth size -2, <C3 E3>"
            + " Quarter size -1, F3 Quarter, G3 Quarter size 1, A3 Quarter size 2")]
    [TestCase(
        @"\once \tiny c4 d \small e \once \huge f g",
        "C3 Quarter size -2, D3 Quarter, E3 Quarter size -1, F3 Quarter size 2, G3"
            + " Quarter size -1")]
    [TestCase(@"\once \tiny \small c4 d", "C3 Quarter size -1, D3 Quarter")]
    [TestCase(@"\tiny \once \teeny \normalsize c4 d", "C3 Quarter, D3 Quarter size -2")]
    // Also where the repeat of another voice cuts the music
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { \once \tiny \small e1 f } >>",
        "|: C4 Whole :| 2 with {E3 Whole size -1}, D4 Whole with {F3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { \tiny e1 f } >>",
        "|: C4 Whole :| 2 with {E3 Whole size -2}, D4 Whole with {F3 Whole size -2}")]
    [TestCase(@"\once \tiny r4 c", "- Quarter size -2, C3 Quarter")]
    [TestCase(@"\once \tiny s4 c", "s Quarter size -2, C3 Quarter")]
    [TestCase(@"\tiny s1\p R1", "s Whole size -2 p, - Bar4_Quarter size -2")]
    [TestCase(
        @"\repeat unfold 2 { c4 \tiny d }",
        "C3 Quarter, D3 Quarter size -2, C3 Quarter size -2, D3 Quarter size -2")]
    [TestCase(
        @"\tiny << { c'4 } \\ { e4 } >> g",
        "C4 Quarter with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(@"\once \tiny << { c'4 } \\ { e4 } >> g", "C4 Quarter with {E3 Quarter}, G3 Quarter")]
    [TestCase(
        @"\tiny << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(
        @"<< { \voiceOne \tiny c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(
        @"\once \tiny << { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter, F3 Quarter}, D4 Quarter, G3 Quarter")]
    [TestCase(
        @"\tiny \grace d8 c4",
        @"1:11: grace notes after this \tiny are not supported yet: write \normalsize"
            + " before them")]
    [TestCase(
        @"\once \tiny \grace d8 c4",
        @"1:11: write this \once \tiny after the grace notes: before them it is only for"
            + " the first of these, which is not supported yet")]
    [TestCase(
        @"\small \afterGrace c4 { d8 }",
        @"1:11: grace notes after this \small are not supported yet: write \normalsize"
            + " before them")]
    [TestCase(
        @"\once c4",
        @"1:11: a \once is only for a size, an \omit or a \hide, as in \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    [TestCase(
        @"\once \stemUp c4",
        @"1:11: a \once is only for a size, an \omit or a \hide, as in \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    public void SizesOfNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\omit Stem c4 r <c e> \undo \omit Stem d",
        "C3 Quarter without Stem, - Quarter, <C3 E3> Quarter without Stem, D3 Quarter")]
    [TestCase(@"\once \omit Stem c4 d", "C3 Quarter without Stem, D3 Quarter")]
    [TestCase(
        @"\omit Stem \once \omit Flag c8 d",
        "C3 Eighth without Flag without Stem, D3 Eighth without Stem")]
    [TestCase(@"\once \omit Stem \undo \omit Stem c4 d", "C3 Quarter without Stem, D3 Quarter")]
    [TestCase(
        @"\omit Dots c4. r \undo \omit Dots d",
        "C3 Quarter. without Dots, - Quarter. without Dots, D3 Quarter.")]
    [TestCase(@"\omit Accidental cis4 r", "C#3 Quarter without Accidental, - Quarter")]
    [TestCase(
        @"\omit TupletNumber \once \omit TupletBracket \tuplet 3/2 { c8 d e } f4",
        "C3 Eighth/3 without TupletBracket without TupletNumber, D3 Eighth/3 without"
            + " TupletNumber, E3 Eighth/3! without TupletNumber, F3 Quarter")]
    [TestCase(
        @"\omit Stem << { c'4 } \\ { e4 } >> g",
        "C4 Quarter with {E3 Quarter}, G3 Quarter without Stem")]
    [TestCase(@"\omit TupletNumber \grace d8 c4", "{D3 Eighth} C3 Quarter")]
    [TestCase(
        @"\omit Stem \grace d8 c4",
        @"1:11: grace notes after this \omit Stem are not supported yet: write \undo"
            + @" \omit Stem before them")]
    [TestCase(
        @"\once \omit Stem \grace d8 c4",
        @"1:11: write this \once \omit Stem after the grace notes: before them it is only"
            + " for the first of these, which is not supported yet")]
    [TestCase(
        @"\omit Arpeggio c4",
        @"1:11: an \omit Arpeggio is not supported: " + SignNames)]
    [TestCase(
        @"\omit c4",
        @"1:11: an \omit c is not supported: " + SignNames)]
    [TestCase(
        @"\omit <c e>4",
        @"1:11: an \omit needs the name of a sign: " + SignNames)]
    [TestCase(
        @"\omit Stem.Flag c4",
        @"1:11: an \omit Stem.Flag is not supported: " + SignNames)]
    [TestCase(
        @"\undo c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    [TestCase(
        @"\undo \tiny c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    public void SignsThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \hide with a name leaves the room of the sign
    [TestCase(
        @"\hide Stem c4 r d \undo \hide Stem e",
        "C3 Quarter hidden Stem, - Quarter, D3 Quarter hidden Stem, E3 Quarter")]
    [TestCase(
        @"\once \hide Flag c8 \hide Dots d4. \once \hide Accidental cis4.",
        "C3 Eighth hidden Flag, D3 Quarter. hidden Dots, C#3 Quarter. hidden Accidental"
            + " hidden Dots")]
    [TestCase(
        @"\omit Stem \once \hide Flag c8 d",
        "C3 Eighth without Stem hidden Flag, D3 Eighth without Stem")]
    [TestCase(@"\hide Arpeggio c4", @"1:11: a \hide Arpeggio is not supported: " + SignNames)]
    [TestCase(
        @"\hide Stem \grace d8 c4",
        @"1:11: grace notes after this \hide Stem are not supported yet: write \undo"
            + @" \hide Stem before them")]
    public void SignsThatAreHidden(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Only those that a note or rest could have
    [TestCase(
        @"\omit NoteHead \omit Rest c4 r s d",
        "C3 Quarter without NoteHead, - Quarter without Rest, s Quarter,"
            + " D3 Quarter without NoteHead")]
    [TestCase(
        @"\omit Beam c8 d4 r8",
        "C3 Eighth without Beam, D3 Quarter, - Eighth without Beam")]
    [TestCase(
        @"\hide Slur \omit PhrasingSlur c4\(( d) e\)",
        "C3 Quarter(\\( without PhrasingSlur hidden Slur, D3 Quarter), E3 Quarter\\)")]
    [TestCase(
        @"\omit Script \hide Fingering c4-.-1 d-2 e",
        "C3 Quarter without Script hidden Fingering finger 1 Staccato,"
            + " D3 Quarter hidden Fingering finger 2, E3 Quarter")]
    [TestCase(
        @"\omit DynamicText \omit Hairpin c4\p\< d e\!",
        "C3 Quarter without DynamicText without Hairpin p <, D3 Quarter, E3 Quarter !")]
    // It is for the breath mark between two notes, also when it comes after that
    [TestCase(
        @"c4 \breathe \once \omit BreathingSign d \breathe e",
        "C3 Quarter without BreathingSign breath, D3 Quarter breath, E3 Quarter")]
    [TestCase(
        @"\hide BreathingSign c4 \breathe",
        "C3 Quarter hidden BreathingSign breath")]
    // Small notes that have no such sign are fine
    [TestCase(@"\omit Slur \omit Beam \grace d8 c4", "{D3 Eighth} C3 Quarter")]
    [TestCase(
        @"\omit Slur \acciaccatura d8 c4",
        @"1:11: grace notes after this \omit Slur are not supported yet: write \undo"
            + @" \omit Slur before them")]
    public void MoreSignsThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Those of a whole staff, and the numbers of the bars
    [TestCase(
        @"\omit Staff.Clef c4 \once \hide Staff.BarLine d \undo \omit Staff.Clef e",
        "Omitted Clef FromHere C3 Quarter, Hidden BarLine Here D3 Quarter,"
            + " Omitted Clef UntilHere E3 Quarter")]
    [TestCase(
        @"\hide Staff.KeySignature \omit Staff.KeyCancellation \omit Staff.TimeSignature"
            + @" \omit Score.BarNumber c4",
        "Hidden KeySignature FromHere Omitted KeyCancellation FromHere"
            + " Omitted TimeSignature FromHere Omitted BarNumber FromHere C3 Quarter")]
    [TestCase(
        @"<< { c'4 \omit Staff.BarLine } \\ { e4 } >> d",
        "C4 Quarter with {E3 Quarter}, Omitted BarLine FromHere D3 Quarter")]
    [TestCase(@"\omit Clef c4", @"1:11: Clef is not for one voice: write \omit Staff.Clef")]
    [TestCase(
        @"\hide BarNumber c4",
        @"1:11: BarNumber is not for one voice: write \hide Score.BarNumber")]
    [TestCase(
        @"\omit Staff.Stem c4",
        @"1:11: Staff.Stem is only supported for one voice: write \omit Stem")]
    [TestCase(
        @"c4 \omit Staff.Clef",
        @"1:14: nothing is played after this \omit Staff.Clef: a note or rest must follow")]
    public void SignsOfAStaffThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string SignNames =
        @"write \omit or \hide with NoteHead, Rest, Stem, Flag, Beam, Dots, Accidental,"
        + " TupletNumber, TupletBracket, Slur, PhrasingSlur, Tie, Script, Fingering, TextScript,"
        + " DynamicText, Hairpin, BreathingSign, Staff.Clef, Staff.KeySignature,"
        + " Staff.KeyCancellation, Staff.TimeSignature, Staff.BarLine or Score.BarNumber, or"
        + @" \hide c4 for a note without its head";

    [TestCase(@"\grace \hide d8 c4", 1)]
    [TestCase(@"\afterGrace \hide c4 { \hide d8 e } f", 2)]
    [TestCase(@"\repeat tremolo 4 { \hide c16 \hide e }", 2)]
    public void OtherNotesWithHiddenHeads(string music, int expected)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(rust.Split(".with_hidden_head(0)").Length - 1, Is.EqualTo(expected));
    }

    private const string NotBothHeads =
        @"a note is an x or a diamond, not both: leave out this \harmonic, or its \xNote";

    [TestCase(@"\xNote { c4 \grace d8 e4 }", 3)]
    [TestCase(@"\grace \xNote d8 c4", 1)]
    [TestCase(@"\afterGrace \xNote c4 { d8 } e4", 1)]
    [TestCase(@"\xNote { \afterGrace c4 { d8 } } e4", 2)]
    public void SmallNotesWithCrosses(string music, int expected)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(rust.Split(".with_heads(HeadShape::Cross)").Length - 1, Is.EqualTo(expected));
    }

    [Test]
    public void GraceNotesHaveTheHeadsOfTheNotesAroundThem()
    {
        string rust = Answer(
            @"music m { \xNotesOn \grace d8 c4 \xNotesOff \grace d8 c4 }");
        // The first grace note and the note after it
        Assert.That(rust.Split(".with_heads(HeadShape::Cross)").Length - 1, Is.EqualTo(2));
    }

    [TestCase(
        @"\improvisationOn cis4 <d f>8 r \improvisationOff e4",
        "C#3 Quarter Slash, <D3 F3> Eighth Slash, - Eighth, E3 Quarter")]
    [TestCase(
        @"\improvisationOn c4 \xNotesOn d",
        @"1:31: the \improvisationOn" + StillHolds + @"\improvisationOff first")]
    public void Slashes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string StillHolds = " before this still holds here: write ";

    private const string OneNoteOfTheChord =
        @"in a chord a \harmonic is for one note, so write it after that one, as in <c f\harmonic>4";

    // Each kind is for all arpeggios from there on, until the next one
    [TestCase(
        @"\arpeggioArrowUp c4\arpeggio d \arpeggioArrowDown e\arpeggio f\arpeggio",
        "C3 Quarter arpeggio ArrowUp, D3 Quarter, E3 Quarter arpeggio ArrowDown,"
            + " F3 Quarter arpeggio ArrowDown")]
    [TestCase(
        @"\arpeggioBracket c4\arpeggio \arpeggioParenthesis d\arpeggio \arpeggioNormal e\arpeggio f",
        "C3 Quarter arpeggio Bracket, D3 Quarter arpeggio Parenthesis, E3 Quarter arpeggio,"
            + " F3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { c4\arpeggio \arpeggioArrowDown d\arpeggio }",
        "C3 Quarter arpeggio, D3 Quarter arpeggio ArrowDown, C3 Quarter arpeggio ArrowDown,"
            + " D3 Quarter arpeggio ArrowDown")]
    // Other voices start with a wavy line, and after them it is as it was
    [TestCase(
        @"\arpeggioArrowDown << { c'4\arpeggio } \\ { \arpeggioBracket e4\arpeggio } >> d\arpeggio",
        "C4 Quarter arpeggio with {E3 Quarter arpeggio Bracket}, D3 Quarter arpeggio ArrowDown")]
    // The voice itself goes on in the first of these
    [TestCase(
        @"\arpeggioArrowDown << { \voiceOne c'4\arpeggio \arpeggioBracket } \new Voice {"
            + @" \voiceTwo e4\arpeggio } >> \oneVoice d\arpeggio",
        "C4 Quarter arpeggio ArrowDown with {E3 Quarter arpeggio}, D3 Quarter arpeggio Bracket")]
    public void KindsOfArpeggios(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Dynamics: how loud it is from a note on
    [TestCase(
        @"c4\ppp c\pp c\p c\mp", "C3 Quarter ppp, C3 Quarter pp, C3 Quarter p, C3 Quarter mp")]
    [TestCase(
        @"c4\mf c\f c\ff c\fff", "C3 Quarter mf, C3 Quarter f, C3 Quarter ff, C3 Quarter fff")]
    // With the other marks in any order, after a chord, and with spaces
    [TestCase(
        @"c4\p~( c)\f <c e>\mf~ <c e> \p",
        "C3 Quarter~( p, C3 Quarter) f, <C3 E3> Quarter~ mf, <C3 E3> Quarter p")]
    [TestCase(
        @"\repeat unfold 2 { c4\p d } \tuplet 3/2 { c8\f d e }",
        "C3 Quarter p, D3 Quarter, C3 Quarter p, D3 Quarter, C3 Eighth/3 f, D3 Eighth/3,"
            + " E3 Eighth/3!")]
    [TestCase(@"c4\p\f", @"1:15: a note has at most one dynamic, and this one has \p already")]
    // A rest can have one too, for what follows it
    [TestCase(@"r4\p c r8.\f", "- Quarter p, C3 Quarter, - Eighth. f")]
    [TestCase(@"r4\p\f", @"1:15: a rest has at most one dynamic, and this one has \p already")]
    [TestCase(@"r4\p-.", "1:15: a rest cannot have a -., only a note can")]
    [TestCase(@"c4\pd", @"1:13: '\pd'" + NotInMusic)]
    [TestCase(
        @"c4\ppppp c\pppp c\ffff c\fffff c\sf c\sfz c\fz c\rfz c\fp c\sfp",
        "C3 Quarter ppppp, C3 Quarter pppp, C3 Quarter ffff, C3 Quarter fffff, C3 Quarter sf,"
            + " C3 Quarter sfz, C3 Quarter fz, C3 Quarter rfz, C3 Quarter fp, C3 Quarter sfp")]
    [TestCase(
        @"c4\sp c\spp c\sff c\n", "C3 Quarter sp, C3 Quarter spp, C3 Quarter sff, C3 Quarter n")]
    [TestCase(@"r4\n", "- Quarter n")]
    [TestCase(@"\after 8 \sp c4^\n", "C3 Quarter n (above) later {s Eighth sp}")]
    [TestCase(@"c4\< d\sfz\> e\!", "C3 Quarter <, D3 Quarter sfz >, E3 Quarter !")]
    [TestCase(@"c4\p\sfz", @"1:15: a note has at most one dynamic, and this one has \p already")]
    [TestCase(@"c4\sffz", @"1:13: '\sffz'" + NotInMusic)]
    public void Dynamics(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Articulations: each has a short name and a long one
    [TestCase(
        "c4-. c-! c-- c-_ c-> c-^",
        "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
            + " C3 Quarter Accent, C3 Quarter Marcato")]
    [TestCase(
        @"c4\staccato c\staccatissimo c\tenuto c\portato c\accent c\marcato",
        "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
            + " C3 Quarter Accent, C3 Quarter Marcato")]
    // More than one, with the other marks in any order, after a chord, and with spaces
    [TestCase(
        @"c4->~\p-. c <c e>-- ->",
        "C3 Quarter~ p Accent Staccato, C3 Quarter, <C3 E3> Quarter Tenuto Accent")]
    // After a dotted note, and next to what looks like it
    [TestCase(
        @"c4.-. <c e>8-> \tuplet 3/2 { c8-. d e-. }",
        "C3 Quarter. Staccato, <C3 E3> Eighth Accent, C3 Eighth/3 Staccato, D3 Eighth/3,"
            + " E3 Eighth/3! Staccato")]
    [TestCase("c4-.-.", "1:15: a note has at most one -.")]
    [TestCase(
        @"c4-.\staccato", @"1:15: a note has at most one \staccato, and this one has -. already")]
    [TestCase("r4-.", "1:13: a rest cannot have a -., only a note can")]
    [TestCase("c4-+", "1:14: '+'" + NotInMusic)]
    [TestCase(
        "c4-d",
        @"1:13: a - must be right in front of words or a sign, like c4-""dolce"", c4-., c4-1,"
            + @" c4-\fermata or c4-(")]
    public void Articulations(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Fermatas: on notes, chords and rests, with the other marks in any order
    [TestCase(
        @"c4\fermata <c e>\fermata r\fermata",
        "C3 Quarter fermata, <C3 E3> Quarter fermata, - Quarter fermata")]
    [TestCase(
        @"c2.-.\fermata\p~ c4 \fermata \tuplet 3/2 { c8 r\ff\fermata e }",
        "C3 Half.~ p fermata Staccato, C3 Quarter fermata, C3 Eighth/3, - Eighth/3 ff fermata,"
            + " E3 Eighth/3!")]
    [TestCase(
        @"c4\fermata\fermata",
        @"1:21: a note has at most one fermata, and this one has \fermata already")]
    [TestCase(
        @"c4\shortfermata <c e>\longfermata r\verylongfermata",
        "C3 Quarter short fermata, <C3 E3> Quarter long fermata, - Quarter verylong fermata")]
    [TestCase(
        @"c4\longfermata\shortfermata",
        @"1:25: a note has at most one fermata, and this one has \longfermata already")]
    [TestCase(
        @"r4\fermata\fermata",
        @"1:21: a rest has at most one fermata, and this one has \fermata already")]
    [TestCase(
        @"c4\veryshortfermata d^\henzeshortfermata r\henzelongfermata",
        "C3 Quarter veryshort fermata, D3 Quarter henzeshort fermata (above),"
            + " - Quarter henzelong fermata")]
    [TestCase(@"c4\tinyfermata", @"1:13: '\tinyfermata'" + NotInMusic)]
    public void Fermatas(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words over and under notes, chords and rests, with the other marks in any order
    [TestCase(
        @"c4^""pizz."" d_""dolce"" e-""also under"" <c e>^""div."" r^""tacet""",
        "C3 Quarter over 'pizz.', D3 Quarter under 'dolce', E3 Quarter under 'also under',"
            + " <C3 E3> Quarter over 'div.', - Quarter over 'tacet'")]
    // As many as there are, in their order, and with spaces
    [TestCase(
        @"c4^""a""_""b"" ^ ""c""^""c""~\p-> c-1^""d""\trill",
        "C3 Quarter~ p over 'a' over 'c' over 'c' under 'b' Accent,"
            + " C3 Quarter finger 1 over 'd' Trill")]
    [TestCase(
        @"\tuplet 3/2 { c8^""a"" r_""b"" e }",
        "C3 Eighth/3 over 'a', - Eighth/3 under 'b', E3 Eighth/3!")]
    // Nothing in them is a comment, a brace or a note
    [TestCase(
        @"c4^""50% {c4} %{"" \tempo ""a"" d", "C3 Quarter over '50% {c4} %{', D3 Quarter 'a'")]
    [TestCase(@"R1*2^""tacet""", "- Bar4_Quarter over 'tacet', - Bar4_Quarter")]
    [TestCase(@"\relative c' { c4^""a"" b }", "C4 Quarter over 'a', B3 Quarter")]
    // Without words these are articulations
    [TestCase(@"c4-_ d-^", "C3 Quarter Portato, D3 Quarter Marcato")]
    [TestCase(@"c4^""""", @"1:14: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(@"c4^""a", @"1:14: these words never end: close them with "" on the same line")]
    [TestCase(@"c4_""a\b""", @"1:14: words cannot have a '\'" + NotDrawable)]
    [TestCase(
        @"\grace d8^""a"" c4",
        "{D3 Eighth over 'a'} C3 Quarter")]
    public void WordsOverAndUnderNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \markup has words with styles; those of one style are only one part
    [TestCase(
        @"c4^\markup \italic ""dolce"" d_\markup \bold solo e-\markup tutti f^\markup { a b }",
        "C3 Quarter over 'dolce'.italic(), D3 Quarter under 'solo'.bold(),"
            + " E3 Quarter under 'tutti', F3 Quarter over 'a b'")]
    [TestCase(
        @"c4^\markup { \italic { poco ""a poco"" \bold più } \dynamic f \dynamic p e }\p d",
        "C3 Quarter p over 'poco a poco'.italic() 'più'.bold().italic() 'f'.dynamic()"
            + " 'p'.dynamic() 'e', D3 Quarter")]
    // Those before the brace are for all of it, and the last one of a kind counts
    [TestCase(
        @"c4^\markup\bold\large{ a \normal-weight b \upright \small \normalsize c"
            + @" \tiny { d \huge e } }",
        "C3 Quarter over 'a'.bold().with_size(1) 'b'.with_size(1) 'c'.bold()"
            + " 'd'.bold().with_size(-2) 'e'.bold().with_size(2)")]
    [TestCase(
        "c4^\\markup { a % not } this\n %{ nor this %} b } d", "C3 Quarter over 'a b', D3 Quarter")]
    [TestCase(@"c4^\markup \italic (x) r_\markup { y }",
        "C3 Quarter over '(x)'.italic(), - Quarter under 'y'")]
    [TestCase(@"c4^\markup { }", @"1:14: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \bold """"",
        @"1:14: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \bold",
        @"1:14: a \markup needs words after it, as in c4^\markup \italic ""dolce""")]
    [TestCase(
        @"c4^\markup", @"1:14: a \markup needs words after it, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"\markup \bold ""x"" c4",
        @"1:11: a \markup is only for the words of a \mark, \textMark or \tempo, and for those over"
            + @" or under a note, right after a ^ or _, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \ellipse a", @"1:14: \ellipse" + OtherCommands)]
    [TestCase(@"c4^\markup \medium a", @"1:14: \medium" + OtherCommands)]
    [TestCase(@"c4^\markup { a \vcenter { b } }", @"1:26: \vcenter" + OtherCommands)]
    [TestCase(
        @"c4^\markup { a#b }",
        @"1:24: words with a # or $ need quotes, as in ""a#b""")]
    [TestCase(
        @"c4^\markup { più \dynamic forte }",
        @"1:37: a \dynamic has only the letters f, m, n, p, r, s and z, as in \dynamic sfz")]
    [TestCase(@"c4^\markup { ""a }", @"1:24: these words never end: close them with "" on the same line")]
    [TestCase(@"c4^\markup ""a\b""", @"1:14: words cannot have a '\'" + NotDrawable)]
    public void WordsWithStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string OtherCommands =
        @" is not supported in a \markup: use \bold, \italic, \dynamic, \normal-weight, \upright,"
        + @" \smallCaps, \tiny, \small, \normalsize, \large, \huge, \smaller, \larger,"
        + @" \fontsize #3, \super, \sub, \underline, \box, \rounded-box, \circle, \parenthesize,"
        + @" \center-align, \line, \concat, \column, \left-column, \center-column or"
        + @" \right-column, or signs such as \sharp, \flat, \note { 4. } #1 and"
        + @" \musicglyph ""scripts.segno""";

    // Signs and notes are parts like words, of the size that is asked for
    [TestCase(@"c4^\markup \sharp", "'Sharp'")]
    [TestCase(@"c4^\markup { B \large \flat }", "'B' 'Flat'.with_size(1)")]
    [TestCase(
        @"c4^\markup \concat { \doubleflat \sesquisharp }",
        "'Joined(DoubleFlat | SharpAndHalf)'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.segno""", "'Segno'")]
    [TestCase(@"c4^\markup { \musicglyph #""scripts.ufermata"" x }", "'Fermata' 'x'")]
    [TestCase(@"c4^\markup \note { 4. } #1", "'Quarter. up'")]
    [TestCase(
        @"c4^\markup { \note {8} #UP = \note { \breve } #-1 }",
        "'Eighth up' '=' 'DoubleWhole down'")]
    [TestCase(@"c4^\markup \center-align ""a b""", "'Centered(a b)'")]
    [TestCase(
        @"c4^\markup \parenthesize { \natural a }",
        "'Parentheses(Natural)' 'Parentheses(a)'")]
    // A small capital is two steps smaller than a large one
    [TestCase(@"c4^\markup \smallCaps ""Fine""", "'Joined(F | INE.size -2)'")]
    [TestCase(@"c4^\markup \caps \bold fine", "'FINE'.bold().with_size(-2)")]
    [TestCase(@"c4^\markup \smallCaps { A \dynamic mf }", "'A' 'mf'.dynamic()")]
    public void SignsInWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo("C3 Quarter over " + expected));
    }

    private const string OneLength =
        @"a \note has one length in its braces, and #1 after them for a stem that goes up or #-1 for"
        + @" one that goes down, as in c4^\markup \note { 4. } #1";

    [TestCase(@"c4^\markup \note { 4 }", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup \note { 4 8 } #1", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup \note { 4 } #0.5", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup { \note 4 }",
        @"1:24: a \note has its length in braces, as in c4^\markup \note { 4. } #1")]
    [TestCase(
        @"c4^\markup \sans a",
        @"1:14: a \sans is not supported: there is only one font for words")]
    public void MistakesInSignsInWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"c4^\markup \musicglyph ""scripts.none""", "1:22: there is no such sign: use ")]
    [TestCase(
        @"c4^\markup { \musicglyph x }",
        @"1:24: a \musicglyph needs the name of a sign: use ")]
    public void UnknownSigns(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.StartWith(expected));
    }

    // Also the words of a \textMark, \textEndMark and \sectionLabel
    [TestCase(@"\textMark \markup \italic x c4", "C3 Quarter from 'x.italic'")]
    [TestCase(@"\sectionLabel \markup { a \flat } c4", "C3 Quarter from 'a | Flat'")]
    [TestCase(@"c4 \textEndMark \markup \bold x", "C3 Quarter until 'x.bold'")]
    public void StyledWordsAtABarline(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Boxes, columns and the like are groups of words, and can be inside each other
    [TestCase(@"c4^\markup \box ""A""", "C3 Quarter over 'Box(A)'")]
    [TestCase(@"c4^\markup \circle \bold 1", "C3 Quarter over 'Circle(1.bold)'")]
    [TestCase(@"c4^\markup \rounded-box A", "C3 Quarter over 'RoundedBox(A)'")]
    [TestCase(@"c4^\markup \bold \underline u", "C3 Quarter over 'Underline(u.bold)'")]
    [TestCase(
        @"c4^\markup \column { a ""b c"" }",
        "C3 Quarter over 'Column(a | b c)'")]
    [TestCase(
        @"c4_\markup { x \center-column { a b } \right-column { c d } y }",
        "C3 Quarter under 'x' 'CenterColumn(a | b)' 'RightColumn(c | d)' 'y'")]
    [TestCase(@"c4^\markup \left-column { a b }", "C3 Quarter over 'LeftColumn(a | b)'")]
    // Words that are together have no space between them, and are smaller when they are raised
    [TestCase(
        @"c4^\markup \concat { x \super 2 }",
        "C3 Quarter over 'Joined(x | Raised(2.size -3))'")]
    [TestCase(
        @"c4^\markup { \concat { H \sub 2 O } a }",
        "C3 Quarter over 'Joined(H | Lowered(2.size -3) | O)' 'a'")]
    [TestCase(@"c4^\markup \concat { a ""b c"" d }", "C3 Quarter over 'Joined(ab cd)'")]
    // A command before braces is for each thing in them, and braces in a list are a part of it
    [TestCase(@"c4^\markup \box { a \bold b }", "C3 Quarter over 'Box(a)' 'Box(b.bold)'")]
    [TestCase(@"c4^\markup \box \column { a b }", "C3 Quarter over 'Box(Column(a | b))'")]
    [TestCase(
        @"c4^\markup \column { a \bold { b c } }",
        "C3 Quarter over 'Column(a | b.bold | c.bold)'")]
    [TestCase(@"c4^\markup \column \bold { a b }", "C3 Quarter over 'Column(a.bold | b.bold)'")]
    [TestCase(
        @"c4^\markup \column { a \line { b c } }",
        "C3 Quarter over 'Column(a | Line(b c))'")]
    // A \fontsize adds to the size, while the names of sizes take its place
    [TestCase(@"c4^\markup \fontsize #3 ""big""", "C3 Quarter over 'big'.with_size(3)")]
    [TestCase(
        @"c4^\markup { \large { a \fontsize #-2 b } \fontsize #2 \large c }",
        "C3 Quarter over 'a'.with_size(1) 'b'.with_size(-1) 'c'.with_size(1)")]
    [TestCase(
        @"c4^\markup { \larger a \smaller b }",
        "C3 Quarter over 'a'.with_size(1) 'b'.with_size(-1)")]
    [TestCase(
        @"c4^\markup \fontsize #2 \column { a b }",
        "C3 Quarter over 'Column 2(a.size 2 | b.size 2)'")]
    [TestCase(@"c4^\markup \huge \box a", "C3 Quarter over 'Box 2(a.size 2)'")]
    [TestCase(@"c4^\markup { ""#1"" }", "C3 Quarter over '#1'")]
    [TestCase(@"c4^\markup \fontsize 3 a", "1:14: " + NoSteps)]
    [TestCase(@"c4^\markup \fontsize #2.5 a", "1:14: " + NoSteps)]
    [TestCase(@"c4^\markup { \fontsize #'x a }", "1:24: " + NoSteps)]
    [TestCase(
        @"c4^\markup \fontsize #13 a",
        "1:14: these words would be 13 steps larger than usual: at most 12 can be drawn")]
    [TestCase(
        @"c4^\markup \fontsize #-10 \super a",
        "1:14: these words would be 13 steps smaller than usual: at most 12 can be drawn")]
    [TestCase(@"c4^\markup { #3 a }", "1:24: " + NoNumber)]
    [TestCase(@"c4^\markup \bold #3 a", "1:14: " + NoNumber)]
    [TestCase(
        @"c4^\markup \column a",
        @"1:14: a \column has its words in braces right after it, as in \column { a b }")]
    [TestCase(
        @"c4^\markup \concat \line { a b }",
        @"1:14: a \concat has its words in braces right after it, as in \concat { a b }")]
    [TestCase(
        @"c4^\markup { \column { } a }",
        @"1:24: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(
        @"c4^\markup \underline \box \underline a",
        "1:14: these words have a line under them already")]
    [TestCase(
        @"c4^\markup \box \box \box \box \box \box \box \box \box a",
        @"1:14: these are too many commands such as \box or \column inside each other: at most 8")]
    public void GroupsOfWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NoSteps =
        @"a \fontsize needs a # and a whole number after it, as in \fontsize #3 or \fontsize #-2";

    private const string NoNumber =
        @"a # is only for the whole number after a \fontsize, as in \fontsize #3: write words that"
        + " have one between quotes";

    // A \mark or \tempo can have the same words; those of a \tempo are bold
    [TestCase(@"\mark \markup \box ""A"" c4", "C3 Quarter mark 'Box(A)'")]
    [TestCase(@"\mark \markup Solo c4", "C3 Quarter mark 'Solo'")]
    [TestCase(@"\tempo \markup \italic ""Lento"" c4", "C3 Quarter 'Lento.bold.italic'")]
    [TestCase(
        @"\tempo \markup { \box Fast \normal-weight now } 4 = 60 c4",
        "C3 Quarter at 60 Quarter 'Box(Fast.bold) | now'")]
    [TestCase(@"\tempo \markup Lento c4", "C3 Quarter 'Lento'")]
    [TestCase(
        @"c4 \tempo \markup Lento 8",
        @"1:35: a length right after the words of a \tempo is for its speed, as in \tempo"
            + @" ""Allegro"" 4 = 90: write out the note, like c4")]
    public void MarksAndTemposWithStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // All staves share one \mark, so two at the same time have the same words and styles
    [TestCase(@"\box A", @"\box A", "same")]
    [TestCase(@"\box A", @"\circle A", "1:69: another \\mark is at the same time,"
        + " on line 1: all staves of a score share one")]
    public void StavesShareStyledMarks(string first, string second, string expected)
    {
        string score = TranslateScore(
            @"\new Staff { c1 \mark \markup " + first + @" d } \new Staff { c1 \mark \markup "
                + second + " d }");
        Assert.That(score.StartsWith("1:") ? score : "same", Is.EqualTo(expected));
    }

    private const string NoSideOver =
        @"1:13: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
        + @" c4^\fermata or c4^(";

    // With a ^ a sign is over its note, and with a _ under it, wherever it would be otherwise
    [TestCase(
        "c4^. c_! c^- c__ c_> c^^",
        "C3 Quarter Staccato (above), C3 Quarter Staccatissimo (below),"
            + " C3 Quarter Tenuto (above), C3 Quarter Portato (below),"
            + " C3 Quarter Accent (below), C3 Quarter Marcato (above)")]
    [TestCase(
        @"c4^\staccato_\accent^\fermata_\downbow^\trill",
        "C3 Quarter fermata (above) Down bow (below) Trill (above) Staccato (above) Accent"
            + " (below)")]
    [TestCase(
        @"R1^\fermata r4_\fermata", "- Bar4_Quarter fermata (above), - Quarter fermata (below)")]
    // A - says nothing about the side
    [TestCase(
        @"c4-\fermata-\staccato-(-\trill d)", "C3 Quarter( fermata Trill Staccato, D3 Quarter)")]
    // Fingers, also when they are the same, and those inside a chord
    [TestCase(
        "c4^1_1-2 <c_1 e^2 g-3>4^4",
        "C3 Quarter finger 1 (above) finger 1 (below) finger 2,"
            + " <C3 E3 G3> Quarter finger 4 (above) finger 1 for note 0 (below) finger 2 for"
            + " note 1 (above) finger 3 for note 2")]
    [TestCase("c4^( d)_( e)", "C3 Quarter( (above), D3 Quarter)( (below), E3 Quarter)")]
    [TestCase(@"c4^ \fermata^""a""^.", "C3 Quarter fermata (above) over 'a' Staccato (above)")]
    [TestCase("c4^._.", "1:15: a note has at most one _., and this one has ^. already")]
    [TestCase(@"c4^\trill_\trill", @"1:21: a note has at most one \trill")]
    [TestCase("r4^.", "1:13: a rest cannot have a ^., only a note can")]
    [TestCase(@"r4_\trill", @"1:13: a rest cannot have a _\trill, only a note can")]
    [TestCase("c4^7", "1:13: a finger is 0 to 5, like c4-1, not 7")]
    [TestCase(
        @"\grace c8^. d4", "{C3 Eighth Staccato (above)} D3 Quarter")]
    [TestCase(
        @"\grace c8^( d4) \grace { e16_( f } g4)",
        "{( C3 Eighth slur (above)} D3 Quarter),"
            + " {( E3 Sixteenth slur (below), F3 Sixteenth} G3 Quarter)")]
    [TestCase(
        @"\appoggiatura c8^( d4)", "1:28: \\appoggiatura has a slur already: leave out this (")]
    [TestCase("c4^d", NoSideOver)]
    [TestCase("c4^~ c", NoSideOver)]
    [TestCase(@"c4^\!", NoSideOver)]
    [TestCase("c8^[ d]", NoSideOver)]
    [TestCase(
        "c4_",
        @"1:13: a _ must be right in front of words or a sign, like c4_""dolce"", c4_., c4_1,"
            + @" c4_\fermata or c4_(")]
    [TestCase(@"c4_\verylongfermata", "C3 Quarter verylong fermata (below)")]
    [TestCase(@"c4^\tinyfermata", @"1:14: '\tinyfermata'" + NotInMusic)]
    public void SignsAboveAndBelowTheirNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Bow strokes: on notes and chords, with the other marks in any order
    [TestCase(@"c4\downbow <c e>\upbow", "C3 Quarter Down bow, <C3 E3> Quarter Up bow")]
    [TestCase(
        @"c2.-.\upbow\p~ c4 \downbow\fermata( \tuplet 3/2 { c8 d\upbow e) }",
        "C3 Half.~ p Up bow Staccato, C3 Quarter( fermata Down bow, C3 Eighth/3,"
            + " D3 Eighth/3 Up bow, E3 Eighth/3!)")]
    [TestCase(
        @"c4\downbow\downbow",
        @"1:21: a note has at most one bow stroke, and this one has \downbow already")]
    [TestCase(
        @"c4\upbow-.\downbow",
        @"1:21: a note has at most one bow stroke, and this one has \upbow already")]
    [TestCase(@"r4\downbow", @"1:13: a rest cannot have a \downbow, only a note can")]
    [TestCase(@"c4\downbows", @"1:13: '\downbows'" + NotInMusic)]
    public void BowStrokes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"c4\trill d\prall e\mordent f\turn g\reverseturn",
        "C3 Quarter Trill, D3 Quarter ShortTrill, E3 Quarter Mordent, F3 Quarter Turn,"
            + " G3 Quarter InvertedTurn")]
    [TestCase(
        @"c4\prallprall d\prallmordent e\upprall f\downprall g\prallup a\pralldown b\lineprall",
        "C3 Quarter LongerTrill, D3 Quarter TrillAndMordent, E3 Quarter TrillFromBelow,"
            + " F3 Quarter TrillFromAbove, G3 Quarter TrillThenUp, A3 Quarter TrillThenDown,"
            + " B3 Quarter TrillAfterLongNote")]
    [TestCase(
        @"c4\upmordent d\downmordent e\slashturn f\haydnturn",
        "C3 Quarter MordentFromBelow, D3 Quarter MordentFromAbove, E3 Quarter SlashedTurn,"
            + " F3 Quarter HaydnTurn")]
    [TestCase(@"c4\prallprall\prallprall", @"1:24: a note has at most one \prallprall")]
    [TestCase(@"r4\haydnturn", @"1:13: a rest cannot have a \haydnturn, only a note can")]
    [TestCase(@"c4\turnslash", @"1:13: '\turnslash'" + NotInMusic)]
    [TestCase(
        @"c4\flageolet d\open e\stopped f\snappizzicato",
        "C3 Quarter Harmonic, D3 Quarter Open, E3 Quarter LeftHandPizzicato,"
            + " F3 Quarter SnapPizzicato")]
    [TestCase(
        @"<c e>4\turn-1\p\trill-.\downbow",
        "<C3 E3> Quarter p Down bow finger 1 Turn Trill Staccato")]
    [TestCase(@"c4\trill\turn\trill", @"1:24: a note has at most one \trill")]
    [TestCase(@"r4\trill", @"1:13: a rest cannot have a \trill, only a note can")]
    [TestCase(@"c4\trillo", @"1:13: '\trillo'" + NotInMusic)]
    public void OrnamentsAndWhatStringPlayersDo(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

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
    [TestCase(@"r4\segno", @"1:13: a rest cannot have a \segno, only a note can")]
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
