using NUnit.Framework;

/// <summary>
/// What the voices on one staff share: words, arpeggios, ties, clefs, breath marks, pedals, keys,
/// tuplets and dynamics
/// </summary>
public partial class VoiceDrawingTest
{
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
            Draw(new HeightReader.Builder()
                .Name("letter b")
                .Other("letter A")
                .Build(), CMajor, "4/4", notes),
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

    [TestCase(@"<< { f'2 f' } \\ { d4 d \bar ""||"" d2 } >> r1", "|| | |")]
    [TestCase(@"<< { f'2 } \\ { d4 \bar ""||"" d } >> r2 r1", "|| | |")]
    [TestCase(@"<< { f'2 } \\ { d2 \bar ""||"" } >> r2 r1", "|| | |")]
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
                new HeightReader.Builder().Name("quarter rest").Other("triplet").Build(),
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
    public void VoicesInsideATupletDoNotShowItsNumber_CountInThreeStaves()
    {
        Assert.That(
            Count(
                "2 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,4 a, a, } >> } r2",
                @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,2. } >> } r2",
                @"\tuplet 3/2 { << { \tuplet 3/2 { f'8 f' f' } } \\ { a,4 } >> f' f' } r2"),
            Is.EqualTo("2 triplet"));
    }

    [Test]
    public void VoicesInsideATupletDoNotShowItsNumber_CountInTwoStaves()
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

    // Each voice that ends before its beam does has flags; one that goes on after the others has it
    // on both sides, and so have << >> right after each other
    [TestCase(@"<< { f8 f f } \\ { d8 d d } >> r8 r2", "0 beam")]
    [TestCase(@"<< { f8 f f f } \\ { d8 d d } >> r2", "1 beam, 3 eighth stem down")]
    [TestCase(@"<< { f8 f f } \\ { d8 d d } >> << { f8 } \\ { d8 } >> r2", "2 beam")]
    [TestCase(
        @"<< { \voiceOne f8 f f } \new Voice { \voiceTwo d8 d d } >> \oneVoice f8 r2",
        "1 beam, 3 eighth stem down")]
    [TestCase(
        @"f8 f << { \voiceOne f8 f } \new Voice { \voiceTwo d8 d } >> \oneVoice r2", "2 beam")]
    [TestCase(@"f8 f << { f8 f } \\ { d8 d } >> r2", "3 beam")]
    [TestCase(@"<< { f8 << { f8 f } \\ { d4 } >> f8 r2 } \\ { c,1 } >>", "1 beam")]
    [TestCase(
        @"<< { \tuplet 3/2 { << { f4 } \\ { d4 } >> f4 f } r2 } \\ { c,1 } >>", "1 triplet")]
    public void BeamsAndTupletsWhereVoicesEnd(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void VoicesInsideATupletDoNotShowItsNumber_Count()
    {
        Assert.That(
            Count(
                "1 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 4 { f'8 << { f'8 f' f' f' f' } \\ { a,8 a, a, a, a, } >> } r2"),
            Is.EqualTo("1 triplet"));
    }

    [Test]
    public void TupletNumberIsAtTheNoteBesideTheVoices()
    {
        Assert.That(
            Draw(
                new TripletReader(),
                CMajor,
                "4/4",
                @"\tuplet 3/2 { f'4 << { f'4 f' } \\ { a,4 a, } >> } r2"),
            Is.EqualTo("below"));
    }

    [Test]
    public void DynamicsOfTheFirstVoiceAreOverThoseOfTheSecondOne_DynamicsOfTwoVoices()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("p")
                .Other("mf")
                .Build(), CMajor, "4/4", @"<< { f4\p } \\ { c,\mf } >> r r2"),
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
