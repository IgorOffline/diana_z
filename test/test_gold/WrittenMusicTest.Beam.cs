using NUnit.Framework;

/// <summary>How music is written: beams by the beat, partial bars and cadenzas</summary>
public partial class WrittenMusicTest
{
    [TestCase("d8 d8 d4 r8 d8 d4", "d8[ d8] d4 r8 d8 d4")]
    [TestCase("<c e>8 d8 <d f>4 r2", "<c e>8[ d8] <d f>4 r2")]
    public void EighthsInOneBeatAreGrouped(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]")]
    [TestCase("4/4", "d4 d8 d8 d8 d8 r8 d8", "d4 d8[ d8] d8[ d8] r8 d8")]
    [TestCase("4/4", "r8 d8 d8 d8 d2", "r8 d8[ d8 d8] d2")]
    [TestCase("2/4", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    public void PlainEighthsShareABeamForHalfABarOf44(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase(@"d2 d4 d8 d8 \partial 4. d8 d8 d8 d1", "d2 d4 d8[ d8] d8[ d8 d8] d1")]
    [TestCase(@"d4 \partial 4 d8 d8 d8 d8 d2", "d4 d8[ d8] d8[ d8] d2")]
    public void PartialBarHasTheBeatsAtTheEndOfAWholeOne(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void NotesBeforeAPartialBarAreOnTheBeatsWhereTheyWere()
    {
        Assert.That(
            Beams("4/4", @"d16 d8 \partial 4 d8 d16 d16 d1"),
            Is.EqualTo("d16[ d8 d8 d16 d16] d1"));
    }

    // A cadenza only has the beams that it asks for, and the beats after it go on where they were
    [TestCase(
        "4/4", @"\cadenzaOn d8 d8 d8[ d8] \cadenzaOff d8 d8 d4 d2", "d8 d8 d8[ d8] d8[ d8] d4 d2")]
    [TestCase("4/4", @"d4 \cadenzaOn d8 \cadenzaOff d8 d8 d2", "d4 d8 d8[ d8] d2")]
    [TestCase("5/4", "d8 d8 d8 d8 d2.", "d8[ d8] d8[ d8] d2.")]
    public void CadenzaOnlyHasTheBeamsThatItAsksFor(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("d8. d16 d16 d16 d8", "d8.[ d16] d16[ d16 d8]")]
    [TestCase("d8 d8 d16 d16 d8 d2", "d8[ d8] d16[ d16 d8] d2")]
    [TestCase("d8 d8 d8 d8 d16 d16 d4.", "d8[ d8 d8 d8] d16[ d16] d4.")]
    public void WhereThereAreSixteenthsTheyGoByTheBeat(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // 6/8 goes a dotted quarter at a time; in 3/4 plain eighths share a beam for all of the bar, or
    // for what is left of it after a beat with sixteenths
    [TestCase("6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("3/4", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8]")]
    [TestCase("3/4", "d8 d8 d8 d8 d16 d16 d8", "d8[ d8 d8 d8] d16[ d16 d8]")]
    [TestCase("3/4", "d8 d16 d16 d8 d8 d8 d8", "d8[ d16 d16] d8[ d8 d8 d8]")]
    [TestCase("3/8", "d8 d8 d8", "d8[ d8 d8]")]
    public void BeatsOf68And34(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("5/8", "d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8]")]
    [TestCase("8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8] d8[ d8]")]
    [TestCase("7/8", "d8 d8 d8 d8 d8 d16 d16 d8", "d8 d8 d8 d8 d8 d16[ d16] d8")]
    [TestCase("4/8", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    [TestCase("2/8", "d8 d8", "d8[ d8]")]
    public void BeatsOfUnequalLength(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // \time 2,2,3 7/8 says itself which notes belong together
    [TestCase("2,2,3 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8] d8[ d8 d8]")]
    [TestCase("3,2,2 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8] d8[ d8]")]
    [TestCase(
        "2,2,3 7/8",
        "d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16",
        "d16[ d16 d16 d16] d16[ d16 d16 d16] d16[ d16 d16 d16 d16 d16]")]
    [TestCase("2,3 5/8", "d8 d8 d8 d8 d8", "d8[ d8] d8[ d8 d8]")]
    [TestCase("2,3,3 8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("2,2,2 6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8] d8[ d8]")]
    [TestCase("3,2 5/4", "d8 d8 d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8] d8[ d8 d8 d8]")]
    [TestCase("1,2,1 4/8", "d8 d8 d8 d8", "d8 d8[ d8] d8")]
    [TestCase("7 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8 d8]")]
    [TestCase("3,2,2 7/8", "d8 d16 d16 d8 d8 d8 d8 d8", "d8[ d16 d16 d8] d8[ d8] d8[ d8]")]
    [TestCase("3,2 5/8", "d8. d16 d8 d8 d8", "d8.[ d16 d8] d8[ d8]")]
    [TestCase("2,3 5/8 \\partial 8", "d8 d8 d8 d8 d8 d8", "d8 d8[ d8] d8[ d8 d8]")]
    public void GroupsOfBeatsHaveTheirOwnBeams(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Very short notes go a quarter at a time in them too
    [TestCase(
        "1,2 3/2",
        "d32 d32 d32 d32 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8",
        "d32[ d32 d32 d32 d8] d8[ d8] d8[ d8 d8 d8 d8 d8 d8 d8]")]
    [TestCase(
        "3,3 6/4",
        "d16 d16 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8",
        "d16[ d16 d8] d8[ d8 d8 d8] d8[ d8 d8 d8 d8 d8]")]
    public void ShortNotesInGroupsOfBeatsGoAQuarterAtATime(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void GroupsOfBeatsChangeInsideTheMusic()
    {
        Assert.That(
            Beams("4/4", @"d1 \time 2,3 5/8 d8 d8 d8 d8 d8 \time 5/8 d8 d8 d8 d8 d8"),
            Is.EqualTo(@"d1 \time 5/8 d8[ d8] d8[ d8 d8] \time 5/8 d8[ d8 d8] d8[ d8]"));
    }

    // A half is a long beat, and sixteenths only stay in it in 2/2 and 3/2
    [TestCase(
        "2/2",
        "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16",
        "d8[ d8 d8 d8] d16[ d16 d16 d16 d16 d16 d16 d16]")]
    [TestCase(
        "4/2",
        "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16 d1",
        "d8[ d8 d8 d8] d16[ d16 d16 d16] d16[ d16 d16 d16] d1")]
    [TestCase(
        "6/4",
        "d8 d8 d8 d8 d8 d8 d16 d16 d16 d16 d8 d8 d4",
        "d8[ d8 d8 d8 d8 d8] d16[ d16 d16 d16] d8[ d8] d4")]
    public void HalfNoteBeats(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase(
        "4/4",
        "d32 d32 d32 d32 d64 d64 d64 d64 d16 d2.",
        "d32[ d32 d32 d32 d64 d64 d64 d64 d16] d2.")]
    [TestCase("2/2", "d8 d8 d8 d128 d128 d64 d32 d16 d2", "d8[ d8] d8[ d128 d128 d64 d32 d16] d2")]
    [TestCase("2/2", "d8 d8 d8 d32 d32 d32 d32 d2", "d8[ d8] d8[ d32 d32 d32 d32] d2")]
    [TestCase("3/2", "d8 d8 d8 d64 d64 d32 d16 d1", "d8[ d8] d8[ d64 d64 d32 d16] d1")]
    [TestCase("9/4", "d8 d8 d8 d32 d32 d16 d4 d1.", "d8[ d8] d8[ d32 d32 d16] d4 d1.")]
    [TestCase("9/4", "d8 d8 d8 d16 d16 d4 d1.", "d8[ d8 d8 d16 d16] d4 d1.")]
    [TestCase("3/8", "d8 d16 d32 d32 d8", "d8[ d16 d32 d32 d8]")]
    public void ThirtySecondsAnd64thsGoAQuarterAtATime(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", @"d2 \repeat volta 2 { d8 d8 } d8 d8", "d2 |: d8[ d8 :| 2] d8[ d8]")]
    [TestCase("3/4", @"d8 d8 d8 \repeat volta 2 { d8 d8 d8 }", "d8[ d8 d8] |: d8[ d8 d8 :| 2]")]
    public void RepeatSignEndsABeam(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\time 3/4 d8 d8 d2 \time 4/4 d8 d8 d8 d8 d2",
        @"\time 3/4 d8[ d8] d2 \time 4/4 d8[ d8 d8 d8] d2")]
    [TestCase(@"d1 \time 6/8 d8 d8 d8 d8 d8 d8", @"d1 \time 6/8 d8[ d8 d8] d8[ d8 d8]")]
    [TestCase(
        @"\time 2/4 d4 d8 d8 \time 3/4 d8 d8 d2", @"\time 2/4 d4 d8[ d8] \time 3/4 d8[ d8] d2")]
    public void WhereTheTimeChangesSoDoTheBeams(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void DottedEighthGoesOnOverTheStartOfBeat2()
    {
        Assert.That(Beams("2/4", "d8 d8. d16 d8"), Is.EqualTo("d8[ d8. d16 d8]"));
    }

    [TestCase(@"4/4 \partial 4.", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8 d8]")]
    [TestCase(@"6/8 \partial 8", "d8 d8 d8 d8", "d8 d8[ d8 d8]")]
    // Also in one longer than a bar
    [TestCase(@"3/4 \partial 1", "d8 d8 d8 d8 d8 d8 d8 d8 d2.", "d8[ d8] d8[ d8 d8 d8 d8 d8] d2.")]
    public void PickupIsTheEndOfABar(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", @"\tuplet 5/4 { d8 d d d d } d8 d d d", "d8t[ d8t d8t d8t d8T] d8[ d8 d8 d8]")]
    [TestCase(
        "4/4",
        @"\tuplet 7/4 { d16 d d d d d d } d8 d d2",
        "d16t[ d16t d16t d16t d16t d16t d16T] d8[ d8] d2")]
    [TestCase(
        "6/8", @"\tuplet 2/3 { d8 d } \tuplet 4/3 { d8 d d d }", "d8t[ d8T] d8t[ d8t d8t d8T]")]
    public void FiveEighthsInTheTimeOfFourShareABeamForHalfABar(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void TenSixteenthsInTheTimeOfEightFillTwoBeats()
    {
        Assert.That(
            Beams("4/4", @"\tuplet 10/8 { d16 d d d d d d d d d } d2"),
            Is.EqualTo("d16t[ d16t d16t d16t d16t] d16t[ d16t d16t d16t d16T] d2"));
    }

    [TestCase(@"\tuplet 3/2 { d8 d d } d8 d d d r4", "d8t[ d8t d8T] d8[ d8] d8[ d8] r4")]
    [TestCase(@"\tuplet 3/2 { d8 r d } \tuplet 3/2 { d4 d8 }", "d8t r8t d8T d4t d8T")]
    public void ThreeEighthsOfATripletFillABeat(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("3/4", "r4 d16 d8. d8 r8", "r4 d16[ d8.] d8 r8")]
    [TestCase("3/4", "r4 r16 d8. d8 d8", "r4 r16 d8. d8[ d8]")]
    [TestCase("3/8", "r16 d8. d8", "r16 d8. d8")]
    [TestCase("3/8", "d8. d16 d8", "d8.[ d16 d8]")]
    public void DottedEighthOffTheBeatDoesNotGoOnOverTheNextBeat(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // At the end of the music a beam is only there when it would end there anyway
    [TestCase("4/4", "d8 d d", "d8 d8 d8")]
    [TestCase("4/4", "d8 d d d", "d8[ d8 d8 d8]")]
    [TestCase("4/4", "d8. d16", "d8.[ d16]")]
    [TestCase("4/4", "d2 d8 d", "d2 d8 d8")]
    [TestCase("3/4", "d4 d8 d d d", "d4 d8[ d8 d8 d8]")]
    [TestCase("6/8", "d8 d d d d", "d8[ d8 d8] d8 d8")]
    [TestCase("4/4", "d8[ d d]", "d8[ d8 d8]")]
    public void BeamThatIsOpenAtTheEndIsNone(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void GraceNotesDoNotChangeTheBeams()
    {
        Assert.That(Beams("4/4", @"d8 \grace { e16 f } d8 d d d2"), Is.EqualTo("d8[ d8 d8 d8] d2"));
    }

    [TestCase("4/4", "d8[ d] d d d[ d d d]", "d8[ d8] d8[ d8] d8[ d8 d8 d8]")]
    [TestCase("4/4", "d8 d[ d] d d2", "d8 d8[ d8] d8 d2")]
    [TestCase("4/4", "d8 d d[ r d] d d4", "d8[ d8] d8[ r8 d8] d8 d4")]
    [TestCase("3/4", "d8 d d d[ d d]", "d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("4/4", @"d8\noBeam d d d d d\noBeam d d", "d8 d8[ d8 d8] d8 d8 d8[ d8]")]
    [TestCase("4/4", @"\tuplet 3/2 { d16 d d } d8 d2.", "d16t[ d16t d16T d8] d2.")]
    public void BeamsSetByHand(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // A bar of 4/4 has 80640 ticks, and one of 3/4 has 60480; the last bar may be only begun
    [TestCase("d1 d4", "0: 0 to 80640, 1: 80640 to 161280")]
    [TestCase(@"d1 \time 3/4 d1.", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(
        @"d1 \time 3/4 d2. \time 2/4 d2",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 181440")]
    [TestCase(@"\time 3/4 d1.", "0: 0 to 60480, 1: 60480 to 120960")]
    public void BarOf44Has80640Ticks(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    // Whichever staff a change is in, also when it is in both, but not when they do not agree
    [TestCase("d1 d2.", "0: 0 to 80640, 1: 80640 to 141120")]
    [TestCase(@"d1 \time 3/4 d2.", "0: 0 to 80640, 1: 80640 to 141120")]
    public void ChangeOfTheTimeInAnyStaff(string upper, string expected)
    {
        Assert.That(Bars("4/4", upper, @"d1 \time 3/4 d2."), Is.EqualTo(expected));
    }

    [Test]
    public void EndingMayStopInsideABar_Bars()
    {
        Assert.That(
            Bars("4/4", @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d4 d1"),
            Is.EqualTo(
                "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 221760, 3: 221760 to 302400"));
    }

    [Test]
    public void EndingMayStopInsideABar_Bars_2()
    {
        Assert.That(
            Bars(
                "4/4",
                @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d2.",
                @"\repeat volta 2 { d1 } \alternative { { d2. } { \time 3/4 d2. } } d2."),
            Is.EqualTo(
                "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600, 3: 201600 to 262080"));
    }

    [TestCase(@"d1 \partial 1. d1. d1", "0: 0 to 80640, 1: 80640 to 201600, 2: 201600 to 282240")]
    [TestCase(@"d2 \partial 1 d1 d1", "0: 0 to 120960, 1: 120960 to 201600")]
    [TestCase(@"d1 \partial 4 d4 d1", "0: 0 to 80640, 1: 80640 to 100800, 2: 100800 to 181440")]
    [TestCase(
        @"d2. \partial 2 d2 d1 d", "0: 0 to 100800, 1: 100800 to 181440, 2: 181440 to 262080")]
    [TestCase(
        @"d1 \time 3/4 \partial 4 d4 d2.",
        "0: 0 to 80640, 1: 80640 to 100800, 2: 100800 to 161280")]
    [TestCase(@"d2 \partial 4 d4 \time 3/4 d2.", "0: 0 to 60480, 1: 60480 to 120960")]
    [TestCase(
        @"d2 \partial 4 d4 \partial 4 d4 d1",
        "0: 0 to 60480, 1: 60480 to 80640, 2: 80640 to 161280")]
    [TestCase(
        @"d1 \cadenzaOn d4 \cadenzaOff \partial 4 d4 d1",
        "0: 0 to 80640, 1: 80640 to 120960, 2: 120960 to 201600")]
    public void PartialBarEndsAsMuchLaterAsItSays_Bars(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"d2 \partial 4 d4 d1", "d2. d1", "0: 0 to 60480, 1: 60480 to 141120")]
    [TestCase(@"d1 \partial 4 d4", @"d1 \partial 2 d2", "no meter")]
    public void PartialBarEndsAsMuchLaterAsItSays_Bars_2(
        string upper, string lower, string expected)
    {
        Assert.That(Bars("4/4", upper, lower), Is.EqualTo(expected));
    }

    // The time in a cadenza is not counted, so the bar that it interrupts goes on after it
    [TestCase(
        @"d1 \cadenzaOn d4 d \cadenzaOff d1 d",
        "0: 0 to 80640, 1: 80640 to 201600, 2: 201600 to 282240")]
    [TestCase(@"d2 \cadenzaOn d4 \cadenzaOff d2 d1", "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(
        @"\cadenzaOn d4 \cadenzaOff d1 \cadenzaOn d4 \cadenzaOff d1",
        "0: 0 to 100800, 1: 100800 to 201600")]
    [TestCase(
        @"\cadenzaOn d4 \time 3/4 d \cadenzaOff d2. d2.", "0: 0 to 100800, 1: 100800 to 161280")]
    public void TimeInACadenzaIsNotCounted(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        "d1 d4 d1", @"d2 \cadenzaOn d4 \cadenzaOff d2 d1", "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(
        @"d2 \cadenzaOn d4 \cadenzaOff d2 d1",
        @"d2 \cadenzaOn d4 \cadenzaOff d2 d1",
        "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(@"d2 \cadenzaOn d2 \cadenzaOff d", @"d2 \cadenzaOn d4 \cadenzaOff d2.", "no meter")]
    [TestCase(@"d1 \time 2/4 d2", @"d1 \time 3/4 d2.", "no meter")]
    public void CadenzaIsForAllStaves(string upper, string lower, string expected)
    {
        Assert.That(Bars("4/4", upper, lower), Is.EqualTo(expected));
    }

    // One in the second of two voices is for all of them too, also at the start
    [TestCase(
        @"<< { c'1 d'2. } \\ { e1 \time 3/4 f2. } >> d2.",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(
        @"<< { c'1 d'2. } \\ { e1 f2. } \\ { g1 \time 3/4 a2. } >> d2.",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(@"<< { d'2. } \\ { \time 3/4 d2. } >> d2.", "0: 0 to 60480, 1: 60480 to 120960")]
    public void PartialOrCadenzaInTheSecondVoiceIsForAllOfThem(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }
}
