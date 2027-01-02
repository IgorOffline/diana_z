using NUnit.Framework;

/// <summary>Several voices on one staff</summary>
[TestFixture]
public partial class VoiceDrawingTest : DrawingTest
{
    private const string Force = @"\once \override NoteColumn.force-hshift = ";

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
            Draw(new BeamsReader(), CMajor, "4/4", @"<< { b8[ a] } \\ { d[ c] } >> r4 r2"),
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
    [TestCase(@"<< { a1 } \\ { c, } \\ { f } >>", "0: -4 6 8", Description = "without stems")]
    [TestCase(@"<< { f1 } \\ { c, } \\ { a } >>", "0: -4 6, 0.5: 8")]
    public void ShiftedVoices(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // So many heads from the middle between the first two voices, where the others stay
    [TestCase(@"<< { " + Force + @"#2 a4 } \\ { c, } >> r4 r2", "0: -4, 2: 8")]
    [TestCase(@"<< { " + Force + @"#-1 a4 } \\ { c, } >> r4 r2", "0: 8, 1: -4")]
    [TestCase(@"<< { " + Force + @"#2 f4 } \\ { e } >> r4 r2", "0: 5, 1.5: 6")]
    [TestCase(@"<< { " + Force + @"#0.5 f4 } \\ { e } >> r4 r2", "0: 5 6")]
    [TestCase(@"<< { f4 } \\ { " + Force + "#-1 e } >> r4 r2", "0: 5, 0.5: 6")]
    [TestCase(@"<< { a4 } \\ { c, } \\ { " + Force + "#1.7 f } >> r4 r2", "0: -4 8, 1.7: 6")]
    [TestCase(@"<< { " + Force + @"#2 a4 } \\ { " + Force + "#1 c, } >> r4 r2", "0: -4, 1: 8")]
    [TestCase(Force + "#2 a4 r r2", "0: 8", Description = "alone")]
    public void VoicesForcedAside(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Without a \voiceOne the stems go by the notes, and those on one side stand side by side
    [TestCase("{ f4 }", "{ d }", "0: 4, 1: 6")]
    [TestCase("{ d4 }", "{ f }", "0: 6, 0.5: 4")]
    [TestCase("{ c4 }", "{ a, }", "0: 3, 0.5: 1")]
    [TestCase("{ c4 }", "{ f }", "0: 6, 0.3: 3")]
    [TestCase("{ f4 }", @"{ \shiftOff d }", "0: 4 6")]
    public void ShiftedVoicesWithoutANumber(string one, string other, string expected)
    {
        string notes = "<< " + one + @" \new Voice " + other + @" >> \oneVoice r4 r2";
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A rest without a side goes down, away from the head and the stem
    [TestCase("c4", "quarter rest: -2")]
    [TestCase("e4", "quarter rest: -6")]
    [TestCase("e'4", "quarter rest: 0")]
    [TestCase("r4", "quarter rest: 4 4")]
    public void RestsWithoutANumber(string note, string expected)
    {
        string notes = "<< { " + note + @" } \new Voice { r4 } >> \oneVoice d'2.";
        Assert.That(
            Draw(new StepReader("quarter rest"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void OneOfTwoVoicesMayRestForABar()
    {
        Assert.That(
            Draw(new StepReader("whole rest"), CMajor, "4/4", @"<< { a1 } \\ { R1 } >>"),
            Is.EqualTo("whole rest: 0"));
    }

    [Test]
    public void OneOfTwoVoicesMayRestForABar_CountInTwoStaves()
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
            Draw(new HeightReader.Builder()
                .Name("finger 2")
                .Other("finger 1")
                .Build(), CMajor, "4/4", notes),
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

    [TestCase(@"<< { r4 } \\ { c, } \\ { f } >> r4 r2", "quarter rest: 15 4")]
    [TestCase(@"<< { a4 } \\ { r } \\ { f } \\ { c } >> r4 r2", "quarter rest: -8 4")]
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
                @"<< { c'8[ b] } \\ { c,[ d,] } \\ { c'8[ b] } \\ { c,[ d,] } >> r4 r2"),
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
}
