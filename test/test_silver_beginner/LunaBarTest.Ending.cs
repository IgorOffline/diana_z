using NUnit.Framework;

/// <summary>
/// Percent repeats, fines, the endings of repeats, unfolded repeats and words that jump
/// </summary>
public partial class LunaBarTest
{
    // \repeat percent: the first pass is written, and there is a sign for each other one
    [TestCase(
        @"\repeat percent 3 { c2 d | } e1",
        "C3 Half, D3 Half, - Bar_4of4, - Bar_4of4, E3 Whole")]
    [TestCase(@"\time 3/4 \repeat percent 2 { R2. }", "- Bar3_Quarter in 3/4, - Bar_3of3")]
    [TestCase(@"\repeat percent 1 { c1 }", "C3 Whole")]
    [TestCase(
        @"\repeat percent 2 { c1 | d }", "C3 Whole, D3 Whole, - TwoBars_4of8, - TwoBarsEnd_4of8")]
    [TestCase(
        @"\repeat percent 2 { c1. d2 }",
        "C3 Whole., D3 Half, - TwoBars_4of8, - TwoBarsEnd_4of8")]
    [TestCase(@"\partial 4 c4 \repeat percent 2 { d1 }", "C3 Quarter, D3 Whole, - Bar_4of4")]
    // For less than a bar it has slashes, more of them for shorter notes
    [TestCase(@"\repeat percent 2 { c2 }", "C3 Half, - Slashes1_2of2")]
    [TestCase(@"\time 6/8 \repeat percent 2 { c4. }", "C3 Quarter. in 6/8, - Slashes1_1of1")]
    [TestCase(
        @"\repeat percent 3 { c8 r } d4", "C3 Eighth, - Eighth, - Slashes1_1of1, - Slashes1_1of1,"
            + " D3 Quarter")]
    [TestCase(
        @"\repeat percent 2 { c16 d e f }",
        "C3 Sixteenth, D3 Sixteenth, E3 Sixteenth, F3 Sixteenth, - Slashes2_1of1")]
    [TestCase(
        @"\repeat percent 2 { c32 c c c c c c c }",
        "C3 ThirtySecond, C3 ThirtySecond, C3 ThirtySecond, C3 ThirtySecond, C3 ThirtySecond,"
            + " C3 ThirtySecond, C3 ThirtySecond, C3 ThirtySecond, - Slashes3_1of1")]
    [TestCase(
        @"\repeat percent 2 { c4 d8 e }", "C3 Quarter, D3 Eighth, E3 Eighth, - Mixed_2of2")]
    [TestCase(
        @"\repeat percent 2 { \repeat percent 4 { c4 } }",
        "C3 Quarter, - Slashes1_1of1, - Slashes1_1of1, - Slashes1_1of1, - Bar_4of4")]
    [TestCase(
        @"\repeat volta 2 { \repeat percent 2 { c1 } }", "|: C3 Whole, - Bar_4of4 :| 2")]
    [TestCase(
        @"\repeat percent 2 { << { c'1 } \\ { e1 } >> }",
        "C4 Whole with {E3 Whole}, - Bar_4of4")]
    [TestCase(
        @"<< { \repeat percent 2 { c'2 } } \\ { \repeat percent 4 { e4 } } >>",
        "C4 Half with {E3 Quarter, - Slashes1_1of1, - Slashes1_1of1, - Slashes1_1of1},"
            + " - Slashes1_2of2")]
    [TestCase(
        @"c4 \repeat percent 2 { d1 }",
        @"1:14: a \repeat percent repeats one or two whole bars, or a part of a bar, but a pass of"
            + @" this one goes over a barline: use \repeat unfold for it")]
    [TestCase(
        @"\repeat percent 2 { d1 d d }",
        @"1:11: a \repeat percent repeats one or two whole bars, or a part of a bar, but a pass of"
            + @" this one goes over a barline: use \repeat unfold for it")]
    [TestCase(@"\repeat percent 0 { d1 }", "1:27: a repeat needs 1 to 9999 passes, not 0")]
    [TestCase(
        @"\repeat percent 2 { \clef bass }",
        @"1:11: this \repeat percent has nothing to repeat: it needs a note or rest")]
    [TestCase(
        @"\repeat percent 2 { \repeat volta 2 { d1 } }",
        @"1:31: a \repeat percent has no \repeat volta inside it")]
    [TestCase(
        @"\repeat percent 2 { d1 } \alternative { { e1 } { f1 } }",
        @"1:36: a \repeat percent has no \alternative")]
    [TestCase(
        @"\repeat percent 2 { d1 \grace e8 }",
        @"1:11: a \repeat percent cannot end with grace notes: a note or rest must follow them")]
    [TestCase(
        @"\repeat percent 2 { d1 \tempo 4 = 90 }",
        @"1:34: a \tempo at the end of a \repeat percent goes after its }")]
    [TestCase(
        @"\tuplet 3/2 { \repeat percent 3 { c8 } }",
        @"1:25: \repeat percent inside \tuplet is not supported")]
    public void RepeatPercent(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string OnlyForFine =
        @"\volta is only for the end of a \repeat segno, as in"
        + @" \repeat segno 2 { c1 d \volta 2 \fine \volta 1 { e } }";

    // \fine: the music ends there, with a final barline; \section is a double barline, and
    // \sectionLabel has words over where a part starts
    [TestCase(@"c1 d \fine", "C3 Whole, D3 Whole fine then Final")]
    [TestCase(
        @"c1 \section \sectionLabel ""Trio"" d",
        "C3 Whole then Double, D3 Whole from 'Trio'")]
    [TestCase(@"\section c1", @"1:11: a \section comes after a note or rest, not at the start")]
    [TestCase(@"\fine c1", @"1:11: a \fine comes after a note or rest, not at the start")]
    [TestCase(@"c1 \fine d", @"1:14: the music ends at this \fine: nothing can come after it")]
    [TestCase(@"c1 \fine \bar ""||""", "C3 Whole fine then Double")]
    // In the last pass of a \repeat segno the music ends at its \fine; the others go on after it
    [TestCase(
        @"c1 \repeat segno 2 { d1 \volta 2 \fine \volta 1 e }",
        "C3 Whole Segno(1), |: D3 Whole by segno fine jump 'Fine' then Final,"
            + " E3 Whole by segno jump 'D.S. al Fine' :| 2")]
    [TestCase(
        @"\repeat segno 3 { c1 \volta 3 \fine \volta 1,2 { d1 e } }",
        "|: C3 Whole by segno fine jump 'Fine' then Final, D3 Whole,"
            + " E3 Whole by segno jump 'D.C. 2 V. al Fine' :| 3")]
    [TestCase(
        @"\repeat segno 2 { c1 \volta 2 \fine \volta 1 e } f",
        @"1:41: the music ends at this \fine, in the last pass: nothing can come after the"
            + @" \repeat segno that has it")]
    [TestCase(
        @"\repeat segno 3 { c1 \volta 2 \fine \volta 1 e }",
        @"1:32: the \fine is for the last pass: write \volta 3 \fine")]
    [TestCase(
        @"\repeat segno 3 { c1 \volta 3 \fine \volta 1 e }",
        @"1:47: what comes after the \fine is for the other passes: write \volta 1,2 { ... }")]
    [TestCase(@"\repeat segno 2 { c1 \volta 2 \fine }", "1:32: " + OnlyForFine)]
    [TestCase(@"\repeat segno 2 { c1 \volta 1 d \volta 2 \fine }", "1:32: " + OnlyForFine)]
    [TestCase(@"\repeat volta 2 { c1 \volta 2 \fine \volta 1 e }", "1:32: " + OnlyForFine)]
    [TestCase(@"\repeat segno 2 { c1 \volta 2 \fine d }", "1:32: " + OnlyForFine)]
    [TestCase(@"c1 \volta 2 \fine", "1:14: " + OnlyForFine)]
    [TestCase(
        @"\repeat segno 2 { c1 \volta 2 \fine \volta 1 { } }",
        @"1:47: this \volta has nothing to play: it needs a note or rest")]
    [TestCase(
        @"\repeat segno 2 { c1 \fine d }",
        @"1:32: a \fine in a repeat is for its last pass: write it \volta 2 \fine, at the end of"
            + @" a \repeat segno")]
    [TestCase(
        @"\repeat segno 2 { c1 \volta 2 \fine \volta 1 d } \alternative { { e1 } { f1 } }",
        @"1:32: a \repeat segno with a \fine has no \alternative")]
    [TestCase(@"<< { c1 \fine } \\ { e1 } >>", @"1:19: a \fine is for all voices: write it after their >>")]
    public void Fine(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string Misplaced =
        @"an \alternative must be right after a \repeat, or the last thing in its { }";

    // \alternative: another end for some of the passes, 1-2/3 is for the first two of three
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d2 e } { f1 } } g",
        "|: C3 Whole, [1/2 D3 Half, E3 Half ], [2/2 F3 Whole ], G3 Whole")]
    // Inside the braces of the repeat it is the same
    [TestCase(
        @"\repeat volta 2 { c1 \alternative { { d1 } { e } } } f",
        "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], F3 Whole")]
    // The first ending is for all passes that the others leave
    [TestCase(
        @"\repeat volta 4 { c1 } \alternative { { d1 } { e1 } }",
        "|: C3 Whole, [1-3/4 D3 Whole ], [4/4 E3 Whole ]")]
    [TestCase(
        @"\repeat volta 4 { c1 } \alternative { { d1 } { e1 } { f1 } }",
        "|: C3 Whole, [1-2/4 D3 Whole ], [3/4 E3 Whole ], [4/4 F3 Whole ]")]
    // An ending may stop before the end of its bar, and the next one starts a bar all the same
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d2. | } { e1 | } } | f1",
        "|: C3 Whole, [1/2 D3 Half. ], [2/2 E3 Whole ], F3 Whole")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d2. } { e2. | } } f4",
        "1:63: bar check failed: this | comes 3/4 into a 4/4 bar")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { \time 3/4 e2. } } f",
        "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Half. in 3/4 ], F3 Half.")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { \time 3/4 d2. } { e1 } }",
        @"1:51: among the endings only the one of just the last pass can have a \time")]
    [TestCase(
        @"\repeat volta 2 { c2 } \alternative { { d2 } { e2 } }",
        @"1:34: \alternative must come at the start of a bar: this one comes 2/4 into a 4/4 bar")]
    // Written out, each pass has its ending
    [TestCase(
        @"\repeat unfold 3 { c4 } \alternative { { d } { e } }",
        "C3 Quarter, D3 Quarter, C3 Quarter, D3 Quarter, C3 Quarter, E3 Quarter")]
    [TestCase(
        @"\repeat volta 2 { c2 \repeat unfold 2 { d4 } } \alternative { { e1 } { f1 } }",
        "|: C3 Half, D3 Quarter, D3 Quarter, [1/2 E3 Whole ], [2/2 F3 Whole ]")]
    [TestCase(
        @"\repeat volta 2 { c2 \repeat unfold 2 { d4 } \alternative { { e } { f } } }",
        "|: C3 Half, D3 Quarter, E3 Quarter, D3 Quarter, F3 Quarter :| 2")]
    [TestCase(@"c1 \alternative { { d1 } { e1 } }", "1:14: " + Misplaced)]
    [TestCase(@"\repeat volta 2 { c1 } | \alternative { { d1 } { e1 } }", "1:36: " + Misplaced)]
    [TestCase(@"\repeat volta 2 { c1 \alternative { { d1 } { e1 } } f1 }", "1:32: " + Misplaced)]
    [TestCase(
        @"\repeat volta 2 { c1 \alternative { { d1 } { e1 } } } \alternative { { d1 } { e1 } }",
        @"1:65: a \repeat has at most one \alternative")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { d1 e1 }",
        "1:49: mismatched input 'd' expecting {'}', MUSIC_LBRACE, '\\volta', MUSIC_NAME}")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } }",
        @"1:34: \alternative needs two endings or more, like { { d4 } { e4 } }")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 } { f1 } }",
        @"1:34: this \alternative has 3 endings, but the \repeat has only 2 passes")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { } }",
        "1:56: this ending has nothing to play: it needs a note or rest")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { \repeat volta 2 { d1 } } { e1 } }",
        "|: C3 Whole, [1/2 |: D3 Whole ] :| 2, [2/2 E3 Whole ]")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { c1 } \alternative { { d } { e } } } \alternative {"
            + @" { f } { g } }",
        "|: |: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], [1/2 F3 Whole ], [2/2 G3 Whole ]")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d } { e \repeat volta 2 { f } \alternative { {"
            + @" g } { a } } } }",
        "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole, |: F3 Whole, [1/2 G3 Whole ],"
            + " [2/2 A3 Whole ] ]")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { \repeat volta 2 { d } \alternative { { e } {"
            + @" \time 3/4 f2. } } } { g1 } }",
        @"1:96: among the endings only the one of just the last pass can have a \time")]
    [TestCase(
        @"\repeat volta 2 { c1 \tempo 4 = 90 } \alternative { { d1 } { e1 } }",
        @"1:32: a \tempo right before the endings goes into each of them")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 \tempo 4 = 90 } { e1 } }",
        @"1:54: a \tempo at the end of an ending is only for the one of just the last pass")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 \tempo 4 = 90 } } f1",
        "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], F3 Whole at 90 Quarter")]
    // No pass comes after the last ending, so that one may have another tempo
    [TestCase(
        @"\tempo 4 = 90 \repeat volta 2 { c1 } \alternative { { d1 } { \tempo 4 = 60 e1 } }",
        "|: C3 Whole at 90 Quarter, [1/2 D3 Whole ], [2/2 E3 Whole at 60 Quarter ]")]
    [TestCase(
        @"\tempo 4 = 90 \repeat volta 2 { c1 } \alternative { { \tempo 4 = 60 d1 } { e1 } }",
        @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one"
            + @" inside its { }, so that every pass starts with it")]
    public void EndingsOfARepeat(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { \volta 1,2 { d1 } \volta 3 { e1 } }",
        "|: C3 Whole, [1-2/3 D3 Whole ], [3/3 E3 Whole ]")]
    [TestCase(
        @"\repeat volta 5 { c1 \alternative { \volta 1, 2, 3, 5 { d1 } \volta 4 { e1 } } } f1",
        "|: C3 Whole, [1-3,5/5 D3 Whole ], [4/5 E3 Whole ], F3 Whole")]
    // In any order inside a list, and with the later endings in any order
    [TestCase(
        @"\repeat volta 4 { c1 } \alternative { \volta 3,1 { d1 } \volta 4 { e1 } \volta 2 {"
            + " f1 } }",
        "|: C3 Whole, [1,3/4 D3 Whole ], [4/4 E3 Whole ], [2/4 F3 Whole ]")]
    [TestCase(
        @"\repeat unfold 3 { c1 } \alternative { \volta 1,3 { d1 } \volta 2 { e1 } } f1",
        "C3 Whole, D3 Whole, C3 Whole, E3 Whole, C3 Whole, D3 Whole, F3 Whole")]
    [TestCase(
        @"<< { \repeat volta 3 { c'1 } \alternative { \volta 1 { d'1 } \volta 2,3 { e'1 } } } \\ {"
            + " c1 d e } >>",
        "|: C4 Whole with {C3 Whole}, [1/3 D4 Whole ] with {D3 Whole},"
            + " [2-3/3 E4 Whole ] with {E3 Whole}")]
    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { \volta 1 { d1 } \volta 3 { e1 } }",
        @"1:34: pass 2 has no ending: write it after the \volta of one of them")]
    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { \volta 1,2 { d1 } \volta 2,3 { e1 } }",
        "1:74: pass 2 has its ending already: each pass ends in one of them")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { \volta 1 { d1 } \volta 2,3 { e1 } }",
        @"1:74: the \repeat has the passes 1 to 2, but no 3")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { \volta 0 { d1 } \volta 2 { e1 } }",
        @"1:56: the \repeat has the passes 1 to 2, but no 0")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { \volta 2 { d1 } \volta 1 { e1 } }",
        @"1:49: the ending for the first pass comes first, as in \volta 1,3 { ... }")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { \volta 1 { d1 } { e1 } }",
        @"1:65: this ending needs a \volta too, as others have one: \volta 2 { ... }")]
    // The last one goes back too, when it is for more than the last pass
    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { \volta 1 { d1 } \volta 2,3 { \time 3/4 e2. } }",
        @"1:78: among the endings only the one of just the last pass can have a \time")]
    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { \volta 1 { d1 } \volta 2,3 { e1 \bar ""||"" } }",
        @"1:81: there is a repeat sign here already, in place of this \bar")]
    public void EndingsForSeveralPasses(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Repeats of any kind, written out
    [TestCase(
        @"\unfoldRepeats { \repeat volta 2 { c2 } d1 }", "C3 Half, C3 Half, D3 Whole")]
    [TestCase(
        @"\unfoldRepeats \repeat volta 2 { c1 } \alternative { { d1 } { e1 } } f1",
        "C3 Whole, D3 Whole, C3 Whole, E3 Whole, F3 Whole")]
    [TestCase(
        @"\unfoldRepeats { \repeat percent 2 { c4 d } } \repeat percent 2 { c4 d }",
        "C3 Quarter, D3 Quarter, C3 Quarter, D3 Quarter, C3 Quarter, D3 Quarter,"
            + " - Slashes1_2of2")]
    [TestCase(
        @"\unfoldRepeats { \repeat tremolo 2 { c8 e } \repeat tremolo 2 g8 <c e>4 }",
        "C3 Eighth, E3 Eighth, C3 Eighth, E3 Eighth, G3 Eighth, G3 Eighth, <C3 E3> Quarter")]
    [TestCase(
        @"\unfoldRepeats { \repeat volta 2 { c4 \repeat volta 2 { d8 } } c4:16 }",
        "C3 Quarter, D3 Eighth, D3 Eighth, C3 Quarter, D3 Eighth, D3 Eighth,"
            + " C3 Quarter by Sixteenth")]
    [TestCase(
        @"\unfoldRepeats { \repeat segno 3 { c1 } \alternative { { d1 } { e1 } } }",
        "C3 Whole, D3 Whole, C3 Whole, D3 Whole, C3 Whole, E3 Whole")]
    [TestCase(
        @"\unfoldRepeats { \repeat segno 2 { c1 d \volta 2 \fine \volta 1 { e1 } } }",
        "C3 Whole, D3 Whole, E3 Whole, C3 Whole, D3 Whole fine then Final")]
    [TestCase(
        @"\unfoldRepeats { << { \repeat volta 2 { c'2 } } \\ { \repeat volta 2 { e2 } } >> } d1",
        "C4 Half with {E3 Half, E3 Half}, C4 Half, D3 Whole")]
    [TestCase(
        @"\unfoldRepeats \relative { \repeat volta 2 { c'4 g' } }",
        "C4 Quarter, G4 Quarter, C4 Quarter, G4 Quarter")]
    [TestCase(
        @"\unfoldRepeats volta { \repeat volta 2 { c2 } }",
        @"1:26: an \unfoldRepeats is for repeats of every kind: leave out this volta")]
    [TestCase(
        @"\unfoldRepeats { \repeat volta 2 { c1 } } \alternative { { d1 } { e1 } }",
        "1:53: " + Misplaced)]
    [TestCase(
        @"\unfoldRepeats { \repeat tremolo 2 { c8 e } \alternative { { d1 } { e1 } } }",
        @"1:55: a \repeat tremolo has no \alternative")]
    [TestCase(
        @"\unfoldRepeats { \repeat volta 9999 { \repeat volta 9999 { \repeat volta 9999 {"
            + " c1 } } } }",
        "1:49: this music is too long: it may last 20000 whole notes, with repeats")]
    [TestCase(
        @"\repeat unfold 9999 { \repeat unfold 9999 { \repeat unfold 9999 { c1 } } }",
        "1:33: this music is too long: it may last 20000 whole notes, with repeats")]
    public void UnfoldedRepeats(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words under the staff that end at a barline
    [TestCase(@"c1 \jump ""D.S."" d1", "C3 Whole jump 'D.S.', D3 Whole")]
    [TestCase(
        @"c1 \jump ""D.S."" d1 \jump ""Fine"" \break e",
        "C3 Whole jump 'D.S.', D3 Whole // jump 'Fine', E3 Whole")]
    [TestCase(
        @"c2 \jump ""D.S."" \bar ""||"" d", "C3 Half jump 'D.S.' then Double, D3 Half")]
    [TestCase(
        @"<< { c'1 } \\ { e1 \jump ""D.S."" } >> d1",
        "C4 Whole with {E3 Whole jump 'D.S.'}, D3 Whole")]
    [TestCase(@"\repeat volta 2 { c1 \jump ""x"" } d", "|: C3 Whole jump 'x' :| 2, D3 Whole")]
    [TestCase(
        @"\jump ""D.S."" c1", @"1:11: a \jump comes after a bar of music, not at the start")]
    [TestCase(
        @"c4 \jump ""D.S."" d2.",
        @"1:14: a \jump must be at the end of a bar, or at a barline such as \bar ""||"" inside it:"
            + " this one comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"c1 \jump ""a"" \jump ""b"" d1",
        @"1:24: there are other words under this barline already: write all in one \jump")]
    [TestCase(
        @"<< { c'1 \jump ""a"" } \\ { e1 \jump ""b"" } >>",
        @"1:20: there are other words under this barline already: write all in one \jump")]
    [TestCase(
        @"\repeat segno 2 { c1 \jump ""a"" } d1",
        @"1:11: this has a D.C. where it goes back: leave out the \jump there")]
    [TestCase(
        @"c1 \jump """" d1",
        @"1:20: there are no words between these quotes, as in ""Allegro""")]
    public void JumpWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
