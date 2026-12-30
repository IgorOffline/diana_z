using NUnit.Framework;

/// <summary>Several voices on one staff</summary>
[TestFixture]
public class VoiceDrawingTest : DrawingTest
{
    // Of two voices on one staff the first one has stems up, and the second one stems down, however
    // high the notes are; rests make room for the other voice
    [TestCase(@"<< { f4 g } \\ { c, d, } >> r2", "2 quarter stem up, 2 quarter stem down")]
    [TestCase(@"<< { f8 r r4 } \\ { c,8 r r4 } >> r2", "1 eighth stem up, 1 eighth stem down")]
    public void OfTwoVoicesOnOneStaffTheFirstOneHasStemsUp_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { r4 } \\ { c, } >> r4 r2", "quarter rest: 8 4")]
    [TestCase(@"<< { f4 } \\ { r } >> r4 r2", "quarter rest: 0 4")]
    [TestCase(@"<< { r4 } \\ { r } >> r4 r2", "quarter rest: 8 0 4")]
    // One as high as a note stays there
    [TestCase(@"<< { e4\rest } \\ { c, } >> r4 r2", "quarter rest: 5 4")]
    [TestCase(@"<< { f4 } \\ { d\rest } >> r4 r2", "quarter rest: 4 4")]
    [TestCase(@"<< { d4\rest } \\ { r } >> r4 r2", "quarter rest: 4 0 4")]
    public void OfTwoVoicesOnOneStaffTheFirstOneHasStemsUp_StepQuarterRest(
        string notes, string expected)
    {
        Assert.That(
            Draw(new StepReader("quarter rest"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Also for the notes that started before them and go on, but not for those that come later
    [TestCase(@"<< { d1 } \\ { c,4 r r2 } >>", "quarter rest: -2")]
    [TestCase(@"<< { f1 } \\ { g,4 r r2 } >>", "quarter rest: 0")]
    [TestCase(@"<< { d4 r r2 } \\ { g1 } >>", "quarter rest: 10")]
    [TestCase(@"<< { r4 a a2 } \\ { c,8 g' g2. } >>", "quarter rest: 8")]
    public void RestsMakeRoomForNotesThatGoOn(string notes, string expected)
    {
        Assert.That(
            Draw(new StepReader("quarter rest"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void OfTwoVoicesOnOneStaffTheFirstOneHasStemsUp_BeamsOfTwoVoices()
    {
        Assert.That(
            Draw(new BeamsReader(), CMajor, "4/4", @"<< { b8 a } \\ { d c } >> r4 r2"),
            Is.EqualTo("2 beams, 1 over all heads"));
    }

    [TestCase(@"<< { f8[ f] f[ f] } \\ { d8 d d d } >> r2", "3 beam")]
    [TestCase(
        @"<< { f8 f f f } \\ { d8\noBeam d[ d] d\noBeam } >> r2", "2 beam, 2 eighth stem down")]
    public void StemsSetByHandAreOnlyForTheirOwnVoice_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void StemsSetByHandAreOnlyForTheirOwnVoice_BeamSetByHandInTheSecondVoice()
    {
        Assert.That(
            Draw(new BeamsReader(), CMajor, "4/4", @"<< { f8 f f f } \\ { d8[ r d d] } >> r2"),
            Is.EqualTo("2 beams, 1 over all heads"));
    }

    [Test]
    public void StemsSetByHandAreOnlyForTheirOwnVoice_TiesOfTwoVoices()
    {
        Assert.That(
            Draw(new TieReader(), CMajor, "4/4", @"<< { f2~ f } \\ { c~ c } >>"),
            Is.EqualTo("up, down"));
    }

    // Notes that would touch are side by side, and those that are the same share a head;
    // the first voice makes room when it is the lower one
    [TestCase(@"<< { b4 } \\ { d } >> r r2", "same")]
    [TestCase(@"<< { d4 } \\ { d } >> r r2", "same")]
    [TestCase(@"<< { e4 } \\ { d } >> r r2", "second right")]
    [TestCase(@"<< { d4 } \\ { e } >> r r2", "second left")]
    [TestCase(@"<< { d4 } \\ { b } >> r r2", "second left")]
    public void NotesThatWouldTouchAreSideBySide(string notes, string expected)
    {
        Assert.That(Draw(new BesideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { fis4 } \\ { fis } >> r r2", "1 sharp")]
    [TestCase(@"<< { fis4 } \\ { cis } >> r r2", "2 sharp")]
    [TestCase(@"<< { fis4 f } \\ { c fis } >> r2", "1 sharp, 1 natural")]
    [TestCase(@"<< { fis4 d } \\ { c fis } >> r2", "1 sharp")]
    public void TwoVoicesShareAnAccidentalToo(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { a4. } \\ { d } >> r8 r2", "dot: 9 3")]
    [TestCase(@"<< { g4. } \\ { c } >> r8 r2", "dot: 7 3")]
    public void DotsOfTheSecondVoiceAreUnderItsLines(string notes, string expected)
    {
        Assert.That(Draw(new StepReader("dot"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A dot at a line moves to the space that the music says
    [TestCase(@"\dotsUp a4. r8 \dotsDown a4. r8", "dot: 9 7")]
    [TestCase(@"\voiceTwo a4. r8 \voiceOne a4. r8", "dot: 7 9")]
    [TestCase(@"<< { a4. } \\ { \dotsUp d } >> r8 r2", "dot: 9 5")]
    public void DotsOnTheSideThatTheMusicSays(string notes, string expected)
    {
        Assert.That(Draw(new StepReader("dot"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A voice on its own has everything on its side, up to a \oneVoice
    [TestCase(@"\voiceOne f4 f \voiceTwo c, c", "2 quarter stem up, 2 quarter stem down")]
    [TestCase(@"\voiceThree f4 f \voiceFour c, c", "2 quarter stem up, 2 quarter stem down")]
    [TestCase(@"\voiceOne f4 f \oneVoice f f", "2 quarter stem up, 2 quarter stem down")]
    [TestCase(@"\voiceOne f4 \stemDown f \voiceOne f f", "3 quarter stem up, 1 quarter stem down")]
    public void VoiceOnItsOwn(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void VoiceOnItsOwn_RestIsHigh()
    {
        Assert.That(
            Draw(
                new StepReader("quarter rest"),
                CMajor,
                "4/4",
                @"\voiceOne r4 \voiceTwo r \oneVoice r2"),
            Is.EqualTo("quarter rest: 8 0"));
    }

    // Each \shiftOn moves the notes of its voice aside, and a \shiftOff back
    [TestCase(@"<< { a4 } \\ { c, } \\ { f } >> r4 r2", "0: -4 8, 0.5: 6")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { \shiftOff f } >> r4 r2", "0: -4 6 8")]
    [TestCase(
        @"<< { a4 } \\ { c, } \\ { \shiftOnn f } \\ { \shiftOnn e } >> r4 r2",
        "0: 5, 0.5: -4 8, 1: 6")]
    [TestCase(@"<< { f4 } \\ { \shiftOn e } >> r4 r2", "0: 6, 1: 5")]
    [TestCase(@"<< { f4 } \\ { e } >> r4 r2", "0: 6, 1: 5")]
    [TestCase(@"\shiftOn a4 r r2", "0: 8")]
    public void ShiftedVoices(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Dynamics are under both, and so is a pedal
    [Test]
    public void DynamicsAreUnderBothVoices_PUnderTwoVoices()
    {
        Assert.That(
            Draw(new UnderReader("p"), CMajor, "4/4", @"d4\p << { a4 } \\ { c,, } >> r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void DynamicsAreUnderBothVoices_SlurOverTwoVoices()
    {
        Assert.That(
            Draw(new CountReader("1 slur"), CMajor, "4/4", @"d4( << { a4 b } \\ { c,, d, } >> d)"),
            Is.EqualTo("1 slur"));
    }

    // A bar of two voices is cut, and a whole one can be a rest
    [Test]
    public void BarOfTwoVoicesIsCut_Count()
    {
        Assert.That(
            Count("2 tie", CMajor, "4/4", @"r2 << { a1 } \\ { c } >> r2"),
            Is.EqualTo("2 tie"));
    }

    [Test]
    public void BarOfTwoVoicesIsCut_StepWholeRest()
    {
        Assert.That(
            Draw(new StepReader("whole rest"), CMajor, "4/4", @"<< { a1 } \\ { R1 } >>"),
            Is.EqualTo("whole rest: 0"));
    }

    [Test]
    public void BarOfTwoVoicesIsCut_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "4 quarter stem up, 2 half stem down",
                CMajor,
                "4/4",
                @"<< { a4 a a a } \\ { c2 c } >>",
                "d1"),
            Is.EqualTo("4 quarter stem up, 2 half stem down"));
    }

    // Slurs and articulations are on the side of the stems of their voice, a slur around the
    // others; a staccato is at the stem, so one of three is beside the end of the slur
    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_SlurOfTheFirstVoice()
    {
        Assert.That(
            Draw(
                new SlurReader("quarter stem up"),
                CMajor,
                "4/4",
                @"<< { f4( g a) } \\ { c, d, c, } >> r"),
            Is.EqualTo("above all 3"));
    }

    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_SlurOfTheSecondVoice()
    {
        Assert.That(
            Draw(
                new SlurReader("quarter stem down"),
                CMajor,
                "4/4",
                @"<< { f4 g a } \\ { c,( d, c,) } >> r"),
            Is.EqualTo("below all 3"));
    }

    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_SlursOfTwoVoices()
    {
        Assert.That(
            Draw(new SlurReader(), CMajor, "4/4", @"<< { f4( g) } \\ { c,( d,) } >> r2"),
            Is.EqualTo("above 4 and below 4"));
    }

    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_StaccatosUnderASlur()
    {
        Assert.That(
            Draw(
                new SlurReader("staccato above"),
                CMajor,
                "4/4",
                @"<< { f4-.( g-. a-.) } \\ { c, d, c, } >> r"),
            Is.EqualTo("above all 2"));
    }

    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_StaccatosOverASlur()
    {
        Assert.That(
            Draw(
                new SlurReader("staccato below"),
                CMajor,
                "4/4",
                @"<< { f4 g a } \\ { c,-.( d,-. c,-.) } >> r"),
            Is.EqualTo("below all 2"));
    }

    [TestCase(
        @"<< { f4-> g-. } \\ { c,-> d,-^ } >> r2",
        "1 accent above, 1 staccato above, 1 accent below, 1 marcato below")]
    [TestCase(@"<< { f4_> } \\ { c,^. } >> r r2", "1 accent below, 1 staccato above")]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_Count(
        string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void SlursAndArticulationsAreOnTheSideOfTheStemsOfTheirVoice_SlurOfAVoiceOverALineBreak()
    {
        Assert.That(
            Draw(
                new CountReader("2 slur"),
                CMajor,
                "4/4",
                @"<< { f1 f f f f } \\ { c1 c c c( c) } >>"),
            Is.EqualTo("2 slur"));
    }

    [TestCase(
        @"<< { f4\fermata a\upbow } \\ { d4\fermata e\downbow } >> r2",
        "1 fermata, 1 fermata below, 1 up bow, 1 down bow below")]
    [TestCase(@"<< { f4\fermata a } \\ { d4 e^\fermata } >> r2", "2 fermata, 0 fermata below")]
    public void FermatasAndOrnamentsAreOnTheSideOfTheirVoice_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { f4\trill } \\ { d4\trill } >> r2.",
        "under all, over all",
        Description = "trills of two voices")]
    [TestCase(
        @"<< { f4\trill } \\ { d4^\trill } >> r2.",
        "over all, over all",
        Description = "trills on one side")]
    public void FermatasAndOrnamentsAreOnTheSideOfTheirVoice_AroundTrill(
        string notes, string expected)
    {
        Assert.That(Draw(new AroundReader("trill"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // All fingers of a chord are on the side of its voice, from the lowest to the highest note
    [TestCase(
        @"<< { <f-1 a-2>4 } \\ { d4 } >> r2.", "over", Description = "fingers of the first voice")]
    [TestCase(
        @"<< { f4 } \\ { <b,-1 d-2>4 } >> r2.",
        "over",
        Description = "fingers of the second voice")]
    public void AllFingersOfAChordAreOnTheSideOfItsVoice_HeightFinger2AndFinger1(
        string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader("finger 2", "finger 1"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void AllFingersOfAChordAreOnTheSideOfItsVoice_LowFingerOfTheFirstVoice()
    {
        Assert.That(
            Draw(
                new AroundReader("finger 1"), CMajor, "4/4", @"<< { <f-1 a-2>4 } \\ { d4 } >> r2."),
            Is.EqualTo("over all"));
    }

    [Test]
    public void AllFingersOfAChordAreOnTheSideOfItsVoice_HighFingerOfTheSecondVoice()
    {
        Assert.That(
            Draw(
                new AroundReader("finger 2"),
                CMajor,
                "4/4",
                @"<< { f4 } \\ { <b,-1 d-2>4 } >> r2."),
            Is.EqualTo("under all"));
    }

    // The third voice has its stems up too, and stands to the right of the first two; the fourth
    // one has them down, and stands to the left of all: half a head away, or more where they would
    // touch
    [Test]
    public void ThirdVoiceHasItsStemsUpToo_Count()
    {
        Assert.That(
            Count(
                "2 quarter stem up, 2 quarter stem down",
                CMajor,
                "4/4",
                @"<< { a4 } \\ { c, } \\ { f } \\ { e } >> r r2"),
            Is.EqualTo("2 quarter stem up, 2 quarter stem down"));
    }

    [TestCase(@"<< { a4 } \\ { c, } \\ { e } >> r r2", "0: -4 8, 0.5: 5")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { g } >> r r2", "0: -4 8, 1: 7")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { c' } >> r r2", "0: -4 8, 1: 10")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { d, } >> r r2", "0: -4 8, 1: -3")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { f } \\ { e } >> r r2", "0: 5, 0.5: -4 8, 1: 6")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { f } \\ { d, } >> r r2", "0: -3, 1: -4 8, 1.5: 6")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { s } \\ { e } >> r r2", "0: 5, 0.5: -4 8")]
    [TestCase(
        @"<< { <a c'>4 } \\ { <c, e,> } \\ { <e g> } \\ { <a, c> } >> r r2",
        "0: 1 3, 0.5: -4 -2 8 10, 1.5: 5 7")]
    public void ThirdVoiceHasItsStemsUpToo_HeadColumn(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { s4 } \\ { c, } \\ { e } >> r r2", "0: -4 5")]
    [TestCase(@"<< { r4 } \\ { c, } \\ { e } >> r r2", "0: -4 5")]
    [TestCase(@"<< { s4 } \\ { s } \\ { a } \\ { c, } >> r r2", "0: -4 8")]
    public void ThirdVoiceMakesNoRoomForAMissingFirstOne(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void ThirdVoiceCanHaveItsStemsDown()
    {
        Assert.That(
            Draw(
                new HeadColumnReader(),
                CMajor,
                "4/4",
                @"<< { a4 } \\ { c, } \\ { \stemDown e } >> r r2"),
            Is.EqualTo("0: 5, 0.5: -4 8"));
    }

    [TestCase(@"<< { r4 } \\ { c, } \\ { f } >> r4 r2", "quarter rest: 14 4")]
    [TestCase(@"<< { a4 } \\ { r } \\ { f } \\ { c } >> r4 r2", "quarter rest: -7 4")]
    [TestCase(@"<< { r4 } \\ { r } \\ { r } >> r4 r2", "quarter rest: 10 0 8 4")]
    [TestCase(@"<< { r4 } \\ { r } \\ { r } \\ { r } >> r4 r2", "quarter rest: 10 -2 8 0 4")]
    public void RestsAreBeyondTheStemsThatPointToThem_StepQuarterRest(string notes, string expected)
    {
        Assert.That(
            Draw(new StepReader("quarter rest"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void RestsAreBeyondTheStemsThatPointToThem_StepWholeRest()
    {
        Assert.That(
            Draw(new StepReader("whole rest"), CMajor, "4/4", @"<< { a1 } \\ { R1 } \\ { f1 } >>"),
            Is.EqualTo("whole rest: 0"));
    }

    [TestCase(@"<< { cis'4 } \\ { fis, } \\ { fis, } \\ { fis, } >> r r2", "2 sharp")]
    [TestCase(@"<< { cis'4 f } \\ { fis,, d, } \\ { fis a } >> r2", "3 sharp, 1 natural")]
    [TestCase(
        @"<< { a4-> } \\ { c,-> } \\ { f-. } \\ { c-. } >> r r2",
        "1 accent above, 1 accent below, 1 staccato above, 1 staccato below")]
    [TestCase(@"<< { a1 } \\ { c, } \\ { f2~ f } \\ { c~ c } >>", "2 tie")]
    [TestCase(@"<< { a4( b) } \\ { c,( d,) } \\ { f( g) } \\ { c( d) } >> r2", "4 slur")]
    [TestCase(@"<< { a1 } \\ { c, } \\ { f2 \key g \major g } >> \key c \major a1", "1 natural")]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_Count(
        string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_StepDot()
    {
        Assert.That(
            Draw(
                new StepReader("dot"),
                CMajor,
                "4/4",
                @"<< { a4. } \\ { c, } \\ { e } \\ { c } >> r8 r2"),
            Is.EqualTo("dot: 9 -5 5 3"));
    }

    [Test]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_BeamsOfFourVoices()
    {
        Assert.That(
            Draw(
                new BeamsReader(),
                CMajor,
                "4/4",
                @"<< { c'8 b } \\ { c, d, } \\ { c'8 b } \\ { c, d, } >> r4 r2"),
            Is.EqualTo("4 beams, 2 over all heads"));
    }

    [Test]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_PUnderFourVoices()
    {
        Assert.That(
            Draw(
                new UnderReader("p"),
                CMajor,
                "4/4",
                @"<< { a4 } \\ { c } \\ { f\p } \\ { c, } >> r r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_TrillOfTheThirdVoice()
    {
        Assert.That(
            Draw(
                new AroundReader("trill"),
                CMajor,
                "4/4",
                @"<< { a4 } \\ { c } \\ { f\trill } >> r r2"),
            Is.EqualTo("over all"));
    }

    [TestCase(@"<< { \grace c'8 a4 } \\ { \grace e,8 c,4 } \\ { \grace a8 f4 } >> r r2", "-2 8 10")]
    [TestCase(
        @"<< { \grace c'8 a4 } \\ { \grace e,8 c,4 } \\ { \grace b8 f4 } >> r r2", "-2 10, 9")]
    [TestCase(
        @"<< { \grace b8 a4 } \\ { \grace e,8 c,4 } \\ { \grace c'8 f4 } >> r r2", "-2 9, 10")]
    [TestCase(
        @"<< { \grace g'8 a4 } \\ { \grace b8 c,4 } \\ { s } \\ { \grace c'8 e4 } >> r r2",
        "10, 9 14")]
    public void AllVoicesShareAccidentalsAndHaveTheirDotsOneUnderTheOther_GraceColumn(
        string notes, string expected)
    {
        Assert.That(Draw(new GraceColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { f4^""A"" } \\ { d4^""b"" } >> r2.", "over", Description = "words over two voices")]
    [TestCase(
        @"<< { f4_""A"" } \\ { d4_""b"" } >> r2.",
        "under",
        Description = "words under two voices")]
    public void WordsOfTheSecondVoiceAreBeyondThoseOfTheFirstOne_HeightLetterBAndLetterA(
        string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader("letter b", "letter A"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void WordsOfTheSecondVoiceAreBeyondThoseOfTheFirstOne_WordsUnderTheSecondVoice()
    {
        Assert.That(
            Draw(new UnderReader("letter A"), CMajor, "4/4", @"<< { f4 } \\ { d4_""A"" } >> r2."),
            Is.EqualTo("under all"));
    }

    [TestCase(
        @"<< { f4:16 } \\ { s4 } >> s2.", "above", Description = "tremolo of the first voice")]
    [TestCase(
        @"<< { s4 } \\ { d4:16 } >> s2.", "below", Description = "tremolo of the second voice")]
    public void WordsOfTheSecondVoiceAreBeyondThoseOfTheFirstOne_Tremolo(
        string notes, string expected)
    {
        Assert.That(Draw(new TremoloReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Arpeggios are one under the other in front of the accidentals of both voices, but side by
    // side where they would touch
    [Test]
    public void ArpeggiosOfTwoVoices_ArpeggioOfTheFirstVoice()
    {
        Assert.That(
            Draw(
                new ArpeggioReader(),
                CMajor,
                "4/4",
                @"<< { <a cis'>4\arpeggio } \\ { <dis f> } >> r2."),
            Is.EqualTo("2 high, 2 waves, clear"));
    }

    [TestCase(@"<< { <a c'>4\arpeggio } \\ { <d f>\arpeggio } >> r2.", "same place")]
    [TestCase(@"<< { <a cis'>4\arpeggio } \\ { <d f>\arpeggio } >> r2.", "same place")]
    [TestCase(@"<< { <a c'>4\arpeggio } \\ { <d a>\arpeggio } >> r2.", "second left")]
    [TestCase(@"<< { <d f>4\arpeggio } \\ { <e g>\arpeggio } >> r2.", "second left")]
    public void ArpeggiosOfTwoVoices_Arpeggios(string notes, string expected)
    {
        Assert.That(Draw(new ArpeggiosReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { <f a>4\laissezVibrer } \\ { d4 } >> r2.",
        "after 2 up, after 2 up",
        Description = "open ties of the first voice")]
    [TestCase(
        @"<< { f4 } \\ { <b, d>4\laissezVibrer } >> r2.",
        "after 2 down, after 2 down",
        Description = "open ties of the second voice")]
    [TestCase(
        @"r2. << { f4 } \\ { d4\repeatTie } >>",
        "after 0 down",
        Description = "open tie to a voice")]
    public void AllOpenTiesOfAVoiceCurveToItsSide_OpenTie(string notes, string expected)
    {
        Assert.That(Draw(new OpenTieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { f4\glissando a } \\ { d d } >> r2",
        "2 steps up, clear",
        Description = "slide of the first voice")]
    [TestCase(
        @"<< { f4 f } \\ { d\glissando c } >> r2",
        "1 steps down, clear",
        Description = "slide of the second voice")]
    public void AllOpenTiesOfAVoiceCurveToItsSide_Slide(string notes, string expected)
    {
        Assert.That(Draw(new SlideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { d4\glissando d } \\ { e e } >> r2",
        "0 steps up, clear",
        Description = "slide of a crossed first voice")]
    [TestCase(
        @"<< { d4 d } \\ { e\glissando e } >> r2",
        "0 steps up, clear",
        Description = "slide of a crossed second voice")]
    public void OpenTiesStartAndEndClearOfTheOtherVoicesHeads_Slide(string notes, string expected)
    {
        Assert.That(Draw(new SlideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OpenTiesStartAndEndClearOfTheOtherVoicesHeads_Count()
    {
        Assert.That(
            Count("2 slide", CMajor, "4/4", @"<< { f4\glissando g } \\ { d\glissando c } >> r2"),
            Is.EqualTo("2 slide"));
    }

    // A clef that one voice changes to is for both of them, and for what comes after them
    [TestCase(
        @"<< { c'4 c'' } \\ { e4 \clef treble e' } >> r2",
        "quarter stem up: 10 5, quarter stem down: 5 0",
        Description = "clef of the second voice")]
    [TestCase(
        @"<< { c'4 \clef treble c'' } \\ { e4 e' } >> r2",
        "quarter stem up: 10 5, quarter stem down: 5 0",
        Description = "clef of the first voice")]
    public void ClefThatOneVoiceChangesToIsForBothOfThem_StepQuarterStemUpAndQuarterStemDown(
        string notes, string expected)
    {
        Assert.That(
            Draw(new StepReader("quarter stem up", "quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void ClefThatOneVoiceChangesToIsForBothOfThem_ClefAtTheEndOfTheSecondVoice()
    {
        Assert.That(
            Draw(
                new StepReader("quarter stem down"),
                CMajor,
                "4/4",
                @"<< { s2 } \\ { s2 \clef treble } >> c''4 r"),
            Is.EqualTo("quarter stem down: 5"));
    }

    [Test]
    public void ClefThatOneVoiceChangesToIsForBothOfThem_ClefUnderAHeldNote()
    {
        Assert.That(
            Draw(
                new StepReader("half stem up", "quarter stem down"),
                CMajor,
                "4/4",
                @"<< { c'2 } \\ { e4 \clef treble e' } >> r2"),
            Is.EqualTo("half stem up: 10, quarter stem down: 5 0"));
    }

    [Test]
    public void ClefThatOneVoiceChangesToIsForBothOfThem_ClefOfAVoiceInAPickup()
    {
        Assert.That(
            Draw(
                new StepReader("quarter stem up"),
                CMajor,
                @"4/4 \partial 4",
                @"<< { c''4 } \\ { \clef treble s4 } >> r1"),
            Is.EqualTo("quarter stem up: 5"));
    }

    [Test]
    public void ClefThatOneVoiceChangesToIsForBothOfThem_Count()
    {
        Assert.That(
            Count(
                "1 small G clef",
                CMajor,
                "4/4",
                @"<< { c'4 \clef treble c'' } \\ { e4 \clef treble e' } >> r2"),
            Is.EqualTo("1 small G clef"));
    }

    // Two voices share a breath mark, which ends only the beam of its own voice
    [TestCase(@"<< { f4 g } \\ { d4 \breathe c } >> r2", "1 breath")]
    [TestCase(@"<< { f4 \breathe g } \\ { d4 \breathe c } >> r2", "1 breath")]
    [TestCase(@"<< { f8 f \breathe f f } \\ { c8 c c c } >> r2", "1 breath, 3 beam")]
    public void TwoVoicesShareABreathMark_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TwoVoicesShareABreathMark_CountInTwoStaves()
    {
        Assert.That(
            Count("1 breath", CMajor, "4/4", @"<< { f2 } \\ { d2 \breathe } >>", "r1 r1"),
            Is.EqualTo("1 breath"));
    }

    // The pedals are for both voices, and what the two do with one at the same time is one sign
    [TestCase(
        @"<< { f4\sustainOn g\sustainOff } \\ { d\sustainOn c\sustainOff } >> r2",
        "1 pedal, 1 star")]
    [TestCase(
        @"<< { f4\sustainOn g\sustainOff } \\ { d c\sustainOn } >> r2\sustainOff",
        "2 pedal, 2 star")]
    [TestCase(
        @"<< { f2 } \\ { d4\unaCorda c } >> << { f2 } \\ { d4 c\treCorde } >>",
        "1 letter u, 1 letter t")]
    [TestCase(@"<< { f2 } \\ { d4 c\sostenutoOn } >> r2\sostenutoOff", "1 letter S")]
    public void PedalsAreForBothVoices_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void PedalsAreForBothVoices_PedalUpAndDownBetweenVoices()
    {
        Assert.That(
            Draw(
                new PedalSignsReader(),
                CMajor,
                "4/4",
                @"<< { f4 g\sustainOn } \\ { d\sustainOn c\sustainOff } >> r2"),
            Is.EqualTo("pedal star pedal, clear"));
    }

    [Test]
    public void PedalsAreForBothVoices_PedalOfTheSecondVoice()
    {
        Assert.That(
            Draw(
                new UnderReader("pedal"),
                CMajor,
                "4/4",
                @"<< { f4 g } \\ { c,\sustainOn d } >> r2"),
            Is.EqualTo("under all"));
    }

    [TestCase(@"<< { fis'4 fis' } \\ { c \key g \major c } >> fis'4 r", "2 sharp")]
    [TestCase(@"<< { fis'4 \key g \major fis' } \\ { c c } >> fis'4 r", "2 sharp")]
    public void KeyOrTimeThatOneVoiceChangesToIsForBothOfThem(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { fis'2 } \\ { \key g \major c4 c \key g \major } >> fis' r", "2 sharp")]
    [TestCase(
        @"<< { f1 f2. } \\ { d1 \time 3/4 d2. } >> d2.", "1 common time, 1 digit 3, 1 digit 4")]
    [TestCase(@"<< { f2. } \\ { \time 3/4 d2. } >> d2.", "0 common time, 1 digit 3, 1 digit 4")]
    public void TimeThatIsThereTwiceIsDrawnTwice(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { f'4 g' } \\ { c \ottava 1 d } >> e' f'", "1 8, 1 octave hook")]
    [TestCase(
        @"<< { \ottava 1 f'4 g' } \\ { \ottava 1 c d } >> \ottava 0 e' f'", "1 8, 1 octave hook")]
    [TestCase(@"<< { f'2 } \\ { c4 \ottava 1 d } >> \ottava 0 e'2", "1 8, 1 octave hook")]
    [TestCase(
        @"<< { \ottava 1 f'4 g' } \\ { c \ottava 1 d } >> \ottava 0 e'2", "2 8, 2 octave hook")]
    [TestCase(@"<< { f'1 f' f' f' f' } \\ { \ottava 1 d1 d d d d } >>", "2 8, 1 octave hook")]
    [TestCase(@"<< { f'2 } \\ { d2 \ottava 1 } >> f'2", "1 8, 1 octave hook")]
    public void OctaveSignInOneVoiceIsOneForBothOfThem(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { f'2 f' } \\ { d4 d \bar ""||"" d2 } >> r1", "|| | |#")]
    [TestCase(@"<< { f'2 } \\ { d4 \bar ""||"" d } >> r2 r1", "|| | |#")]
    [TestCase(@"<< { f'2 } \\ { d2 \bar ""||"" } >> r2 r1", "|| | |#")]
    public void BarlineOrANewSystemInOneVoiceIsForBothOfThem_Sign(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { f'1 f' } \\ { d1 \break d } >>", "2 F clef")]
    [TestCase(@"<< { f'1 } \\ { d1 \break } >> d1", "2 F clef")]
    [TestCase(@"<< { f'1 } \\ { d1 } >> d1", "1 F clef")]
    public void BarlineOrANewSystemInOneVoiceIsForBothOfThem_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The number and bracket of a tuplet are there too
    [TestCase(
        @"<< { \tuplet 3/2 { f'4 f' f' } } \\ { s2 } >> r2",
        "above",
        Description = "triplet of the first voice")]
    [TestCase(
        @"<< { s2 } \\ { \tuplet 3/2 { a,4 a, a, } } >> r2",
        "below",
        Description = "triplet of the second voice")]
    public void TupletsInTwoVoices_Triplet(string notes, string expected)
    {
        Assert.That(Draw(new TripletReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TupletsInTwoVoices_TripletOfRests()
    {
        Assert.That(
            Draw(
                new HeightReader("quarter rest", "triplet"),
                CMajor,
                "4/4",
                @"<< { s2 } \\ { \tuplet 3/2 { r4 r r } } >> d2"),
            Is.EqualTo("over"));
    }

    [Test]
    public void TupletsInTwoVoices_Count()
    {
        Assert.That(
            Count(
                "2 triplet",
                CMajor,
                "4/4",
                @"<< { \tuplet 3/2 { f4 f f } } \\ { \tuplet 3/2 { d8 d d } d4 } >> r2"),
            Is.EqualTo("2 triplet"));
    }

    [Test]
    public void VoicesInsideATupletEachShowItsNumber_CountInThreeStaves()
    {
        Assert.That(
            Count(
                "6 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,4 a, a, } >> } r2",
                @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,2. } >> } r2",
                @"\tuplet 3/2 { << { \tuplet 3/2 { f'8 f' f' } } \\ { a,4 } >> f' f' } r2"),
            Is.EqualTo("6 triplet"));
    }

    [Test]
    public void VoicesInsideATupletEachShowItsNumber_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 { << { f'4 f' } \\ { a,4 a, } >> f' } r2",
                @"\tuplet 3/2 { f'4 << { f'4 } \\ { a,4 } \\ { d4 } >> f' } r2"),
            Is.EqualTo("2 triplet"));
    }

    [Test]
    public void VoicesInsideATupletEachShowItsNumber_Count()
    {
        Assert.That(
            Count(
                "3 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 4 { f'8 << { f'8 f' f' f' f' } \\ { a,8 a, a, a, a, } >> } r2"),
            Is.EqualTo("3 triplet"));
    }

    [Test]
    public void TupletNumberIsOnTheSideOfTheFirstVoice()
    {
        Assert.That(
            Draw(
                new TripletReader(),
                CMajor,
                "4/4",
                @"\tuplet 3/2 { f'4 << { f'4 f' } \\ { a,4 a, } >> } r2"),
            Is.EqualTo("above"));
    }

    [Test]
    public void DynamicsOfTheFirstVoiceAreOverThoseOfTheSecondOne_DynamicsOfTwoVoices()
    {
        Assert.That(
            Draw(new HeightReader("p", "mf"), CMajor, "4/4", @"<< { f4\p } \\ { c,\mf } >> r r2"),
            Is.EqualTo("over"));
    }

    [Test]
    public void DynamicsOfTheFirstVoiceAreOverThoseOfTheSecondOne_DynamicOfTheSecondVoice()
    {
        Assert.That(
            Draw(new UnderReader("mf"), CMajor, "4/4", @"<< { f4\p } \\ { c,\mf } >> r r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void DynamicsOfTheFirstVoiceAreOverThoseOfTheSecondOne_PedalUnderTwoVoices()
    {
        Assert.That(
            Draw(
                new UnderReader("pedal"),
                CMajor,
                "4/4",
                @"d4\sustainOn << { f4 } \\ { c,\mf } >> r2"),
            Is.EqualTo("under all"));
    }

    [TestCase(
        @"<< { f4\< g a\! } \\ { c,\> d, c,\! } >> r",
        "opens, closes",
        Description = "hairpins of two voices")]
    [TestCase(
        @"<< { f1 f f f f f f f f } \\ { c1\< c c c c c c c c\! } >>",
        "opens, opens",
        Description = "hairpin of a voice over a line break")]
    public void DynamicsOfTheFirstVoiceAreOverThoseOfTheSecondOne_Hairpin(
        string notes, string expected)
    {
        Assert.That(Draw(new HairpinReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
