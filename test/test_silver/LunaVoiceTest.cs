using NUnit.Framework;

/// <summary>Several voices on one staff</summary>
[TestFixture]
public class LunaVoiceTest : LunaTranslatorTest
{
    // Two voices on one staff: with { } are the notes of the second one, from the same moment on
    [TestCase(
        @"c4 << { d8 e f4 } \\ { <a, c>4 r } >> g4",
        "C3 Quarter, D3 Eighth with {<A2 C3> Quarter, - Quarter}, E3 Eighth, F3 Quarter,"
            + " G3 Quarter")]
    // A length, a q and the notes of \relative go on from the first one to the second one, and on
    // after both
    [TestCase(
        @"<< { c'2 } \\ { e d } >> c",
        "1:25: all voices must be equally long, but this one is longer than the first: fill the"
            + " shorter one with rests, or with s for silence")]
    [TestCase(
        @"<< { <c e>4 r } \\ { q s } >> q2",
        "<C3 E3> Quarter with {<C3 E3> Quarter, s Quarter}, - Quarter, <C3 E3> Half")]
    [TestCase(
        @"\relative c' { c4 << { d e } \\ { g a } >> b }",
        "C4 Quarter, D4 Quarter with {G4 Quarter, A4 Quarter}, E4 Quarter, B4 Quarter")]
    [TestCase(
        @"<< \relative c' { c4 d } \\ \transpose c d { c4 d } >> r2",
        "C4 Quarter with {D3 Quarter, E3 Quarter}, D4 Quarter, - Half")]
    [TestCase(
        @"<< { c'1 | R1 } \\ { R1 | e1 } >>",
        "C4 Whole with {- Bar4_Quarter, E3 Whole}, - Bar4_Quarter")]
    [TestCase(
        @"<< { cis'!2~ cis' } \\ { a4 \skip 4 g2 } >>",
        "C#4 Half~ shown 0 with {A3 Quarter, s Quarter, G3 Half}, C#4 Half")]
    [TestCase(
        @"<< { \repeat unfold 2 { c'4 } } \\ { e2 } >> r2",
        "C4 Quarter with {E3 Half}, C4 Quarter, - Half")]
    // Whatever is around them holds for both, or goes over them
    [TestCase(@"\repeat volta 2 { << { c'1 } \\ { c } >> }", "|: C4 Whole :| 2 with {C3 Whole}")]
    [TestCase(@"\transpose c d { << { c'1 } \\ { c } >> }", "D4 Whole with {D3 Whole}")]
    [TestCase(
        @"c4(\p\< << { d' } \\ { e } >> r4 c\!)",
        "C3 Quarter( p <, D4 Quarter with {E3 Quarter}, - Quarter, C3 Quarter) !")]
    public void TwoVoicesOnOneStaff(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // There can be a third and a fourth one; a length goes on from each to the next
    [TestCase(
        @"<< { c'2 } \\ { c4 d } \\ { e g } >> r2",
        "C4 Half with {C3 Quarter, D3 Quarter} with {E3 Quarter, G3 Quarter}, - Half")]
    [TestCase(
        @"\relative c' { << { e'4 } \\ { c, } \\ { g'-. } \\ { \grace d8 e4 } >> c2 }",
        "E5 Quarter with {C4 Quarter} with {G4 Quarter Staccato} with {{D4 Eighth} E4 Quarter},"
            + " C4 Half")]
    [TestCase(
        @"<< { c'2 } \\ { c2 } \\ { \stemDown g8 a b4 } >>",
        "C4 Half with {C3 Half} with {G3 Eighth stem (below), A3 Eighth stem (below),"
            + " B3 Quarter stem (below)}")]
    // Each is checked, also against the others
    [TestCase(
        @"<< { c'2 } \\ { c2 } \\ { e4 } >>",
        "1:35: all voices must be equally long, but this one is shorter than the first: fill the"
            + " shorter one with rests, or with s for silence")]
    [TestCase(
        @"<< { c'2 } \\ { c2 } \\ { e4( g } >>",
        "1:39: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(
        @"<< { c'2 } \\ { c2 } \\ { c2 } \\ { e4~ g } >>",
        "1:49: this ~ ties E3 to G3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"<< { c'4 d' } \\ { c4 \key g \major d } \\ { e4 \key d \major f } >>",
        "1:59: another \\key starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'4 d' } \\ { c4 \ottava 1 d } \\ { e4 \ottava -1 f } >>",
        "1:55: another \\ottava starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'4 } \\ { c4 \ottava 1 } \\ { e4 \ottava -1 } >> d",
        "1:50: another \\ottava starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'1 d'2. } \\ { c1 \time 3/4 d2. } \\ { e1 \time 2/4 f2. } >>",
        "1:59: another \\time starts at the same time, on line 1: all staves of a score share"
            + " one")]
    [TestCase(
        @"<< { c'1 d' } \\ { c d } \\ { e \bar ""||"" f } \\ { g \bar ""|."" a } >>",
        "1:64: another \\bar is at the same time, on line 1: all staves of a score share one")]
    public void ThirdAndFourthVoice(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // What is not possible there, or not yet
    [TestCase(
        @"<< { c4 } >>",
        @"1:11: a staff can have two, three or four voices here, like << { c'4 } \\ { e4 } >>,"
            + @" no more and no fewer")]
    [TestCase(
        @"<< { c4 } \\ { e4 } \\ { g4 } \\ { b4 } \\ { d4 } >>",
        @"1:11: a staff can have two, three or four voices here, like << { c'4 } \\ { e4 } >>,"
            + @" no more and no fewer")]
    [TestCase(
        @"<< { c2 } \\ { e4 } >>",
        "1:24: all voices must be equally long, but this one is shorter than the first: fill the"
            + " shorter one with rests, or with s for silence")]
    [TestCase(
        @"<< { } \\ { e4 } >>", "1:14: nothing is played in this voice: write s1, for example")]
    [TestCase(
        @"<< { c4 } \\ { } >>", "1:24: nothing is played in this voice: write s1, for example")]
    [TestCase(
        @"<< { c4 | } \\ { e4 } >>", "1:19: bar check failed: this | comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"<< { c'2 } \\ { e4 | g } >>", "1:30: bar check failed: this | comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"c4~ << { c4 } \\ { e4 } >>", "1:13: a ~ cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { c4~ } \\ { e4 } >> c4", "1:18: a ~ cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"c4\glissando << { c4 } \\ { e4 } >>",
        @"1:13: a \glissando cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { c4 } \\ { e4~ } >> e4",
        "1:28: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase(
        @"<< { << { c4 } \\ { e4 } >> } \\ { e4 } >>",
        "1:16: voices inside one of several voices are not supported")]
    [TestCase(
        @"<< { c4 } \\ { \partial 4 e4 } >>",
        @"1:26: a \partial goes before the << of the voices")]
    public void WhatIsNotPossibleInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \tempo, \mark and so on are for the whole score, whichever voice they are in
    [TestCase(
        @"<< { c'4 \mark \default d'2. } \\ { \tempo 4 = 90 e2 \tempo ""Lento"" f } >>",
        "C4 Quarter with {E3 Half at 90 Quarter, F3 Half 'Lento'}, D4 Half. mark 1")]
    [TestCase(
        @"<< { c'2 d' } \\ { e4 \mark \default f2. } >> \mark \default c1",
        "C4 Half with {E3 Quarter, F3 Half. mark 1}, D4 Half, C3 Whole mark 2")]
    [TestCase(
        @"<< { c'1 \segnoMark \default d' } \\ { e1 \segnoMark \default f \textEndMark ""Fine"""
            + @" } >>",
        "C4 Whole Segno(1) with {E3 Whole Segno(1), F3 Whole until 'Fine'}, D4 Whole")]
    // At the end of a voice they are for what follows all of them, and signs at the start for what
    // is before
    [TestCase(
        @"<< { c'1 \mark \default } \\ { e1 \mark \default \tempo 4 = 80 \textMark ""Trio"" } >>"
            + @" c",
        "C4 Whole with {E3 Whole}, C3 Whole at 80 Quarter mark 1 from 'Trio'")]
    [TestCase(
        @"c1 << { d'1 } \\ { \codaMark \default e } >>",
        "C3 Whole Coda(1), D4 Whole with {E3 Whole}")]
    [TestCase(@"<< { c'1 } \\ { \numericTimeSignature e1 } >>", "C4 Whole with {numbers E3 Whole}")]
    [TestCase(
        @"<< { \tuplet 3/2 { c'8 \mark \default d' e' } } \\ { e4 } >>",
        "C4 Eighth/3 with {E3 Quarter}, D4 Eighth/3 mark 1, E4 Eighth/3!")]
    [TestCase(
        @"<< { c'2 \tempo 4 = 80 d' } \\ { e2 \tempo 4 = 90 e } >>",
        @"1:47: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"<< { c'2 \mark ""a"" d' } \\ { e2 \mark ""b"" e } >>",
        @"1:20: another \mark is at the same time, on line 1: all staves of a score share one")]
    [TestCase(
        @"<< { c'1 \textEndMark ""a"" } \\ { e1 \textEndMark ""b"" } >>",
        @"1:20: another \textEndMark is at the same time, on line 1: write all words in one of"
            + @" them")]
    [TestCase(
        @"<< { c'2 } \\ { e4 \segnoMark \default e } >>",
        @"1:30: a \segnoMark must be at the end of a bar: this one comes 1/4 into a 4/4 bar")]
    public void TempoAndMarkInAVoiceAreForTheWholeScore(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A repeat in one voice is for all of them, which are cut where it starts and ends
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } } \\ { \repeat volta 2 { e } } >> d",
        "|: C4 Whole :| 2 with {E3 Whole}, D3 Whole")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 f } >> d",
        "|: C4 Whole :| 2 with {E3 Whole}, D4 Whole with {F3 Whole}, D3 Whole")]
    [TestCase(
        @"<< { c'1 d' e' } \\ { \repeat volta 2 { e1 } \alternative { { f } { g } } } >>",
        "|: C4 Whole with {E3 Whole}, [1/2 D4 Whole ] with {F3 Whole},"
            + " [2/2 E4 Whole ] with {G3 Whole}")]
    // The s and R are cut too
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { s1*7/4 e4 } \\ { R1*2 } >>",
        "|: C4 Whole :| 2 with {s Whole} with {- Bar4_Quarter}, D4 Whole with {s Half,"
            + " s Quarter, E3 Quarter} with {- Bar4_Quarter}")]
    // The other voice has its own directions all the time
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { \stemUp e2 e e e } >>",
        "|: C4 Whole :| 2 with {E3 Half stem (above), E3 Half stem (above)},"
            + " D4 Whole with {E3 Half stem (above), E3 Half stem (above)}")]
    // Before the repeat, and at its end
    [TestCase(
        @"<< { \key d \major \repeat volta 2 { c'1 } \key c \major d' } \\ { e1 \clef bass e }"
            + @" >>",
        "|: C4 Whole in D major :| 2 with {E3 Whole}, D4 Whole in C major with {E3 Whole in"
            + " Bass}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'2. } d'4 } \\ { e2 e } >>",
        @"1:16: a note, rest or tuplet of another voice goes on over a repeat sign of this"
            + @" \repeat: it must end there")]
    [TestCase(
        @"<< { \repeat volta 2 { c'2. } d'4 } \\ { e2 \tuplet 3/2 { e4 e e } } >>",
        @"1:16: a note, rest or tuplet of another voice goes on over a repeat sign of this"
            + @" \repeat: it must end there")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 \repeat volta 2 { e } } >>",
        @"1:53: another voice has another \repeat volta: write the same ones in every voice,"
            + @" or in only one of them, which is enough")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } } \\ { \repeat volta 3 { e1 } } >>",
        @"1:47: another voice has another \repeat volta: write the same ones in every voice,"
            + @" or in only one of them, which is enough")]
    [TestCase(
        @"\repeat volta 2 { << { \repeat volta 2 { c'1 } } \\ { e1 } >> }",
        "|: |: C4 Whole :| 2 :| 2 with {E3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 \repeat volta 2 { d' } e' } } \\ { e1 f g } >>",
        "|: C4 Whole with {E3 Whole}, |: D4 Whole :| 2 with {F3 Whole},"
            + " E4 Whole :| 2 with {G3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { \repeat volta 2 { c'1 } } } \\ { \repeat volta 2 { e1 } } >>",
        @"1:16: another voice has another \repeat volta: write the same ones in every voice,"
            + @" or in only one of them, which is enough")]
    [TestCase(
        @"<< { \repeat volta 2 { e'1 } } \\ { \repeat volta 2 { \repeat volta 2 { c1 } } } >>",
        @"1:47: another voice has another \repeat volta: write the same ones in every voice,"
            + @" or in only one of them, which is enough")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } \alternative { { \repeat volta 2 { d'1 } e' } { f' } } }"
            + @" \\ { e1 f \time 2/4 g2 g f1 } >>",
        @"1:107: among the endings only the last one can have a \time")]
    [TestCase(
        @"\tempo 4 = 60 << { \repeat volta 2 { c'1 } d' } \\ { e2 \tempo 4 = 90 e e1 } >>",
        @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one"
            + @" inside its { }, so that every pass starts with it")]
    public void RepeatInOneVoiceIsForAllOfThem(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Slurs, ties and so on go on over a repeat sign and into an ending, in every voice
    [TestCase(
        @"<< { \repeat volta 2 { c'1~ } \alternative { { c' } { c' } } } \\ { c2 d( e1) d } >>",
        "|: C4 Whole~ with {C3 Half, D3 Half(}, [1/2 C4 Whole ] with {E3 Whole)},"
            + " [2/2 C4 Whole ] with {D3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1( } d') } \\ { e1\< f\! } \\ { g1\glissando a } >>",
        "|: C4 Whole( :| 2 with {E3 Whole <} with {G3 Whole slides},"
            + " D4 Whole) with {F3 Whole !} with {A3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1\( } d'\) } \\ { e1\startTrillSpan f\stopTrillSpan } >>",
        @"|: C4 Whole\( :| 2 with {E3 Whole wave}, D4 Whole\) with {F3 Whole wave ends}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'8[ } d'] } \\ { e8[ e] } >>",
        "|: C4 Eighth [ :| 2 with {E3 Eighth [}, D4 Eighth ] with {E3 Eighth ]}")]
    // Each voice is still checked as a whole
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1~ f } >>",
        "1:52: this ~ ties E3 to F3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 \glissando r } >>",
        @"1:53: this \glissando slides to a rest: a note must follow")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1( f } >>",
        "1:52: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 f\! } >>",
        @"1:54: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    // Only at its real start and end nothing goes into it or out of it
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d'( } \\ { e1 f } >> d)",
        "1:42: a ( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d'~ } \\ { e1 f } >> d'",
        "1:42: a ~ cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1( } } \\ { e1 } >> << { d') } \\ { f1 } >>",
        "1:37: a ( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"c1( << { \repeat volta 2 { c'1 } d') } \\ { e1 f } >>",
        "1:46: a ) cannot go into or out of the voices of a << >>")]
    public void SlursAndTiesGoOnOverARepeatSignInEveryVoice(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Tuplets and grace notes
    [TestCase(
        @"<< { \tuplet 3/2 { c'8 d' e' } } \\ { e8 f } >> r2.",
        "C4 Eighth/3 with {E3 Eighth, F3 Eighth}, D4 Eighth/3, E4 Eighth/3!, - Half.")]
    [TestCase(
        @"<< { c'4 } \\ { \grace { d16 e } \tuplet 3/2 { e8( f) r } } >> r2.",
        "C4 Quarter with {{D3 Sixteenth, E3 Sixteenth} E3 Eighth/3(, F3 Eighth/3), - Eighth/3!},"
            + " - Half.")]
    [TestCase(
        @"<< { \grace d'8 c'4 } \\ { \appoggiatura f8 e4 } >> r2.",
        "{D4 Eighth} C4 Quarter with {{( F3 Eighth} E3 Quarter}, - Half.")]
    [TestCase(
        @"<< { c'4 } \\ { \tuplet 3/2 { e8 f } } >>",
        @"1:27: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    // They belong to a note of the same voice
    [TestCase(
        @"<< { c'4 \grace d'8 } \\ { e4 } >> c'",
        @"1:20: a note or chord must be right after this \grace: write a \clef, for example,"
            + @" before it, and all its notes in one { }")]
    [TestCase(
        @"<< { c'4 } \\ { e4 \grace f8 } >> e",
        @"1:30: a note or chord must be right after this \grace: write a \clef, for example,"
            + @" before it, and all its notes in one { }")]
    public void TupletsAndGraceNotesInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Fermatas, ornaments, bow strokes and fingers
    [TestCase(
        @"<< { c'4\fermata\trill } \\ { e4\downbow-1 } >> r2.",
        "C4 Quarter fermata Trill with {E3 Quarter Down bow finger 1}, - Half.")]
    [TestCase(
        @"<< { <c'-1 e'>4_\turn } \\ { e4^\fermata } >> r2.",
        "<C4 E4> Quarter finger 1 for note 0 Turn (below) with {E3 Quarter fermata (above)},"
            + " - Half.")]
    [TestCase(
        @"<< { c'4\fermata\fermata } \\ { e4 } >> r2.",
        @"1:27: a note has at most one fermata, and this one has \fermata already")]
    [TestCase(
        @"<< { \grace c'8\trill c'4 } \\ { e4 } >> r2.",
        @"1:26: a grace note cannot have a \trill, only a ( or beams like d16[ e]")]
    public void FermatasOrnamentsBowStrokesAndFingersInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words, tremolos and arpeggios
    [TestCase(
        @"<< { c'4^""dolce"" } \\ { e4_""arco"" } >> r2.",
        "C4 Quarter over 'dolce' with {E3 Quarter under 'arco'}, - Half.")]
    [TestCase(
        @"<< { c'4:16 } \\ { e8:32 f } >> r2.",
        "C4 Quarter by Sixteenth with {E3 Eighth by ThirtySecond, F3 Eighth}, - Half.")]
    [TestCase(
        @"<< { <c' e'>4\arpeggio } \\ { <e g>4\arpeggio } >> r2.",
        "<C4 E4> Quarter arpeggio with {<E3 G3> Quarter arpeggio}, - Half.")]
    public void WordsTremolosAndArpeggiosInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Slides and open ties; a slide ends in the voice that it starts in
    [TestCase(
        @"<< { c'4\glissando d' } \\ { e\laissezVibrer e\repeatTie } >> r2",
        "C4 Quarter slides with {E3 Quarter rings, E3 Quarter tied from nothing}, D4 Quarter,"
            + " - Half")]
    [TestCase(
        @"<< { c'4 d' } \\ { e\glissando f } >> r2",
        "C4 Quarter with {E3 Quarter slides, F3 Quarter}, D4 Quarter, - Half")]
    [TestCase(
        @"<< { c'4 } \\ { e\glissando } >> f",
        @"1:28: this \glissando slides to nothing: a note must follow")]
    [TestCase(
        @"<< { c'4\glissando } \\ { e } >> f",
        @"1:19: a \glissando cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { c'4 d' } \\ { e\glissando r } >> r2",
        @"1:31: this \glissando slides to a rest: a note must follow")]
    public void SlidesAndOpenTiesInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Changes of the clef, which are for both voices and what is after them, and breath marks
    [TestCase(
        @"<< { c'4 \clef alto d' } \\ { e \clef alto f } >> r2",
        "C4 Quarter with {E3 Quarter, F3 Quarter in Alto}, D4 Quarter in Alto, - Half")]
    [TestCase(
        @"<< { c'2 } \\ { \clef alto e4 \clef tenor f \clef bass } >> r2",
        "C4 Half with {E3 Quarter in Alto, F3 Quarter in Tenor}, - Half in Bass")]
    [TestCase(
        @"<< { c'4 \clef alto d' } \\ { e \clef tenor f } >> r2",
        @"1:43: another \clef starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"\clef alto << { c'2 } \\ { \clef tenor e } >> r2",
        @"1:38: another \clef starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'2 \clef alto } \\ { e \clef tenor } >> r2",
        @"1:40: another \clef starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'2 } \\ { e \clef tenor } >>",
        @"1:29: nothing is played after this \clef: a note or rest must follow")]
    [TestCase(
        @"<< { c'4 \breathe d' } \\ { e \breathe f \breathe } >> r2",
        "C4 Quarter breath with {E3 Quarter breath, F3 Quarter breath}, D4 Quarter, - Half")]
    [TestCase(
        @"<< { c'2 } \\ { \breathe e } >> r2",
        @"1:27: a \breathe comes after a note or rest, not at the start")]
    [TestCase(
        @"<< { c'2 } \\ { e \breathe \breathe } >> r2",
        @"1:38: there is a \breathe here already: one is enough")]
    public void ChangesOfTheClefInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Pedals, which either voice may press and the other one lift
    [TestCase(
        @"<< { c'4\sustainOn d' } \\ { e f\sustainOff\unaCorda } >> r2\treCorde",
        "C4 Quarter Sustain down with {E3 Quarter, F3 Quarter Sustain up Soft down}, D4 Quarter,"
            + " - Half Soft up")]
    [TestCase(
        @"c4\sustainOn << { c'2 } \\ { e8 f\sustainOff g4 } >> r\sustainOn",
        "C3 Quarter Sustain down, C4 Half with {E3 Eighth, F3 Eighth Sustain up, G3 Quarter},"
            + " - Quarter Sustain down")]
    [TestCase(
        @"<< { c'4\sustainOn d'\sustainOff } \\ { e f\sustainOn } >> r2\sustainOff",
        "C4 Quarter Sustain down with {E3 Quarter, F3 Quarter Sustain down},"
            + " D4 Quarter Sustain up, - Half Sustain up")]
    [TestCase(
        @"<< { c'4\sustainOff } \\ { e\sustainOn } >> r2.",
        @"1:19: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    [TestCase(
        @"<< { c'4\sustainOn d'\sustainOff e'\sustainOff } \\ { e2. } >> r4",
        @"1:46: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    [TestCase(
        @"<< { c'4 d' } \\ { e\sostenutoOn f\sustainOff } >> r2",
        @"1:45: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    public void PedalsInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Changes of the key, which are for both voices, and of the time, which are for the whole score
    [TestCase(
        @"<< { c'4 \key d \major d' } \\ { e \key d \major f } >> r2",
        "C4 Quarter with {E3 Quarter, F3 Quarter in D major}, D4 Quarter in D major, - Half")]
    [TestCase(
        @"<< { c'2 } \\ { e4 \key d \major f \key a \minor } >> r2",
        "C4 Half with {E3 Quarter, F3 Quarter in D major}, - Half in A minor")]
    [TestCase(
        @"<< { c'4 \key d \major d' } \\ { e \key d \minor f } >> r2",
        @"1:46: another \key starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"\transpose c d { << { c'2 } \\ { \key c \major e } >> } r2",
        "D4 Half with {F#3 Half in D major}, - Half")]
    [TestCase(
        @"<< { c'1 | d'2. } \\ { e1 | \time 3/4 f2. | } >> r2. |",
        "C4 Whole with {E3 Whole, F3 Half. in 3/4}, D4 Half., - Half.")]
    [TestCase(
        @"<< { c'1 } \\ { e1 \time 3/4 } >> r2. |", "C4 Whole with {E3 Whole}, - Half. in 3/4")]
    [TestCase(
        @"<< { c'1 | \time 3/4 d'2. } \\ { e1 | \time 6/8 f2. } >>",
        @"1:49: another \time starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"<< { c'1 } \\ { e1 \time 3/4 } >>",
        @"1:30: nothing is played after this \time: a note or rest must follow")]
    [TestCase(
        @"<< { c'2. } \\ { \time 3/4 e2. } >> | r2. |",
        "C4 Half. with {E3 Half. in 3/4}, - Half.")]
    public void ChangesOfTheKeyInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Octave signs, which are for both voices, and barlines and new systems, which are for all
    // staves
    [TestCase(
        @"<< { c'4 \ottava 1 d' } \\ { e f } >> r2",
        "C4 Quarter with {E3 Quarter, F3 Quarter}, (1) D4 Quarter, - Half")]
    [TestCase(
        @"<< { c'4 \ottava 1 d' } \\ { e \ottava 1 f } >> \ottava 0 r2",
        "C4 Quarter with {E3 Quarter, (1) F3 Quarter}, (1) D4 Quarter, (0) - Half")]
    [TestCase(
        @"<< { c'2 } \\ { e4 \ottava 1 f \ottava 0 } >> r2",
        "C4 Half with {E3 Quarter, (1) F3 Quarter}, (0) - Half")]
    [TestCase(
        @"<< { c'4 \ottava 1 d' } \\ { e \ottava 0 f } >> r2",
        @"1:42: another \ottava starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'2 \ottava 1 } \\ { e2 \ottava -1 } >> r2",
        @"1:40: another \ottava starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"<< { c'2 } \\ { e2 \ottava 1 } >>",
        @"1:30: nothing is played after this \ottava: a note or rest must follow")]
    [TestCase(
        @"<< { c'2 \bar ""||"" } \\ { e4 \bar ""!"" f } >> r2",
        "C4 Half then Double with {E3 Quarter then Dashed, F3 Quarter}, - Half")]
    [TestCase(
        @"r2 << { c'2 } \\ { \bar ""||"" e2 } >>", "- Half then Double, C4 Half with {E3 Half}")]
    [TestCase(
        @"<< { c'2 } \\ { \bar ""||"" e2 } >>",
        @"1:27: a \bar comes after a note or rest, not at the start")]
    [TestCase(
        @"<< { c'4 \bar ""||"" d' } \\ { e4 \bar ""!"" f } >> r2",
        @"1:43: another \bar is at the same time, on line 1: all staves of a score share one")]
    [TestCase(
        @"\repeat volta 2 { << { c'1 } \\ { e1 \bar ""||"" } >> } c1",
        @"1:48: there is a repeat sign here already, in place of this \bar")]
    [TestCase(
        @"<< { c'1 | d' } \\ { e1 | \break f } >>",
        "C4 Whole with {E3 Whole //, F3 Whole}, D4 Whole")]
    [TestCase(
        @"<< { c'1 \break } \\ { e1 \break } >> r1", "C4 Whole // with {E3 Whole //}, - Whole")]
    [TestCase(@"c1 << { d'1 } \\ { \break f } >>", "C3 Whole //, D4 Whole with {F3 Whole}")]
    [TestCase(
        @"<< { c'1 } \\ { e2 \break f } >>",
        @"1:30: a \break must be at the end of a bar: this one comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"<< { c'1 } \\ { \break e1 } >>",
        @"1:27: a \break comes after a bar of music, not at the start")]
    public void OctaveSignsInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Beams set by hand
    [TestCase(
        @"<< { c'8[ d'] } \\ { e8\noBeam f } >> r2.",
        "C4 Eighth [ with {E3 Eighth no beam, F3 Eighth}, D4 Eighth ], - Half.")]
    [TestCase(
        @"<< { c'4 } \\ { \grace { d16[ e] } e8[ f] } >> r2.",
        "C4 Quarter with {{D3 Sixteenth [, E3 Sixteenth ]} E3 Eighth [, F3 Eighth ]}, - Half.")]
    [TestCase(
        @"<< { c'4 } \\ { e8[ f } >> r2.",
        "1:29: this beam never ends: a later note needs a ], like d8[ e]")]
    [TestCase(
        @"<< { c'4 } \\ { e8 f] } >> r2.",
        "1:31: this ] ends no beam: an earlier note needs a [, like d8[ e]")]
    [TestCase(
        @"<< { c'4 } \\ { e8[ f\noBeam] } >> r2.",
        @"1:32: a note under a beam cannot have a \noBeam")]
    // They end in the voice that they start in
    [TestCase(
        @"c'8[ << { d'8] } \\ { e } >> r2.",
        "1:14: a beam cannot go into or out of the voices of a << >>")]
    // The second voice goes by the bars of the staff
    [TestCase(
        @"r2.. << { c'8 d' } \\ { e[ f] } >> r2..",
        "1:36: this beam crosses a barline: it must stay within one 4/4 bar")]
    public void BeamsSetByHandInSeveralVoices(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Each voice has its own slurs, dynamics, hairpins and articulations
    [TestCase(
        @"<< { c'4\p( d') } \\ { e4\f\> f\! } >> r2",
        "C4 Quarter( p with {E3 Quarter f >, F3 Quarter !}, D4 Quarter), - Half")]
    [TestCase(
        @"<< { c'4-. d'^>-- } \\ { e4_( f)-^ } >> r2",
        "C4 Quarter Staccato with {E3 Quarter( (below), F3 Quarter) Marcato},"
            + " D4 Quarter Accent (above) Tenuto, - Half")]
    [TestCase(
        @"<< { c'4 d' } \\ { e4\cresc f\ff } >> r2",
        "C4 Quarter with {E3 Quarter cresc., F3 Quarter ff}, D4 Quarter, - Half")]
    // One that goes on over both of them leaves the second voice free
    [TestCase(
        @"c'4( << { d'4 e' } \\ { e4( f) } >> c')",
        "C4 Quarter(, D4 Quarter with {E3 Quarter(, F3 Quarter)}, E4 Quarter, C4 Quarter)")]
    [TestCase(
        @"c'4\< << { d'4 e' } \\ { e4\p f } >> c'\!",
        "C4 Quarter <, D4 Quarter with {E3 Quarter p, F3 Quarter}, E4 Quarter, C4 Quarter !")]
    // They end in the voice that they start in
    [TestCase(
        @"c'4( << { d'4( e') } \\ { e4 f } >> c')",
        "1:24: this ( starts a slur inside the one from line 1: that one must end with a ) first")]
    [TestCase(
        @"c'4( << { d'4 e') } \\ { e4 f } >> c'",
        "1:27: a ) cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { d'4( e' } \\ { e4 f } >> c'2)",
        "1:19: a ( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { d'4 e' } \\ { e4( f } >> c'2",
        "1:32: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(
        @"<< { d'4\< e' } \\ { e4 f } >> c'2\!",
        @"1:19: a \< cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"<< { d'4 e' } \\ { e4\> f } >> c'2",
        @"1:32: this \> never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f")]
    [TestCase(
        @"c'4\< << { d'4 e'\! } \\ { e4 f } >> c'",
        @"1:28: this \! is under the \< that starts before the voices,"
            + @" on line 1: end that one before them")]
    [TestCase(
        @"c'4\< << { d'4\p e' } \\ { e4 f } >> c'\!",
        @"1:25: this \p is under the \< that starts before the voices,"
            + @" on line 1: end that one before them")]
    public void EachVoiceHasItsOwnSlurs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
