using NUnit.Framework;

/// <summary>Clefs with a number, and where a clef or a time signature changes</summary>
public partial class SignatureDrawingTest
{
    [TestCase(
        @"\clef ""treble_8"" r2 \clef ""treble^15"" r2",
        "1 G clef, 1 clef 8, 1 small G clef, 1 clef 15")]
    [TestCase(@"\clef treble r2 \clef ""treble_8"" r", "1 small G clef, 1 clef 8")]
    [TestCase(@"\clef ""treble_8"" r2 \clef ""G_8"" r", "0 small G clef, 1 clef 8")]
    public void ClefsWithANumber_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two clefs of a G are an octave lower, and so is one with a C over it
    [TestCase(
        @"\clef ""GG"" c'4 \clef ""tenorG"" c' \clef ""treble_(8)"" c' \clef ""treble^[8]"" c'''")]
    public void ClefsThatAreAnOctaveLower(string notes)
    {
        Assert.That(
            Draw(new StepReader("quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo("quarter stem down: 5 5 5 5"));
    }

    [Test]
    public void ClefsWithANumber_8UnderAClef()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("clef 8")
                .Other("G clef")
                .Build(), CMajor, "4/4", @"\clef ""treble_8"" r1"),
            Is.EqualTo("under"));
    }

