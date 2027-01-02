using NUnit.Framework;

/// <summary>Bars of another length, barlines, repeats, and where a line or page ends</summary>
[TestFixture]
public partial class LunaBarTest : LunaTranslatorTest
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
        "C3 Quarter/3 // then Hidden, D3 Quarter/3, E3 Quarter/3!, F3 Half")]
    [TestCase(
        @"\tuplet 3/2 { c4 d \bar ""||"" \jump ""Fine"" e } f2",
        "C3 Quarter/3, D3 Quarter/3 jump 'Fine' then Double, E3 Quarter/3!, F3 Half")]
    // Also at the sign of a repeat, but the last of several endings has none
    [TestCase(
        @"\partial 2 \repeat volta 2 { c2 d1 e2 } \break \repeat volta 2 { f2 g1 a2 }",
        "|: C3 Half, D3 Whole, E3 Half // :| 2, |: F3 Half, G3 Whole, A3 Half :| 2")]
    [TestCase(@"c2 \break \repeat volta 2 { d2 e1 }", "C3 Half //, |: D3 Half, E3 Whole :| 2")]
    [TestCase(
        @"c2 \break \repeat segno 2 { d2 e1 }",
        @"1:14: a \break must be at the end of a bar, or at a barline such as \bar """" inside it:"
            + " this one comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d } { e2 } } \break f",
        @"1:64: a \break must be at the end of a bar, or at a barline such as \bar """" inside it:"
            + " this one comes 2/4 into a 4/4 bar")]
    public void Break(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // That a bar starts here only needs to be true
    [TestCase(@"c1 \set Timing.measurePosition = \musicLength 8*0 d", @"c1 | d")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d } { \set Timing.measurePosition ="
            + @" \musicLength 4*0 e } }",
        @"\repeat volta 2 { c1 } \alternative { { d } { e } }")]
    public void BarStartsAnyway(string music, string expected)
    {
        string[] both = TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { " + expected + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [Test]
    public void BarDoesNotStart()
    {
        Assert.That(
            TranslateMusic(@"c2 \set Timing.measurePosition = \musicLength 8*0 d"),
            Is.EqualTo(
                @"1:14: this \set Timing.measurePosition is only supported where a bar starts anyway:"
                    + @" write \partial 4 before the last quarter of a shorter bar"));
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
    [TestCase(
        @"\cadenzaOn c8[ d \pageBreak e]",
        "free: C3 Eighth [, D3 Eighth // page, E3 Eighth ]")]
    [TestCase(
        @"\cadenzaOn \tuplet 3/2 { c8 \pageBreak d e }",
        "free: C3 Eighth/3 // page, D3 Eighth/3, E3 Eighth/3!")]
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
        "C3 Whole, D3 Eighth up to Quarter, E3 Eighth [, F3 Eighth ]")]
    [TestCase(
        @"c1 | \partial 2. \time 3/4 d2. | e2. |",
        "C3 Whole, D3 Half. in 3/4 up to Half., E3 Half.")]
    [TestCase(@"c1 \partial 1 d1 | e1 |", "C3 Whole, D3 Whole up to Whole, E3 Whole")]
    [TestCase(@"c1 | \partial 1. d1. | e1 |", "C3 Whole, D3 Whole. up to Whole., E3 Whole")]
    [TestCase(@"c2 \partial 1 d1 | e1 |", "C3 Half, D3 Whole up to Whole, E3 Whole")]
    [TestCase(
        @"c2 \partial 1 d2 | e2",
        "1:28: bar check failed: this | comes 4/4 into a bar of 6/4")]
    [TestCase(
        @"c2 \partial 1 d2 \time 3/4 e2.",
        @"1:28: a \time must come at the start of a bar: this one comes 4/4 into a bar of 6/4")]
    [TestCase(
        @"c1 \partial 4 \partial 2 d2",
        @"1:25: \partial given twice in one staff, first on line 1")]
    [TestCase(
        @"c1 \partial 4",
        @"1:14: nothing is played after this \partial: a note or rest must follow")]
    [TestCase(
        @"c1 << { c'4 \partial 4 c'4 } \\ { d2 } >>",
        @"1:23: a note, rest or tuplet of another voice or staff goes on over this \partial: it must"
        + " end there")]
    [TestCase(
        @"c1 << { c'4 \partial 4 c'4 } \\ { d4 d } >> | c1 |",
        "C3 Whole, C4 Quarter with {D3 Quarter}, C4 Quarter up to Quarter with {D3 Quarter},"
            + " C3 Whole")]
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
    [TestCase(
        @"\cadenzaOn c8[ d \break e] \cadenzaOff",
        "free: C3 Eighth [, D3 Eighth //, E3 Eighth ] end")]
    [TestCase(
        @"\cadenzaOn \tuplet 3/2 { c8 \break d e } \cadenzaOff",
        "free: C3 Eighth/3 //, D3 Eighth/3, E3 Eighth/3! end")]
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
        @"1:19: \bar "":|:"" is not supported: use ""|"", ""||"", ""|."", "".."", ""!"" for"
            + @" dashes, "";"" for dots, ""'"" for a tick, """" for none, or "".|:"", "":|."" or "":..:"" for"
            + @" repeat signs that are only drawn, as \repeat volta 2 { } plays them, or"
            + @" "".|-|"" for the lines of one without its dots")]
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
    [TestCase(
        @"c1 \bar "".|:-|"" d1 \bar "".|-|"" e1",
        "C3 Whole then RepeatStart, D3 Whole then ThickThin, E3 Whole")]
    [TestCase(
        @"c2 \bar "".."" d2 e1 \bar "".."" f1",
        "C3 Half then ThickThick, D3 Half, E3 Whole then ThickThick, F3 Whole")]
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
}
