using NUnit.Framework;

/// <summary>Barlines, repeat signs and endings, and where a line of music breaks</summary>
[TestFixture]
public class BarlineDrawingTest : DrawingTest
{
    // Repeat signs are in place of barlines: # is a thick line, | a thin one and : the dots
    [Test]
    public void RepeatSignsAreInPlaceOfBarlines()
    {
        Assert.That(
            Draw(new SignReader(), CMajor, "4/4", @"r1 \repeat volta 2 { r1 r1 } r1"),
            Is.EqualTo("#|: | :|# |"));
    }

    // A complete last bar ends with a plain barline unless the music asks for another one, and one
    // that is not complete has none
    [TestCase("r1 r1", "| |")]
    [TestCase(@"r1 r1 \bar ""|.""", "| |#")]
    [TestCase(@"r1 \bar "".."" r1 \bar ""..""", "## ##")]
    [TestCase("r1 r2", "|")]
    public void EndOfTheMusicHasAPlainBarline(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // There is none at the start of the music, and the one at the end is the end of the music too
    [TestCase(@"\repeat volta 2 { r1 } r1", ":|# |")]
    [TestCase(@"r1 \repeat volta 2 { r1 }", "#|: :|#")]
    [TestCase(@"r1 \repeat volta 2 { r1 } \repeat volta 2 { r1 }", "#|: :##: :|#")]
    public void NoRepeatSignAtTheStartOfTheMusic(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"r2 \repeat volta 2 { r2 r2 } r2", "#|: | :|# |")]
    [TestCase(@"r2 \repeat volta 2 { r2 r2 }", "#|: | :|#")]
    public void RepeatSignsMayBeInsideABar(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } r1 }", "#|: #|: :|# :|#")]
    [TestCase(@"r1 \repeat volta 2 { \repeat volta 2 { r1 } r1 } r1", "#|: :|# :|# |")]
    [TestCase(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } } r1", "#|: #|: :|# |")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { r1 } } r1", ":|# |")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
        "| :|# :|# |")]
    [TestCase(
        @"\repeat volta 2 { r1 } \alternative { { r1 \repeat volta 2 { r1 } } { r1 } }",
        "| #|: :|# |")]
    public void RepeatsThatStartOrEndTogetherShareOneSign(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // After a first pass, a \repeat percent has only signs: for one bar, for two, or slashes
    [TestCase(@"\repeat percent 3 { c1 }", "1 whole, 2 percent, 0 double percent, 0 slash")]
    [TestCase(@"\repeat percent 2 { c1 d }", "2 whole, 0 percent, 1 double percent, 0 slash")]
    [TestCase(@"\repeat percent 4 { c8 d }", "2 head, 0 percent, 0 double percent, 3 slash")]
    [TestCase(@"\repeat percent 4 { c16 d e f }", "4 head, 0 percent, 0 double percent, 6 slash")]
    [TestCase(@"\repeat percent 2 { c4 d8 e }", "2 head, 0 percent, 1 double percent, 0 slash")]
    [TestCase(@"\repeat percent 2 { r2 }", "0 percent, 0 double percent, 1 slash, 0 whole rest")]
    [TestCase(@"r1 r \repeat percent 2 { c d }", "1 double percent, 0 percent, 2 F clef")]
    [TestCase(@"r1 \repeat percent 2 { c d }", "1 double percent, 0 percent, 2 F clef")]
    public void PercentRepeatHasSigns(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\repeat percent 2 { c1 }", "c4 c c c c c c c")]
    [TestCase(@"\repeat percent 2 { c1 }", "c1 c4 c c c")]
    public void PercentSignIsInTheMiddleOfItsBar(string upper, string lower)
    {
        Assert.That(
            Draw(new BarRestReader("percent"), CMajor, "4/4", upper, lower),
            Is.EqualTo("in the middle of bar 2"));
    }

    [TestCase(@"\repeat percent 2 { c1 d } e", "on barline 3")]
    [TestCase(@"\repeat percent 2 { c4 d8 e }", "on no barline")]
    public void DoublePercentSignIsOnTheBarline(string notes, string expected)
    {
        Assert.That(
            Draw(new DoublePercentReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They are on the middle line, also in one of several voices
    [TestCase(@"\repeat percent 2 { c1 }", "percent", "percent: 4")]
    [TestCase(@"\repeat percent 2 { c1 d }", "double percent", "double percent: 4")]
    [TestCase(@"\repeat percent 2 { c2 }", "slash", "slash: 4")]
    [TestCase(@"<< { \repeat percent 2 { c2 } } \\ { a,,1 } >>", "slash", "slash: 4")]
    public void PercentSignsAreOnTheMiddleLine(string notes, string sign, string expected)
    {
        Assert.That(
            Draw(new StepReader(sign), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A line has four bars: the start of a repeat is only at the start of a line, and the end only
    // at the end of one
    [TestCase(@"r1 r1 r1 r1 \repeat volta 2 { r1 }", "4 repeat dot, 2 F clef")]
    [TestCase(@"\repeat volta 2 { r1 r1 r1 r1 } r1", "2 repeat dot, 2 F clef")]
    [TestCase(@"\repeat volta 2 { r1 r1 r1 r1 } \repeat volta 2 { r1 }", "6 repeat dot")]
    public void LineHasFourBars_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void LineHasFourBars_RepeatAtANewLine()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("digit 2").Other("repeat dot").Build(),
                CMajor,
                "4/4",
                @"\time 2/4 r2 r2 r2 r2 \repeat volta 2 { r2 }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void EveryStaffHasItsDots()
    {
        Assert.That(
            Count(
                "8 repeat dot",
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { r1 }",
                @"r1 \repeat volta 2 { r1 }"),
            Is.EqualTo("8 repeat dot"));
    }

    [TestCase(@"r1 \bar ""||"" r2 \bar ""||"" r2 r1", "|| || | |")]
    [TestCase(@"r1 \bar ""|."" r2 \bar ""|"" r2 r1 \bar ""||""", "|# | | ||")]
    [TestCase(@"r1 \bar "";"" r1", ": |")]
    [TestCase(@"r2 \bar ""||""", "||")]
    public void BarlinesThatTheMusicAsksForAreInPlaceOfTheUsualOnes(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A line can still end where its barline is not drawn
    [TestCase(@"r1 \once \omit Staff.BarLine r1 r1", "| |")]
    [TestCase(@"\hide Staff.BarLine r1 \repeat volta 2 { r1 } r1", "")]
    [TestCase(@"\omit Staff.BarLine r1 r1 \undo \omit Staff.BarLine r1", "| |")]
    public void BarlinesThatAreLeftOut(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\omit Staff.BarLine r1 r1 r1 r1 r1", "2 F clef, 0 barline")]
    [TestCase(@"\hide Staff.BarLine r1 \break r1", "2 F clef, 0 barline")]
    public void LineEndsWithoutItsBarline(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Repeat signs by hand are drawn as those of a \repeat volta, and join them at the same place
    [TestCase(@"r1 \bar "".|:"" r1 \bar "":|."" r1 \bar "":..:"" r1", "#|: :|# :##: |")]
    [TestCase(@"r1 \bar "".|:"" \repeat volta 2 { r1 \bar "":|."" } r1", "#|: :|# |")]
    [TestCase(@"r1 \repeat volta 2 { r1 \bar "":..:"" } r1", "#|: :##: |")]
    [TestCase(@"r2 \bar "".|:"" r2 r1", "#|: | |")]
    // Without its dots; at the end of a line there is only a plain one
    [TestCase(@"r1 \bar "".|-|"" r2 \bar "".|-|"" r2 r1", "#| #| | |")]
    [TestCase(@"r1 r1 \bar "".|-|""", "| |")]
    [TestCase(@"r1 r1 \bar "".|:-|""", "| |")]
    // \bar "" has no line, also at the end of a bar
    [TestCase(@"r1 \bar """" r1", "|")]
    [TestCase(@"r2 \bar """" r2 r1", "| |")]
    public void RepeatSignsByHandAndNoBarline(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A line may end inside a bar at a barline of its own, where the next one starts without a
    // repeat sign by hand that ends there; \noBreak keeps a line going after its four bars
    [TestCase(@"r1 r2 \bar """" \break r2 r1", "2 F clef")]
    [TestCase(@"r1 r1 r1 r1 \bar "":..:"" r1", "4 repeat dot, 2 F clef")]
    [TestCase(@"r1 \repeat volta 2 { r2 } \break r2 r1", "4 repeat dot, 2 F clef")]
    [TestCase(@"r1 \repeat volta 2 { r2 } r2 r1", "4 repeat dot, 1 F clef")]
    [TestCase(@"r2 \break \repeat volta 2 { r2 r1 }", "4 repeat dot, 2 F clef")]
    [TestCase(@"r1 r1 r1 r1 r1 r1", "2 F clef")]
    [TestCase(@"r1 r1 r1 r1 r1", "2 F clef")]
    [TestCase(@"r1 r1 r1 r1 \noBreak r1", "1 F clef")]
    [TestCase(@"\repeat unfold 7 { r1 \noBreak } r1", "1 F clef")]
    public void LinesEndAtTheBarlinesThatTheMusicAllows(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two lines on both, and then only those of the lower one
    [Test]
    public void FirstOfTwoStavesEndsThere()
    {
        Assert.That(
            Count("7 barline", CMajor, "4/4", @"r2 \bar ""||""", "r1 r1"),
            Is.EqualTo("7 barline"));
    }

    // Five dashes on one staff, four dots or one tick; with a plain barline at the end
    [TestCase(@"r1 \bar ""!"" r1", "6 barline")]
    [TestCase(@"r1 \bar "";"" r1", "4 repeat dot, 1 barline")]
    [TestCase(@"r1 \bar ""'"" r1", "2 barline")]
    public void FiveDashesOnOneStaff_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FiveDashesOnOneStaff_CountInTwoStaves()
    {
        Assert.That(
            Count("8 repeat dot", CMajor, "4/4", @"r1 \bar "";"" r1", "r1 r1"),
            Is.EqualTo("8 repeat dot"));
    }

    // At the end of a line it is there and not at the start of the next one
    [Test]
    public void BarlineAtTheEndOfALineIsOnlyThere()
    {
        Assert.That(
            Count("6 barline, 2 F clef", CMajor, "4/4", @"r1 r1 r1 r1 \bar ""||"" r1"),
            Is.EqualTo("6 barline, 2 F clef"));
    }

    // A beam stops there, in every staff, but not one set by hand
    [TestCase("d8 d d d r2", "1 beam")]
    [TestCase(@"d8 d \bar ""||"" d d r2", "2 beam")]
    [TestCase(@"d8[ d \bar ""||"" d d] r2", "1 beam")]
    public void BeamStopsAtABarlineOfTheMusic_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BeamStopsAtABarlineOfTheMusic_CountInTwoStaves()
    {
        Assert.That(
            Count("2 beam", CMajor, "4/4", "d8 d d d r2", @"r4 \bar ""!"" r4 r2"),
            Is.EqualTo("2 beam"));
    }

    [Test]
    public void AccidentalsHoldUntilTheEndOfTheBar_Count()
    {
        Assert.That(
            Count("1 sharp", CMajor, "4/4", @"fis2 \bar ""||"" fis2"),
            Is.EqualTo("1 sharp"));
    }

    [Test]
    public void AccidentalsHoldUntilTheEndOfTheBar_ClefAndOwnBarline()
    {
        Assert.That(
            Draw(
                new BarlineReader("small G clef"),
                CMajor,
                "4/4",
                @"r2 \bar ""||"" \clef treble r2"),
            Is.EqualTo("barlines after it: 3"));
    }

    // A \repeat segno has plain barlines, no brackets over its endings, a segno where it starts and
    // a coda before each ending; the first coda is one sign, and the second two
    [Test]
    public void RepeatSegnoHasPlainBarlines()
    {
        Assert.That(
            Draw(new SignReader(), CMajor, "4/4", @"r1 \repeat segno 2 { r1 r1 } r1"),
            Is.EqualTo("| | | |"));
    }

    [Test]
    public void RepeatSegnoHasNoBrackets()
    {
        Assert.That(
            Draw(
                new EndingReader(),
                CMajor,
                "4/4",
                @"r1 \repeat segno 2 { r1 } \alternative { { r1 } { r1 } } r1"),
            Is.EqualTo(""));
    }

    [Test]
    public void RepeatSegnoHasASegnoAndCodas()
    {
        Assert.That(
            Draw(
                new CountReader("1 segno, 3 coda, 1 letter D, 1 letter S"),
                CMajor,
                "4/4",
                @"r1 \repeat segno 2 { r1 } \alternative { { r1 } { r1 } } r1"),
            Is.EqualTo("1 segno, 3 coda, 1 letter D, 1 letter S"));
    }

    // Its D.S. is under the staff, and under a low note before it
    [TestCase(@"r1 \repeat segno 2 { r1 } r1")]
    [TestCase(@"r1 \repeat segno 2 { c,1 } r1")]
    public void RepeatSegnoHasItsDSUnderTheStaff(string notes)
    {
        Assert.That(
            Draw(new UnderReader("letter S"), CMajor, "4/4", notes), Is.EqualTo("under all"));
    }

    // \section is a double barline, and \fine a final one; in a \repeat segno the Fine is under
    // the staff, and so is the D.C. al Fine at its end
    [Test]
    public void SectionAndFineHaveTheirBarlines()
    {
        Assert.That(
            Draw(new SignReader(), CMajor, "4/4", @"r1 \section r1 \fine"),
            Is.EqualTo("|| |#"));
    }

    // The music ends at the Fine, which keeps its final barline after a \section, and not at the
    // plain barline at the end
    [Test]
    public void FineEndsTheMusic()
    {
        Assert.That(
            Draw(
                new SignReader(),
                CMajor,
                "4/4",
                @"\repeat segno 2 { r1 \volta 2 \fine \volta 1 { \section r1 } }"),
            Is.EqualTo("|# |"));
    }

    [Test]
    public void RepeatSegnoHasItsFine()
    {
        Assert.That(
            Draw(
                new CountReader("1 letter D, 1 letter C, 2 letter F"),
                CMajor,
                "4/4",
                @"\repeat segno 2 { r1 \volta 2 \fine \volta 1 r1 }"),
            Is.EqualTo("1 letter D, 1 letter C, 2 letter F"));
    }

    [TestCase(@"\repeat segno 2 { r1 \volta 2 \fine \volta 1 r1 }")]
    [TestCase(@"\repeat segno 2 { c,1 \volta 2 \fine \volta 1 c,1 }")]
    public void RepeatSegnoHasItsFineUnderTheStaff(string notes)
    {
        Assert.That(
            Draw(new UnderReader("letter F"), CMajor, "4/4", notes), Is.EqualTo("under all"));
    }

    // Endings have brackets with the passes they are for: [ is a hook on either side
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "[1.[ [2.")]
    [TestCase(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } }", "[1.2.[ [3.")]
    [TestCase(@"\repeat volta 4 { r1 } \alternative { { r1 } { r1 } }", "[1.3.[ [4.")]
    [TestCase(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } { r1 } }", "[1.[ [2.[ [3.")]
    [TestCase(@"r1 \repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "[1.[ [2.")]
    // The last one has a hook at its end too when it goes back
    [TestCase(
        @"\repeat volta 4 { r1 } \alternative { \volta 1,3 { r1 } \volta 2,4 { r1 } } r1",
        "[1.3.[ [2.4.[")]
    [TestCase(
        @"\repeat volta 4 { r1 } \alternative { \volta 1,2,4 { r1 } \volta 3 { r1 } } r1",
        "[1.2.4.[ [3.[")]
    public void EndingsHaveBracketsWithThePassesTheyAreFor(string notes, string expected)
    {
        Assert.That(Draw(new EndingReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The last one has a second hook only where a repeat around it goes back
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
        "[1.[ [2.[")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1 }",
        "[1.[ [2.")]
    public void LastEndingHasASecondHookInsideARepeat(string notes, string expected)
    {
        Assert.That(Draw(new EndingReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void EndingsInsideAnEndingAreUnderItsBracket_EndingsInAnEnding()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("small 3").Other("small 2").Build(),
                CMajor,
                "4/4",
                @"\repeat volta 4 { r1 } \alternative { { \repeat volta 2 { r1 } \alternative {"
                    + @" { r1 } { r1 } } } { r1 } }"),
            Is.EqualTo("over"));
    }

    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "| :|# | |")]
    [TestCase(
        @"\repeat volta 3 { r1 } \alternative { \volta 1 { r1 } \volta 2,3 { r1 } } r1",
        "| :|# :|# |")]
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "| :|# |")]
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r2. } { r2. } } r4 r1", "| :|# | |")]
    public void EndingsInsideAnEndingAreUnderItsBracket_Sign(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OnlyTheFirstLineOfAnEndingHasItsNumber()
    {
        Assert.That(
            Count(
                "3 hook, 1 small 1, 1 small 2, 2 F clef",
                CMajor,
                "4/4",
                @"r1 r1 \repeat volta 2 { r1 } \alternative { { r1 r1 } { r1 } }"),
            Is.EqualTo("3 hook, 1 small 1, 1 small 2, 2 F clef"));
    }

    [Test]
    public void OneSetOfBracketsIsEnoughForAllStaves_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "3 hook, 1 small 1, 1 small 2",
                CMajor,
                "4/4",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }"),
            Is.EqualTo("3 hook, 1 small 1, 1 small 2"));
    }

    [Test]
    public void OneSetOfBracketsIsEnoughForAllStaves_TempoOverAnEnding()
    {
        Assert.That(
            Draw(
                new OverReader("tempo quarter"),
                CMajor,
                "4/4",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { \tempo 4 = 90 r1 } }"),
            Is.EqualTo("over all"));
    }

    // The clef is before the sign, and the key and time after it
    [Test]
    public void ClefIsBeforeARepeatSign_ClefAndRepeat()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("small G clef").Other("repeat dot").Build(),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \clef treble r1 }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void ClefIsBeforeARepeatSign_RepeatAndKey()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("repeat dot").Other("sharp").Build(),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \key g \major r1 }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void ClefIsBeforeARepeatSign_RepeatAndTime()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("repeat dot").Other("digit 2").Build(),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \time 2/4 r2 }"),
            Is.EqualTo("farther left"));
    }

    // One inside a bar does not make the accidentals of that bar new
    [Test]
    public void RepeatSignInsideABarKeepsTheAccidentals()
    {
        Assert.That(
            Count("1 sharp", CMajor, "4/4", @"fis2 \repeat volta 2 { fis2 }"),
            Is.EqualTo("1 sharp"));
    }

    [Test]
    public void BeamThatTheTimeSignatureMakesEndsThere()
    {
        Assert.That(Count("1 beam", CMajor, "4/4", "d8 d s d s2"), Is.EqualTo("1 beam"));
    }

    // Each line starts with a clef: \break makes one shorter, and the next one has up to four bars
    [TestCase(@"r1 \break r1 r1 r1 r1", "2 F clef")]
    [TestCase(@"r1 \break r1 r1 r1 r1 r1", "3 F clef")]
    [TestCase(@"r1 \break r1 r1 \break r1", "3 F clef")]
    [TestCase(@"r1 r1 r1 r1 \break r1", "2 F clef")]
    public void BreakMakesALineShorter(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BreakAtTheEndOfTheMusicChangesNothing()
    {
        Assert.That(Count("1 F clef", CMajor, "4/4", @"r1 r1 \break"), Is.EqualTo("1 F clef"));
    }

    // The upper one has ended before the second line
    [TestCase(@"r1 \break", "r1 r1", "3 F clef")]
    [TestCase(@"r1 \break r1", "r2 d1 r2", "4 F clef")]
    public void BreakIsForAllStaves(string upper, string lower, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

    // A partial bar ends early, where accidentals end too, and notes are cut as in a pickup
    [TestCase(@"r1 \partial 4 r4 r1 r1", "4 barline")]
    [TestCase(@"r2 \partial 4 fis4 fis1", "2 sharp")]
    [TestCase(@"r1 \partial 2. d2. r1", "1 half stem down, 0 tie")]
    [TestCase(@"r1 \partial 1. d1. r1", "1 whole, 1 dot, 0 tie, 3 barline")]
    public void PartialBarEndsEarly_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void PartialBarEndsEarly_CountInTwoStaves()
    {
        Assert.That(
            Count("0 tie, 7 barline", CMajor, "4/4", @"r1 \partial 4 r4 r1", "r1 d1 r4"),
            Is.EqualTo("0 tie, 7 barline"));
    }

    [TestCase(@"\cadenzaOn r1 r1 \cadenzaOff r1 r1", "2 barline")]
    [TestCase(@"\cadenzaOn r1 \bar ""|"" r1 \cadenzaOff r1 r1", "3 barline")]
    [TestCase(@"\cadenzaOn d8 d d[ d] \cadenzaOff r1", "1 beam")]
    public void CadenzaIsInNoBarsAndHasNoBeams(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // An accidental holds until its end, also after a barline of its own and in the next line
    [TestCase(@"\cadenzaOn fis4 fis \bar ""|"" fis \cadenzaOff f1", "1 sharp, 1 natural")]
    [TestCase(@"\cadenzaOn fis4 \bar ""|"" \break fis \cadenzaOff r1", "1 sharp, 2 F clef")]
    public void AccidentalHoldsUntilTheEndOfACadenza(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A long one goes on in the next line, after four of its barlines or where the music asks
    [TestCase(@"\cadenzaOn r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1", "2 F clef")]
    [TestCase(@"\cadenzaOn r1 r1 \break r1 r1", "2 F clef, 1 barline")]
    [TestCase(@"\cadenzaOn r1 \cadenzaOff \break r1", "2 F clef")]
    public void LongCadenzaGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void LineBreakCutsABeamOfAnotherStaff()
    {
        Assert.That(
            Count(
                "4 F clef, 2 beam",
                CMajor,
                "4/4",
                @"\cadenzaOn r8 \break r8 \cadenzaOff r1",
                "d8[ d] r1"),
            Is.EqualTo("4 F clef, 2 beam"));
    }
}