    [Test]
    public void ClefsWithANumber_15OverAClef()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("clef 15")
                .Other("C clef")
                .Build(), CMajor, "4/4", @"\clef ""alto^15"" r1"),
            Is.EqualTo("over"));
    }

    [Test]
    public void NextLineKeepsAwayFromTheNumberOfAClef()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("clef 8").Other("letter A").Build(),
                CMajor,
                "4/4",
                @"\clef ""alto_8"" r1 \break \clef alto \mark \default r1"),
            Is.EqualTo("over"));
    }

    [TestCase("4/4", @"r2 \clef bass r2", "1 F clef, 0 small F clef")]
    [TestCase("4/4", @"\clef treble r1", "1 G clef, 0 F clef, 0 small G clef")]
    [TestCase(@"4/4 \partial 4", @"\clef treble r4 r1", "1 G clef, 0 small G clef")]
    public void SameClefAgainIsNotDrawn(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void NewClefIsInFrontOfABarline_ClefAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("small G clef"), CMajor, "4/4", @"r1 \clef treble r1"),
            Is.EqualTo("barlines after it: 3"));
    }

    [Test]
    public void NewClefIsInFrontOfABarline_KeyAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("sharp"), CMajor, "4/4", @"r1 \clef treble \key g \major r1"),
            Is.EqualTo("barlines after it: 2"));
    }

    [Test]
    public void NewClefIsInFrontOfABarline_KeyInANewClef()
    {
        Assert.That(
            Draw(new StepReader("sharp"), CMajor, "4/4", @"r1 \key d \major \clef treble r1"),
            Is.EqualTo("sharp: 8 5"));
    }

    // At a line break it is at the end of the line, and full-sized at the start of the next one
    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_Count()
    {
        Assert.That(
            Count(
                "1 F clef, 1 small G clef, 1 G clef",
                CMajor,
                "4/4",
                @"r1 r1 r1 r1 \clef treble r1"),
            Is.EqualTo("1 F clef, 1 small G clef, 1 G clef"));
    }

    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "3 F clef, 1 small G clef, 1 G clef",
                CMajor,
                "4/4",
                @"r1 r1 r1 r1 \clef treble r1",
                "r1 r1 r1 r1"),
            Is.EqualTo("3 F clef, 1 small G clef, 1 G clef"));
    }

    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_ColumnsAfterAChangeOfClef()
    {
        Assert.That(
            Draw(new ColumnReader(), CMajor, "4/4", @"r2 \clef tenor a2", "d4 r d4 r"),
            Is.EqualTo("1 and 2 notes, first together: False, second: True"));
    }

    [TestCase(@"cis4 \clef tenor cis cis r", "2 sharp")]
    [TestCase(@"cis4 \clef tenor d c c", "1 sharp, 1 natural")]
    [TestCase(@"cisis4 \clef tenor cis r2", "1 double sharp, 1 sharp, 0 natural sharp")]
    [TestCase(@"cis2~ \clef tenor cis4 cis", "2 sharp")]
    public void AccidentalBeforeANewClefNoLongerHoldsForSure(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(DMajor, @"cis4 \clef tenor cis cis r", "2 sharp, 0 natural")]
    [TestCase(DMajor, @"c4 cis \clef tenor cis cis", "3 sharp, 1 natural")]
    [TestCase(CMajor, @"cis4 \clef bass cis cis r", "1 sharp")]
    public void NewClefNeedsNoAccidentalForWhatTheKeySays(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // A beam goes on over it, and the stems are right for where the notes are
    // In several voices too only a beam that the music asks for goes on over a repeat sign
    [TestCase(
        @"<< { \repeat volta 2 { d'8 } d' d' d' r2 } \\ { d8 d d d r2 } >>",
        "2 beam, 1 eighth stem up, 1 eighth stem down")]
    [TestCase(
        @"<< { \repeat volta 2 { d'8[ } d'] r4 r2 } \\ { d8[ d] r4 r2 } >>",
        "2 beam, 0 eighth stem down")]
    [TestCase(@"<< { \repeat volta 2 { d'1 } d' } \\ { cis1~ cis } >>", "1 sharp")]
    [TestCase(@"c'8 c' \clef treble c'' c'' r2", "1 beam, 1 small G clef")]
    public void BeamGoesOnOverANewClef_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BeamGoesOnOverANewClef_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 tie",
                CMajor,
                "4/4",
                @"<< { \repeat volta 2 { d'1~ } d' } \\ { d1~ d } >>",
                @"\repeat volta 2 { d1 } d"),
            Is.EqualTo("2 tie"));
    }

    [Test]
    public void BeamGoesOnOverANewClef_BeamIntoAnotherClef()
    {
        Assert.That(
            DrawInClefs(
                new BeamReader(), new[] { "Treble" }, CMajor, "4/4", @"c'8 \clef bass c' r4 r2"),
            Is.EqualTo("below 2 heads"));
    }

    [Test]
    public void BeamGoesOnOverANewClef_TempoOverAClef()
    {
        Assert.That(
            Draw(
                new OverReader("tempo quarter"),
                CMajor,
                "4/4",
                @"\tempo 4 = 90 r8 \clef treble r8 r4 r2"),
            Is.EqualTo("over all"));
    }

    // Where the time changes, every staff has the new one, whichever staff it is written in
    [Test]
    public void WhereTheTimeChanges_Count()
    {
        Assert.That(
            Count(
                "1 common time, 1 digit 1, 1 digit 2, 1 digit 8",
                CMajor,
                "4/4",
                @"r1 \time 12/8 r1."),
            Is.EqualTo("1 common time, 1 digit 1, 1 digit 2, 1 digit 8"));
    }

    [Test]
    public void WhereTheTimeChanges_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 common time, 2 digit 4, 2 digit 2, 0 digit 1",
                CMajor,
                "4/4",
                "r1 r2",
                @"r1 \time 2/4 r2"),
            Is.EqualTo("2 common time, 2 digit 4, 2 digit 2, 0 digit 1"));
    }

    [TestCase(@"r1 \time 4/4 r1", "2 common time")]
    [TestCase(@"r1 \time 2/2 r1", "1 common time, 1 cut time")]
    public void SameTimeAgainIsDrawnAgain(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\numericTimeSignature r1", "0 common time, 2 digit 4")]
    [TestCase(@"r1 \numericTimeSignature r1", "1 common time, 0 digit 4")]
    [TestCase(@"r2 \numericTimeSignature r2 \time 2/2 r1", "1 common time, 0 cut time, 2 digit 2")]
    public void TimeSignaturesInNumbers_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Only on its own staff, whatever all staves have, up to a \revert
    [TestCase(@"\override Staff.TimeSignature.style = #'numbered r1 r1",
        "1 common time, 2 digit 4, 1 cut time, 2 digit 2")]
    [TestCase(@"\override Staff.TimeSignature.style = #'single-number r1 r1",
        "1 common time, 1 digit 4, 1 cut time, 1 digit 2")]
    [TestCase(@"\override Staff.TimeSignature.style = #'C r1 \numericTimeSignature r1",
        "2 common time, 1 cut time, 2 digit 2")]
    [TestCase(
        @"\override Staff.TimeSignature.style = #'numbered r1 \revert Staff.TimeSignature.style r1",
        "1 common time, 2 digit 4, 2 cut time, 0 digit 2")]
    [TestCase(@"r1 \numericTimeSignature r1", "2 common time, 0 cut time, 4 digit 2")]
    [TestCase(
        @"\numericTimeSignature r1 \defaultTimeSignature r1",
        "0 common time, 4 digit 4, 2 cut time")]
    public void TimeSignaturesInNumbers_CountInTwoStaves(string upper, string expected)
    {
        Assert.That(
            Count(expected, CMajor, "4/4", upper, @"r1 \time 2/2 r1"),
            Is.EqualTo(expected));
    }

    [Test]
    public void LowerStaffDecidesAboutTheNumbers()
    {
        Assert.That(
            Count(
                "0 common time",
                CMajor,
                "4/4",
                @"\defaultTimeSignature r1",
                @"\numericTimeSignature r1"),
            Is.EqualTo("0 common time"));
    }

    [TestCase(
        @"r1 \break \numericTimeSignature \time 2/2 r1", "1 common time, 0 cut time, 4 digit 2")]
    [TestCase(@"\time 2/4 r2", "1 digit 2, 1 digit 4")]
    public void TimeSignaturesInNumbersAtTheEndOfALine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The bars are as long as it says, so the note across the barline is cut there
    [Test]
    public void BarsAreAsLongAsTheNewTimeSays_Count()
    {
        Assert.That(
            Count("1 tie, 4 barline", CMajor, "4/4", @"r1 \time 2/4 r4 d2 r4"),
            Is.EqualTo("1 tie, 4 barline"));
    }

    [Test]
    public void BarsAreAsLongAsTheNewTimeSays_CountInTwoStaves()
    {
        Assert.That(
            Count("1 tie, 9 barline", CMajor, "4/4", "r1 r4 d2 r4", @"r1 \time 2/4 r1"),
            Is.EqualTo("1 tie, 9 barline"));
    }

    [Test]
    public void NewTimeIsAfterTheBarlineAndTheNewKey_TimeAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("digit 2"), CMajor, "4/4", @"r1 \time 2/4 r2"),
            Is.EqualTo("barlines after it: 2"));
    }

    [Test]
    public void NewTimeIsAfterTheBarlineAndTheNewKey_TimeAndKey()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("sharp").Other("digit 2").Build(),
                CMajor,
                "4/4",
                @"r1 \time 2/4 \key g \major r2"),
            Is.EqualTo("farther left"));
    }

    // At a line break it is at the end of the line and at the start of the next one; a line has
    // four bars, however long they are
    [TestCase(@"r1 r1 r1 \time 2/4 r2", "1 common time, 1 digit 2, 1 digit 4, 1 F clef")]
    [TestCase(@"r1 r1 r1 r1 \time 2/4 r2", "1 common time, 2 digit 2, 2 digit 4, 2 F clef")]
    [TestCase(@"r1 \time 2/4 r2 r2 r2", "1 F clef")]
    [TestCase(@"r1 \time 2/4 r2 r2 r2 r2", "2 F clef")]
    public void NewTimeAtALineBreakIsOnBothLines(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_Count()
    {
        Assert.That(Count("2 sharp", CMajor, "4/4", @"fis1 \time 2/4 fis2"), Is.EqualTo("2 sharp"));
    }

    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_TempoAndNewTime()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("tempo quarter").Other("digit 2").Build(),
                CMajor,
                "4/4",
                @"r1 \time 2/4 \tempo 4 = 90 r2"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_TempoAfterNewTime()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("tempo quarter").Other("quarter stem down").Build(),
                CMajor,
                "4/4",
                @"r1 \time 2/4 r4 \tempo 4 = 90 d4"),
            Is.EqualTo("same place"));
    }

    // Where the clef changes in between, the two stems may differ, and the first one decides
    [Test]
    public void WhereTheClefChangesInBetween_TieFromAStemUp()
    {
        Assert.That(
            DrawInClefs(new TieReader(), new[] { "Treble" }, CMajor, "4/4", @"c'2~ \clef bass c'2"),
            Is.EqualTo("down"));
    }

    [Test]
    public void WhereTheClefChangesInBetween_TieFromAStemDown()
    {
        Assert.That(
            DrawInClefs(new TieReader(), new[] { "Bass" }, CMajor, "4/4", @"c'2~ \clef treble c'2"),
            Is.EqualTo("up"));
    }
}
