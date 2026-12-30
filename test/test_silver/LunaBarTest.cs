using NUnit.Framework;

/// <summary>Bars of another length, barlines, repeats, and where a line or page ends</summary>
[TestFixture]
public class LunaBarTest : LunaTranslatorTest
{
    // \break: a new line of music after a bar
    [TestCase(
        @"c1 \break d | \break e \break | f2 g \break",
        "C3 Whole //, D3 Whole //, E3 Whole //, F3 Half, G3 Half //")]
    [TestCase(
        @"R1*2 \breathe \bar ""||"" \break \break \time 3/4 c2.",
        "- Bar4_Quarter, - Bar4_Quarter // breath then Double, C3 Half. in 3/4")]
    [TestCase(@"\repeat unfold 2 { c1 \break }", "C3 Whole //, C3 Whole //")]
    [TestCase(@"\repeat volta 2 { c1 } \break d", "|: C3 Whole // :| 2, D3 Whole")]
    [TestCase(@"\break c1", @"1:11: a \break comes after a bar of music, not at the start")]
    [TestCase(
        @"c2 \break c",
        @"1:14: a \break must be at the end of a bar, or at a barline such as \bar """" inside it:"
            + " this one comes 2/4 into a 4/4 bar")]
    // Inside a bar where it has a barline of its own, but not inside a tuplet
    [TestCase(@"c2 \bar """" \break c", "C3 Half // then Hidden, C3 Half")]
    [TestCase(@"c2 \break \bar ""|"" c", "C3 Half // then Single, C3 Half")]
    [TestCase(
        @"\tuplet 3/2 { c4 \bar """" \break d e } f2",
        @"1:36: a \break cannot be inside a tuplet")]
    public void Break(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \noBreak at the end of a bar: the line goes on, and \noPageBreak: the page goes on; one with
    // a \break or \pageBreak at the same place gets a clear error
    [TestCase(
        @"c1 \noBreak d \noPageBreak e \noPageBreak \break f",
        "C3 Whole no //, D3 Whole no // page, E3 Whole // no // page, F3 Whole")]
    [TestCase(@"c2 \bar ""||"" \noBreak d", "C3 Half no // then Double, D3 Half")]
    [TestCase(
        @"c2 \noBreak d",
        @"1:14: a \noBreak must be at the end of a bar, or at a barline such as \bar"
            + @" """" inside it: this one comes 2/4 into a 4/4 bar")]
    [TestCase(@"\noBreak c1", @"1:11: a \noBreak comes after a bar of music, not at the start")]
    [TestCase(
        @"c1 \break \noBreak d",
        @"1:21: the line cannot both end and go on here: write \break or \noBreak")]
    [TestCase(
        @"c1 \noPageBreak \pageBreak d",
        @"1:27: the page cannot both end and go on here: write \pageBreak or"
            + @" \noPageBreak")]
    [TestCase(
        @"c8[ d \noBreak e f] g2",
        @"1:17: a \noBreak must be at the end of a bar, or at a barline such as \bar"
            + @" """" inside it: this one comes 1/4 into a 4/4 bar")]
    public void NoBreak(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \pageBreak: the new line is on a new page too, also with a \break next to it
    [TestCase(
        @"c1 \pageBreak d | \pageBreak e \break \pageBreak f \pageBreak \break",
        "C3 Whole // page, D3 Whole // page, E3 Whole // page, F3 Whole // page")]
    [TestCase(
        @"<< { c'1 } \\ { e1 \pageBreak } >> r1", "C4 Whole with {E3 Whole // page}, - Whole")]
    [TestCase(@"\pageBreak c1", @"1:11: a \pageBreak comes after a bar of music, not at the start")]
    [TestCase(
        @"c2 \pageBreak c",
        @"1:14: a \pageBreak must be at the end of a bar, or at a barline such as \bar """" inside"
            + " it: this one comes 2/4 into a 4/4 bar")]
    [TestCase(@"\cadenzaOn c8[ d \pageBreak e]", @"1:28: a \pageBreak cannot be under a beam")]
    [TestCase(
        @"\cadenzaOn \tuplet 3/2 { c8 \pageBreak d e }",
        @"1:39: a \pageBreak cannot be inside a tuplet")]
    [TestCase(@"c1 \pagebreak", @"1:14: '\pagebreak'" + NotInMusic)]
    public void PageBreak(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \partial after the start: the bar that it is in ends so much later, and it may start that bar
    [TestCase(
        @"c1 | \partial 4 d4 | e1 | R1",
        "C3 Whole, D3 Quarter up to Quarter, E3 Whole, - Bar4_Quarter")]
    [TestCase(@"c2 \partial 8. d8. | e1 |", "C3 Half, D3 Eighth. up to Eighth., E3 Whole")]
    // That may also be later than without it
    [TestCase(@"c2. \partial 2 d2 | e1 |", "C3 Half., D3 Half up to Half, E3 Whole")]
    [TestCase(
        @"c1 | \partial 4 \time 3/4 d4 | e2. | \partial 4 f4 \time 2/4 g2 |",
        "C3 Whole, D3 Quarter in 3/4 up to Quarter, E3 Half., F3 Quarter up to Quarter,"
            + " G3 Half in 2/4")]
    [TestCase(
        @"\repeat unfold 2 { \partial 4 c4 | d1 | }",
        "C3 Quarter, D3 Whole, C3 Quarter up to Quarter, D3 Whole")]
    [TestCase(
        @"\repeat volta 2 { \partial 4 c4 | d2. } \partial 4 e4 | f1 |",
        "|: C3 Quarter, D3 Half. :| 2, E3 Quarter up to Quarter, F3 Whole")]
    [TestCase(
        @"c1 | \partial 4 << { c'4 } \\ { e4 } >> | f1",
        "C3 Whole, C4 Quarter up to Quarter with {E3 Quarter}, F3 Whole")]
    [TestCase(
        @"\cadenzaOn c4 \cadenzaOff \partial 4 d4 | e1 |",
        "free: C3 Quarter end, D3 Quarter up to Quarter, E3 Whole")]
    [TestCase(@"c1 \partial 4 d4 e |", "1:30: bar check failed: this | comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"c2 \partial 4 d8 e \break f1",
        "C3 Half, D3 Eighth up to Quarter, E3 Eighth //, F3 Whole")]
    [TestCase(
        @"c2 \partial 4 \time 3/4 d2.",
        @"1:25: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"c1 \partial 4 R1",
        "1:25: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        @"c1 \partial 4 d8 e8[ f]",
        "1:30: this beam crosses a barline: it must stay within one 4/4 bar")]
    [TestCase(
        @"c1 \partial 1 d1", @"1:14: a \partial must be shorter than a bar, which is 4/4 here")]
    [TestCase(
        @"c1 | \partial 2. \time 3/4 d2.",
        @"1:16: a \partial must be shorter than a bar, which is 3/4 here")]
    [TestCase(
        @"c1 \partial 4 \partial 2 d2",
        @"1:25: \partial given twice in one staff, first on line 1")]
    [TestCase(
        @"c1 \partial 4",
        @"1:14: nothing is played after this \partial: a note or rest must follow")]
    [TestCase(
        @"c1 << { \partial 4 c'4 } \\ { d4 } >>",
        @"1:19: a \partial goes before the << of the voices")]
    public void PartialAfterTheStart(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \cadenzaOn to \cadenzaOff: free music, whose time is not counted in the bar around it
    [TestCase(
        @"c1 | \cadenzaOn d4 e f g a \cadenzaOff b1 | c1",
        "C3 Whole, free: D3 Quarter, E3 Quarter, F3 Quarter, G3 Quarter, A3 Quarter end,"
            + " B3 Whole, C3 Whole")]
    [TestCase(
        @"c2 \cadenzaOn d4 \cadenzaOff e2 | R1",
        "C3 Half, free: D3 Quarter end, E3 Half, - Bar4_Quarter")]
    [TestCase(
        @"\partial 4 c4 | \cadenzaOn d4 \cadenzaOff e1 | f",
        "C3 Quarter, free: D3 Quarter end, E3 Whole, F3 Whole")]
    // One may start behind the bar check or before it, and go on until the music ends
    [TestCase(@"c1 \cadenzaOn | d4 e", "C3 Whole, free: D3 Quarter, E3 Quarter")]
    // The time may change in one that starts with its bar, and after it
    [TestCase(
        @"\cadenzaOn c4 \time 3/4 d \cadenzaOff e2. | \cadenzaOn f4 \cadenzaOff \time 2/4 g2 | a",
        "free: C3 Quarter, D3 Quarter in 3/4 end, E3 Half., free: F3 Quarter end,"
            + " G3 Half in 2/4, A3 Half")]
    [TestCase(
        @"\cadenzaOn c8[ d e] \bar ""|"" \break \tuplet 3/2 { f g a } \cadenzaOff \break b1",
        "free: C3 Eighth [, D3 Eighth, E3 Eighth ] // then Single, F3 Eighth/3, G3 Eighth/3,"
            + " A3 Eighth/3! end //, B3 Whole")]
    [TestCase(
        @"\repeat unfold 2 { \cadenzaOn c4 \cadenzaOff }",
        "free: C3 Quarter end, free: C3 Quarter end")]
    [TestCase(
        @"\repeat volta 2 { c1 \cadenzaOn d4 } \cadenzaOff e1",
        "|: C3 Whole, free: D3 Quarter end :| 2, E3 Whole")]
    [TestCase(
        @"\cadenzaOn << { c'4 } \\ { e4 } >> \cadenzaOff",
        "free: C4 Quarter end with {E3 Quarter}")]
    public void Cadenza(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\cadenzaOn c4 | d \cadenzaOff",
        @"1:25: no bar starts in a cadenza or right after it: leave out this |,"
            + @" or write \bar ""|"" for a barline")]
    [TestCase(
        @"\cadenzaOn c4 \cadenzaOff | d1",
        @"1:37: no bar starts in a cadenza or right after it: leave out this |,"
            + @" or write \bar ""|"" for a barline")]
    [TestCase(
        @"\cadenzaOn c4 \cadenzaOff R1",
        "1:37: an R rests for whole bars, and there are none in a cadenza or right after it:"
            + " write r or s here")]
    [TestCase(
        @"\cadenzaOn R1 \cadenzaOff",
        "1:22: an R rests for whole bars, and there are none in a cadenza or right after it:"
            + " write r or s here")]
    [TestCase(
        @"c2 \cadenzaOn d4 \time 3/4 e \cadenzaOff f2",
        @"1:28: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar")]
    [TestCase(@"\cadenzaOn c8[ d \break e] \cadenzaOff", @"1:28: a \break cannot be under a beam")]
    [TestCase(
        @"\cadenzaOn \tuplet 3/2 { c8 \break d e } \cadenzaOff",
        @"1:39: a \break cannot be inside a tuplet")]
    [TestCase(
        @"\cadenzaOff c1", @"1:11: this \cadenzaOff ends nothing: a \cadenzaOn must be before it")]
    [TestCase(
        @"\cadenzaOn c4 \cadenzaOn d \cadenzaOff",
        @"1:25: this \cadenzaOn is inside the cadenza from line 1: that one must end with a"
            + @" \cadenzaOff first")]
    [TestCase(
        @"\cadenzaOn \cadenzaOff c1",
        "1:11: nothing is played in this cadenza: a note or rest must follow")]
    [TestCase(
        @"c1 \cadenzaOn", "1:14: nothing is played in this cadenza: a note or rest must follow")]
    [TestCase(
        @"<< { \cadenzaOn c'1 } \\ { e1 } >>",
        @"1:16: a \cadenzaOn goes before or after the << >> of the voices, not inside")]
    [TestCase(@"\cadenzaon c1", @"1:11: '\cadenzaon'" + NotInMusic)]
    public void NoBarStartsInACadenzaOrRightAfterIt(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \bar: a barline of its own after a note or rest, also inside a bar
    [TestCase(
        @"c1 \bar ""||"" d2 \bar ""!"" e4 \bar "";"" f \bar ""'"" | g2 \bar ""|"" a \bar ""|.""",
        "C3 Whole then Double, D3 Half then Dashed, E3 Quarter then Dotted,"
            + " F3 Quarter then Tick, G3 Half then Single, A3 Half then Final")]
    [TestCase(
        @"R1*2 \bar ""||"" c2 r2 \bar ""||""",
        "- Bar4_Quarter, - Bar4_Quarter then Double, C3 Half, - Half then Double")]
    [TestCase(
        @"\tuplet 3/2 { c8 \bar ""||"" d e }",
        "C3 Eighth/3 then Double, D3 Eighth/3, E3 Eighth/3!")]
    [TestCase(@"\repeat unfold 2 { c1 \bar ""||"" }", "C3 Whole then Double, C3 Whole then Double")]
    // The last ending goes nowhere, so it has no repeat sign
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 \bar ""||"" } }",
        "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ] then Double")]
    [TestCase(@"\bar ""||"" c1", @"1:11: a \bar comes after a note or rest, not at the start")]
    [TestCase(
        @"c1 \bar ""||"" \bar ""|."" d1",
        @"1:24: another \bar is at the same time, on line 1: all staves of a score share one")]
    [TestCase(
        @"c1 \bar ""||"" \repeat volta 2 { d1 }",
        @"1:14: there is a repeat sign here already, in place of this \bar")]
    [TestCase(
        @"\repeat volta 2 { c1 \bar ""||"" }",
        @"1:32: there is a repeat sign here already, in place of this \bar")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 \bar ""||"" } { e1 } }",
        @"1:54: there is a repeat sign here already, in place of this \bar")]
    [TestCase(
        @"c1 \bar "":|:"" d1",
        @"1:19: \bar "":|:"" is not supported: use ""|"", ""||"", ""|."", ""!"" for dashes, "";"""
            + @" for dots, ""'"" for a tick, """" for none, or "".|:"", "":|."" or "":..:"" for"
            + @" repeat signs that are only drawn, as \repeat volta 2 { } plays them")]
    public void Barlines(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \bar "" has no line at all, but a line of music may end there; the repeat signs .|:, :|. and
    // :..: are only drawn, and join those of a \repeat volta at the same place
    [TestCase(
        @"c1 \bar """" d2 \bar """" e | f1 \bar """"",
        "C3 Whole then Hidden, D3 Half then Hidden, E3 Half, F3 Whole then Hidden")]
    [TestCase(
        @"c1 \bar "".|:"" d1 \bar "":|."" e2 \bar "":..:"" f",
        "C3 Whole then RepeatStart, D3 Whole then RepeatEnd, E3 Half then"
            + " RepeatBoth, F3 Half")]
    [TestCase(
        @"c1 \bar "".|:"" \repeat volta 2 { d1 \bar "":|."" } e1",
        "C3 Whole then RepeatStart, |: D3 Whole then RepeatEnd :| 2, E3 Whole")]
    [TestCase(
        @"c1 \repeat volta 2 { d1 \bar "":..:"" } \repeat volta 2 { e1 }",
        "C3 Whole, |: D3 Whole then RepeatBoth :| 2, |: E3 Whole :| 2")]
    [TestCase(@"\bar "".|:"" c1", @"1:11: a \bar comes after a note or rest, not at the start")]
    public void HiddenBarlinesAndRepeatSignsByHand(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \repeat volta: what is in it is written once, between two repeat signs
    [TestCase(
        @"c1 \repeat volta 2 { d2 e | f1 } g",
        "C3 Whole, |: D3 Half, E3 Half, F3 Whole :| 2, G3 Whole")]
    [TestCase(@"\repeat volta 3 { c4\p }", "|: C3 Quarter p :| 3")]
    [TestCase(
        @"\repeat volta 2 { c4 d } \repeat volta 2 { e }",
        "|: C3 Quarter, D3 Quarter :| 2, |: E3 Quarter :| 2")]
    [TestCase(
        @"\repeat unfold 2 { \repeat volta 2 { c4 } }", "|: C3 Quarter :| 2, |: C3 Quarter :| 2")]
    [TestCase(@"\repeat volta 2 { \repeat unfold 2 { c4 } }", "|: C3 Quarter, C3 Quarter :| 2")]
    [TestCase(
        @"\relative c' { b4 \repeat volta 2 { c \key d \major \tempo 4 = 90 d } b }",
        "B3 Quarter, |: C4 Quarter, D4 Quarter at 90 Quarter in D major :| 2, B3 Quarter")]
    [TestCase(@"\repeat volta 2 { \relative { c4 } } r4", "|: C3 Quarter :| 2, - Quarter")]
    // Ties and slurs may go over the signs
    [TestCase(
        @"c4( \repeat volta 2 { d) e~ } e",
        "C3 Quarter(, |: D3 Quarter), E3 Quarter~ :| 2, E3 Quarter")]
    // The tempo before a repeat is also the one of every pass when it does not change in there
    [TestCase(
        @"\tempo 4 = 90 \repeat volta 2 { c4 } \tempo 4 = 60 d",
        "|: C3 Quarter at 90 Quarter :| 2, D3 Quarter at 60 Quarter")]
    [TestCase(
        @"\repeat volta 2 { \tempo 4 = 90 c4 \tempo 4 = 60 d }",
        "|: C3 Quarter at 90 Quarter, D3 Quarter at 60 Quarter :| 2")]
    [TestCase(
        @"\tempo 4 = 90 \repeat volta 2 { c4 \tempo 4 = 60 d }",
        @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one"
            + @" inside its { }, so that every pass starts with it")]
    [TestCase(
        @"\repeat volta 2 { c4 \tempo 4 = 90 } d",
        @"1:32: a \tempo at the end of a \repeat volta goes after its }")]
    [TestCase(@"\repeat volta 1 { c4 }", @"1:25: \repeat volta needs 2 to 9999 passes, not 1")]
    [TestCase(
        @"\repeat volta 2 { c4 \repeat volta 3 { d } }", "|: C3 Quarter, |: D3 Quarter :| 3 :| 2")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { c4 } }", "|: |: C3 Quarter :| 2 :| 2")]
    [TestCase(
        @"\repeat volta 2 { c4 \repeat volta 2 { d \repeat volta 2 { e } } f }",
        "|: C3 Quarter, |: D3 Quarter, |: E3 Quarter :| 2 :| 2, F3 Quarter :| 2")]
    [TestCase(
        @"\repeat volta 200 { \repeat volta 200 { c1 } }",
        "1:7: this music is too long: it may last 20000 whole notes, with repeats")]
    [TestCase(
        @"\repeat volta 2 { c4 \repeat volta 2 { d \tempo 4 = 90 } }",
        @"1:52: a \tempo at the end of a \repeat volta goes after its }")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { d4 } \tempo 4 = 90 }",
        @"1:52: a \tempo at the end of a \repeat volta goes after its }")]
    [TestCase(
        @"\tuplet 3/2 { \repeat volta 2 { c4 } c }",
        @"1:25: \repeat volta inside \tuplet is not supported")]
    [TestCase(
        @"c4 \repeat volta 2 { \key d \major } d",
        @"1:14: this \repeat volta has nothing to repeat: it needs a note or rest")]
    [TestCase(
        @"\repeat volta 2 { c4 } \key d \major",
        @"1:34: nothing is played after this \key: a note or rest must follow")]
    public void RepeatVolta(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \repeat segno: played like \repeat volta, but written with a segno, D.S. and codas; the D.S.
    // is under the staff, so a \textEndMark over it may end there too
    [TestCase(
        @"c1 \repeat segno 2 { d1 e } f",
        "C3 Whole Segno(1), |: D3 Whole by segno, E3 Whole by segno jump 'D.S.' :| 2, F3 Whole")]
    [TestCase(
        @"\repeat segno 2 { c1 d } e",
        "|: C3 Whole by segno, D3 Whole by segno jump 'D.C.' :| 2, E3 Whole")]
    [TestCase(
        @"c1 \repeat segno 3 { d1 } e",
        "C3 Whole Segno(1), |: D3 Whole by segno jump 'D.S. 2 V.' :| 3, E3 Whole")]
    [TestCase(
        @"c1 \repeat segno 2 { d1 } \alternative { { e1 } { f1 } } g",
        "C3 Whole Segno(1), |: D3 Whole by segno Coda(1),"
            + " [1/2 E3 Whole ] by segno Coda(2) jump 'D.S. al Coda', [2/2 F3 Whole ] by segno,"
            + " G3 Whole")]
    // Each ending but the last goes back, the first one of these twice
    [TestCase(
        @"c1 \repeat segno 4 { d1 } \alternative { { e1 } { f1 } { g1 } }",
        "C3 Whole Segno(1), |: D3 Whole by segno Coda(1),"
            + " [1-2/4 E3 Whole ] by segno Coda(2) jump 'D.S. 2 V. e poi la Coda',"
            + " [3/4 F3 Whole ] by segno Coda(3) jump 'D.S. al Coda', [4/4 G3 Whole ] by segno")]
    [TestCase(
        @"\repeat segno 3 { c1 } \alternative { \volta 1,2 { d1 } \volta 3 { e1 } }",
        "|: C3 Whole by segno Coda(1),"
            + " [1-2/3 D3 Whole ] by segno Coda(2) jump 'D.C. 2 V. e poi la Coda',"
            + " [3/3 E3 Whole ] by segno")]
    [TestCase(
        @"\repeat segno 3 { c1 } \alternative { \volta 1 { d1 } \volta 2,3 { e1 } }",
        @"1:49: the endings of a \repeat segno are for one pass each, in order, but the first one"
            + @" may be for more: write \volta 1,2")]
    [TestCase(
        @"c4 \repeat segno 2 { d2. }",
        @"1:22: a \repeat segno starts a bar: this one starts 1/4 into a 4/4 bar")]
    [TestCase(
        @"c1 \repeat segno 2 { d1 \repeat volta 2 { e1 } }",
        @"1:35: a \repeat segno has no \repeat volta inside it")]
    [TestCase(
        @"\repeat volta 2 { c1 \repeat segno 2 { d1 } }",
        @"1:32: a \repeat segno cannot be inside a \repeat volta")]
    [TestCase(
        @"c1 \segnoMark \default \repeat segno 2 { d1 }",
        "C3 Whole Segno(1), |: D3 Whole by segno jump 'D.S.' :| 2")]
    [TestCase(
        @"c1 \repeat segno 2 { d1 \textEndMark ""Fine"" }",
        "C3 Whole Segno(1), |: D3 Whole by segno until 'Fine' jump 'D.S.' :| 2")]
    [TestCase(
        @"c1 \repeat segno 2 { d1 } \textEndMark ""Fine""",
        "C3 Whole Segno(1), |: D3 Whole by segno until 'Fine' jump 'D.S.' :| 2")]
    [TestCase(@"c1 \repeat segno 1 { d1 }", @"1:28: \repeat segno needs 2 to 9999 passes, not 1")]
    [TestCase(
        @"c1 \repeat unfold 2 { \repeat segno 2 { d1 } }",
        "C3 Whole Segno(1), |: D3 Whole by segno Segno(2) jump 'D.S.' :| 2,"
            + " |: D3 Whole by segno jump 'D.S.' :| 2")]
    public void RepeatSegno(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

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
    // Tempos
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

    // Each ending with a list of its passes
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
