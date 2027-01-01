using NUnit.Framework;

/// <summary>Stems, beams and flags, with tuplets and tremolos</summary>
[TestFixture]
public class BeamDrawingTest : DrawingTest
{
    // Stems go up below the middle line, which is d, and down from it; a whole note has none
    [Test]
    public void StemsGoUpBelowTheMiddleLine()
    {
        Assert.That(
            Count(
                "1 quarter stem up, 3 quarter stem down, 1 whole", CMajor, "4/4", "c4 d4 e4 f4 c1"),
            Is.EqualTo("1 quarter stem up, 3 quarter stem down, 1 whole"));
    }

    [Test]
    public void EighthsInOneBeatAreBeamedAsBareHeads()
    {
        Assert.That(
            Count("1 beam, 2 head, 1 eighth stem down", CMajor, "4/4", "d8 d8 r4 r8 d8 r4"),
            Is.EqualTo("1 beam, 2 head, 1 eighth stem down"));
    }

    // The beam stays away from a rest in its usual place, but not from one as high as a note
    [TestCase(@"c'8[ c\rest c'] r c'8[ c''\rest c'] r", "2 beams, equally high")]
    [TestCase(@"c,8[ d\rest c,] r c,8[ c,,\rest c,] r", "2 beams, equally high")]
    [TestCase(@"c,8[ r c,] r c,8[ d\rest c,] r", "2 beams, not equally high")]
    public void BeamsDoNotMoveForRestsAsHighAsNotes(string notes, string expected)
    {
        Assert.That(Draw(new BeamHeightReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The groups are only for the beams: the time signature itself has none of their numbers
    [TestCase("2,2,3 7/8", "3 beam, 0 eighth stem down, 0 digit 2, 0 digit 3, 1 digit 8")]
    [TestCase("7/8", "0 beam, 7 eighth stem down, 0 digit 2, 0 digit 3, 1 digit 8")]
    public void GroupsOfBeatsHaveABeamEach(string meter, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, "d8 d d d d d d"), Is.EqualTo(expected));
    }

    [TestCase("d16 d16 d16 d16", "2 beam")]
    [TestCase("d8. d16", "2 beam")]
    public void SixteenthsGetASecondBeam(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two sixteenths and two more have a single beam between them, and thirty-seconds two in the
    // middle of an eighth
    [TestCase(@"\set subdivideBeams = ##t d16 d d d r4 r2", "3 beam")]
    [TestCase(@"\repeat unfold 8 { d32 } r4 r2", "3 beam")]
    [TestCase(@"\set subdivideBeams = ##t \repeat unfold 8 { d32 } r4 r2", "7 beam")]
    [TestCase(@"\set subdivideBeams = ##t \grace { d16 d d d } d4 r r2", "3 beam")]
    [TestCase(@"\set subdivideBeams = ##t r16[ d d d] r4 r2", "3 beam")]
    public void LongBeamsAreDivided(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The short one is on the side that its sixteenth belongs to, which is where the beat is
    // stronger
    [TestCase("4/4", "d8. d16", "before its stem", Description = "last sixteenth")]
    [TestCase("4/4", "d16 d8.", "after its stem", Description = "first sixteenth")]
    [TestCase("6/8", "d8 d16 d8.", "after its stem", Description = "on the beat")]
    [TestCase("6/8", "d8. d16 d8", "before its stem", Description = "before the beat")]
    public void ShortBeamIsOnTheSideThatItsSixteenthBelongsTo(
        string meter, string notes, string expected)
    {
        Assert.That(Draw(new ShortBeamReader(), CMajor, meter, notes), Is.EqualTo(expected));
    }

    // It may also start or end at a rest, which has no stem: the inner beams do so too when they go
    // on from there, but a rest has no short ones of its own
    [TestCase("r8[ d d] r8 r2", "rest to head")]
    [TestCase("d8[ d r] r8 r2", "head to rest")]
    [TestCase("r8[ d] r4 r2", "rest to head")]
    [TestCase("r16[ d d d] r4 r2", "rest to head, rest to head")]
    [TestCase("d16[ d r8] r4 r2", "head to rest, head to head")]
    [TestCase("r16[ r d8] r4 r2", "rest to head")]
    [TestCase("s8[ d d s] r2", "head to head", Description = "nothing is seen of an s")]
    public void BeamsGoAsFarAsTheirRests(string notes, string expected)
    {
        Assert.That(Draw(new BeamEndReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Only the notes say how steep it is: here as flat as one over notes alone
    [TestCase("r8[ f f] r f8[ f f] r", "2 beams, equally high")]
    [TestCase("f8[ f r] r f8[ f f] r", "2 beams, equally high")]
    public void RestsDoNotSayHowSteepABeamIs(string notes, string expected)
    {
        Assert.That(Draw(new BeamHeightReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Without a bracket, as the beam already joins them
    [TestCase(@"\tuplet 3/2 { r8[ d d] } r4 r2", "no bracket")]
    [TestCase(@"\tuplet 3/2 { d8[ d r] } r4 r2", "no bracket")]
    [TestCase(@"\tuplet 3/2 { s8[ d d] } r4 r2", "no bracket")]
    public void TupletUnderABeamWithARestHasNoBracket(string notes, string expected)
    {
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A beam set by hand goes over the rests under it, and so do the inner ones where a rest is as
    // short as its neighbors
    [TestCase("d8[ r d d] r2", "1 beam, 3 head, 1 eighth rest")]
    [TestCase("d16[ r d d] r4 r2", "2 beam, 3 head, 1 sixteenth rest")]
    [TestCase("d16[ r8 d16] r4 r2", "3 beam, 2 head, 1 eighth rest")]
    [TestCase(@"d8\noBeam d r4 r2", "0 beam, 2 eighth stem down")]
    [TestCase(
        @"f4( << { \voiceOne f) } \new Voice { \voiceTwo c } >> \oneVoice f2",
        "1 quarter stem up, 2 quarter stem down, 1 half stem down, 1 slur")]
    [TestCase(@"\autoBeamOff d8 d d[ d] \autoBeamOn d d r4", "2 beam, 2 eighth stem down")]
    [TestCase(@"\autoBeamOff \grace { d8 e } d8 d r4 r2", "0 beam, 2 eighth stem down")]
    public void BeamSetByHandGoesOverTheRestsUnderIt(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void NoteOverTheMiddleOfABarStaysWholeUnderItsBeam()
    {
        Assert.That(
            Count("3 beam, 3 head", CMajor, "4/4", "r4. d16[ d8 d16] r4."),
            Is.EqualTo("3 beam, 3 head"));
    }

    [Test]
    public void RestUnderABeam_AfterARest()
    {
        Assert.That(
            Draw(new ShortBeamReader(), CMajor, "4/4", "d8[ r16 d] r4 r2"),
            Is.EqualTo("before its stem"));
    }

    [Test]
    public void RestUnderABeam_BeamOverARest()
    {
        Assert.That(
            Draw(new BeamReader(), CMajor, "4/4", "g8[ r g] r r2"),
            Is.EqualTo("below 2 heads"));
    }

    [TestCase("e'16[ r e' e'] r4 r2", "clear of the rest", Description = "beam under a rest")]
    [TestCase(
        "e,16[ r e, e,] r4 r2",
        "clear of the rest",
        Description = "beam over a rest between low notes")]
    public void RestUnderABeam_RestBeam(string notes, string expected)
    {
        Assert.That(Draw(new RestBeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Thirty-seconds have three beams, 64ths four and 128ths five, as far as their neighbors have
    // them too
    [TestCase("d32 d32 r16 r8 r2.", "3 beam, 2 head")]
    [TestCase("d64 d64 r32 r16 r8 r2.", "4 beam, 2 head")]
    [TestCase("d16 d64 d64 d32 d8 r2.", "4 beam")]
    [TestCase("d128 d128 r64 r32 r16 r8 r2.", "5 beam, 2 head")]
    public void ThirtySecondsHaveThreeBeams(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The short ones are on the side of the neighbor with more beams, even off the beat
    [TestCase("d8 d32 d16. r2.", "after its stem", Description = "before a sixteenth")]
    [TestCase("d16. d32 d8 r2.", "before its stem", Description = "after a sixteenth")]
    public void ShortBeamsAreOnTheSideOfTheNeighborWithMoreBeams(string notes, string expected)
    {
        Assert.That(Draw(new ShortBeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A note that starts and ends in equally weak places belongs with what is before it
    [Test]
    public void NoteInAWeakPlaceBelongsWithWhatIsBeforeIt()
    {
        Assert.That(
            Draw(new ShortBeamReader(), CMajor, "4/4", "d64 d16 d32 d16 d64 r16 r2."),
            Is.EqualTo("before its stem"));
    }

    // That of a note far from the staff goes to the middle line, and so does its flag
    [TestCase("a'4 r r2", "5.33 spaces")]
    [TestCase("g,,4 r r2", "5.33 spaces")]
    [TestCase("a'8 r r4 r2", "5.33 spaces")]
    [TestCase("c'4 r r2", "4.09 spaces", Description = "only the barline")]
    public void StemsReachTheMiddleLine(string notes, string expected)
    {
        Assert.That(Draw(new LongestStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Stems are longer for more than two beams or flags, here also by the space inside the chord
    [TestCase("d32 d32 r16 r8 r2.", "4.25 spaces", Description = "beamed thirty-seconds")]
    [TestCase("d64 d64 r32 r16 r8 r2.", "5 spaces", Description = "beamed 64ths")]
    [TestCase("d128 d128 r64 r32 r16 r8 r2.", "5.75 spaces", Description = "beamed 128ths")]
    [TestCase("<b, d>32 r r16 r8 r2.", "5.25 spaces", Description = "chord of thirty-seconds")]
    [TestCase("<e g>64 r r32 r16 r8 r2.", "6 spaces", Description = "chord of 64ths")]
    public void StemsAreLongerForMoreThanTwoBeamsOrFlags(string notes, string expected)
    {
        Assert.That(Draw(new LongestStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        "c32 r r16 r8 e64 r r32 r16 r8 r2",
        "1 thirty-second stem up, 2 thirty-second rest, 1 64th stem down, 1 64th rest")]
    [TestCase(
        "<b, d>32 r r16 r8 <e g>64 r r32 r16 r8 r2", "1 thirty-second flag up, 1 64th flag down")]
    [TestCase("c128 r e128 r r32 r16 r8 r2.", "1 128th stem up, 1 128th stem down, 2 128th rest")]
    [TestCase(
        "<b, d>128 r <e g>128 r r32 r16 r8 r2.",
        "1 128th flag up, 1 128th flag down, 2 128th rest")]
    public void LoneShortNoteHasAllOfItsFlagsInItsGlyph(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FlagsOfAChordAreWhereThoseOfASixteenthWouldBe_FlagsOfThirtySeconds()
    {
        Assert.That(
            Draw(new FlagReader("thirty-second flag up"), CMajor, "4/4", "<b, d>32 r r16 r8 r2."),
            Is.EqualTo("3.5 spaces over the head"));
    }

    [Test]
    public void FlagsOfAChordAreWhereThoseOfASixteenthWouldBe_FlagsOf64ths()
    {
        Assert.That(
            Draw(new FlagReader("64th flag up"), CMajor, "4/4", "<b, d>64 r r32 r16 r8 r2."),
            Is.EqualTo("3.5 spaces over the head"));
    }

    [Test]
    public void DotOfARestIsNextToItsHighestHook_DotOfASixteenthRest()
    {
        Assert.That(
            Draw(new RestDotReader("sixteenth rest"), CMajor, "4/4", "r16. d32 r8 r2."),
            Is.EqualTo("0.5 spaces up"));
    }

    [Test]
    public void DotOfARestIsNextToItsHighestHook_DotOfA64thRest()
    {
        Assert.That(
            Draw(new RestDotReader("64th rest"), CMajor, "4/4", "r64. d32 d r2."),
            Is.EqualTo("1.5 spaces up"));
    }

    [Test]
    public void DotOfARestIsNextToItsHighestHook_DotOfA128thRest()
    {
        Assert.That(
            Draw(new RestDotReader("128th rest"), CMajor, "4/4", "r128. d128. d128 r32 r16 r8 r2."),
            Is.EqualTo("2.5 spaces up"));
    }

    [TestCase("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "2 beam")]
    [TestCase("2/4", "d8 d8 d8 d8", "2 beam")]
    [TestCase("4/4", "d4 d8 d8 d8 d8 d4", "2 beam")]
    public void FourEighthsThatFillHalfABarShareABeam(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", "d8 d8 d16 d16 d8 r2", "3 beam")]
    [TestCase("3/4", "d8 d8 d8 d8 d8 d8", "1 beam")]
    public void OnlyPlainEighthsShareABeamForHalfABar(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // A triplet has a 3: in a bracket of two lines with a hook each, unless it has its own beam
    [TestCase(@"\tuplet 3/2 { d8 d d }", "1 triplet, 1 beam")]
    [TestCase(@"\tuplet 3/2 { d4 d d } r2", "1 triplet, 3 quarter stem down")]
    [TestCase(@"\tuplet 3/2 { d8 d d } \tuplet 3/2 { d8 d d } r2", "2 triplet")]
    [TestCase(@"\tuplet 3/2 { d8 d d d d d } r2", "1 triplet")]
    [TestCase(@"\tuplet 3/2 4 { d8 d d d d d } r2", "2 triplet")]
    public void TripletHasA3_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TripletHasA3_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 triplet",
                CMajor,
                "4/4",
                @"\tuplet 3/2 { d8 d d } r2.",
                @"\tuplet 3/2 { r8 r r } r2."),
            Is.EqualTo("2 triplet"));
    }

    // One inside another has its own number and bracket, nearer to the notes; two equal ones with
    // the same notes show it once
    [TestCase(@"\tuplet 3/2 { d4 \tuplet 3/2 { d8 d d } d4 } r2", "2 triplet, 1 beam")]
    [TestCase(@"\tuplet 3/2 { \tuplet 3/2 { d8 d d d d d d d d } } r2", "1 triplet")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 3/2 { d4 d d } \tuplet 3/2 { d4 d d } \tuplet 3/2 { d4 d d } }",
        "4 triplet")]
    public void TupletInsideAnotherHasItsOwnNumberAndBracket_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tuplet 3/2 { \tuplet 5/4 { d16 d d d d } d4 d } r2",
        "over",
        Description = "quintuplet in a triplet")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 5/4 { c,16 c, c, c, c, } c,4 c, } r2",
        "under",
        Description = "quintuplet in a triplet, stems up")]
    public void TupletInsideAnotherHasItsOwnNumberAndBracket_HeightTuplet5AndTriplet(
        string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("tuplet 5")
                .Other("triplet")
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [TestCase(
        @"\tuplet 3/2 { d8 d \tuplet 3/2 { d16 d d } } r2.",
        "bracket",
        Description = "triplet in one beam with others")]
    [TestCase(@"\tuplet 3/2 { d4. } r2.", "no bracket", Description = "bracket without room")]
    public void TupletInsideAnotherHasItsOwnNumberAndBracket_Bracket(string notes, string expected)
    {
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(Triplet + "d8 d d } r2.", "no bracket", Description = "its own beam")]
    [TestCase(Triplet + "d4 d d } r2", "bracket", Description = "no beam")]
    [TestCase(Triplet + "r8 d d } r2.", "bracket", Description = "a rest in it")]
    [TestCase(Triplet + "d16 d d } d8 r2.", "bracket", Description = "a beam with another note")]
    public void TripletsInDetail(string notes, string expected)
    {
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The side that the music says at its first note, whatever the stems do
    [TestCase(Triplet + "f8 f f } r2.", "below")]
    [TestCase(@"\tupletUp " + Triplet + "f8 f f } r2.", "above")]
    [TestCase(@"\tupletUp " + Triplet + @"f4 \tupletDown f f } r2", "above")]
    [TestCase(Triplet + @"f4 \tupletUp f f } r2", "below")]
    [TestCase(@"\tupletDown " + Triplet + "g,8 g, g, } r2.", "below")]
    [TestCase(@"\tupletDown \tupletNeutral " + Triplet + "g,8 g, g, } r2.", "above")]
    [TestCase(@"\tupletDown " + Triplet + "r4 g, g, } r2", "below")]
    [TestCase(@"\tupletDown << { " + Triplet + @"f8 f f } } \\ { g,4 } >> r2.", "above")]
    [TestCase(@"<< { \tupletDown " + Triplet + @"f8 f f } } \\ { s4 } >> r2.", "below")]
    public void SideOfATupletByHand(string notes, string expected)
    {
        Assert.That(Draw(new TripletReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tupletDown \tuplet 3/2 { g,4 \tupletUp \tuplet 5/4 { g,16 g, g, g, g, } g,4 } r2",
        "over")]
    [TestCase(
        @"\tupletUp \tuplet 3/2 { g,4 \tupletDown \tuplet 5/4 { g,16 g, g, g, g, } g,4 } r2",
        "under")]
    public void SideOfATupletInsideAnotherByHand(string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("tuplet 5")
                .Other("triplet")
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Other tuplets have their own number, of one digit or two, above or below the notes as well
    [TestCase(@"\tuplet 5/4 { d8 d d d d } r2", "1 tuplet 5, 0 triplet, 1 beam")]
    [TestCase(@"\tuplet 7/4 { d16 d d d d d d } r2.", "1 tuplet 7, 2 beam")]
    [TestCase(@"\tuplet 10/8 { d16 d d d d d d d d d } r2", "1 tuplet 1, 1 tuplet 0, 4 beam")]
    public void OtherTupletsHaveTheirOwnNumber_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tuplet 5/4 { d8 d d d d } r2",
        "no bracket",
        Description = "a quintuplet, its own beam")]
    [TestCase(@"\tuplet 5/4 { d4 d d d d }", "bracket", Description = "a quintuplet, no beam")]
    public void OtherTupletsHaveTheirOwnNumber_Bracket(string notes, string expected)
    {
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OtherTupletsHaveTheirOwnNumber_TwoDigits()
    {
        Assert.That(
            Draw(new TwoDigitReader(), CMajor, "4/4", @"\tuplet 10/8 { d16 d d d d d d d d d } r2"),
            Is.EqualTo("1 before 0, in line"));
    }

    // A tremolo has a line through the stem for each flag that its strokes would have and its note
    // has not; a whole note has them where its stem would be
    [TestCase("d4:16 r r2", "1 tremolo 2, 0 tremolo 1, 1 head")]
    [TestCase("d8:16 d r4 r2", "1 tremolo 1, 2 head, 1 beam")]
    [TestCase("<d f>8:16 r r4 r2", "1 tremolo 1, 0 tremolo 2")]
    [TestCase("d1:32", "1 tremolo 3")]
    [TestCase("d4:64 r r2", "1 tremolo 4")]
    public void Tremolos(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two notes with a tremolo between them are each as long as both, and have beams together
    [TestCase(@"\repeat tremolo 4 { f16 a } r2", "2 half head, 2 beam, 0 tremolo 2")]
    [TestCase(@"\repeat tremolo 2 { f16 a } r2.", "2 head, 2 beam, 0 tremolo 2")]
    [TestCase(@"\repeat tremolo 16 { f32 a }", "2 whole head, 3 beam, 0 head")]
    [TestCase(@"\repeat tremolo 6 { f32 a } r8 r2", "2 head, 2 dot, 3 beam")]
    [TestCase(@"d8 d \repeat tremolo 2 { f16 a } d8 d r4", "6 head, 4 beam")]
    public void TremoloBetweenTwoNotesHasBeams(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Those of half notes touch the stems, and those of shorter ones do not, or only as many as the
    // notes have anyway; those of whole notes are between the heads
    [TestCase(@"\repeat tremolo 4 { f16 a } r2", "half head", "at the stem, at the stem")]
    [TestCase(@"\repeat tremolo 2 { f16 a } r2.", "head", "apart, apart")]
    [TestCase(@"\repeat tremolo 2 { f32 a } r8 r2.", "head", "at the stem, apart, apart")]
    [TestCase(@"\repeat tremolo 8 { f16 a }", "whole head", "after the head, after the head")]
    public void BeamsOfATremoloMayTouchTheStems(string notes, string head, string expected)
    {
        Assert.That(
            Draw(new TremoloBeamReader(head), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("a,4:16 r r2", "above", Description = "a tremolo, stem up")]
    [TestCase("f4:16 r r2", "below", Description = "a tremolo, stem down")]
    [TestCase("a,8:32 a, r4 r2", "above", Description = "a tremolo, beam up")]
    [TestCase("a,1:16", "above", Description = "a whole tremolo")]
    [TestCase("f1:16", "below", Description = "a high whole tremolo")]
    public void TremoloIsAtTheStem(string notes, string expected)
    {
        Assert.That(Draw(new TremoloReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(Triplet + "a,4 a, a, } r2", "above", Description = "a triplet, stems up")]
    [TestCase(Triplet + "f4 f f } r2", "below", Description = "a triplet, stems down")]
    [TestCase(Triplet + "a,8 a, a, } r2.", "above", Description = "a triplet, beam up")]
    public void TripletNumberIsWhereTheStemsAre(string notes, string expected)
    {
        Assert.That(Draw(new TripletReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Stems by hand: a note, a beam where they all go one way, one where most of them decide for
    // the others, and beams between high and low notes; from the bass clef, d is on the middle line
    [Test]
    public void StemsByHand()
    {
        Assert.That(
            Draw(
                new StepReader("quarter stem up", "quarter stem down"),
                CMajor,
                "4/4",
                @"\stemUp f4 \stemDown b, \stemNeutral f b,"),
            Is.EqualTo("quarter stem up: 6 2, quarter stem down: 2 6"));
    }

    [TestCase(@"\stemUp f8 g a b r2", "up up up up", Description = "beam up")]
    [TestCase(
        @"g,8 \stemDown a, b, c r2",
        "down down down down",
        Description = "beam down for the most")]
    [TestCase(
        @"\stemUp g,8 \stemDown b \stemUp g, \stemDown b r2",
        "up down up down",
        Description = "beam both ways")]
    [TestCase(
        @"f8 \stemUp g \stemNeutral a b r2", "down up down down", Description = "only one other")]
    [TestCase(
        @"c,8 \stemDown d f \stemNeutral c, r2",
        "up down down up",
        Description = "as many of both")]
    [TestCase(
        @"g,8 \stemDown b d' \stemNeutral a, r2",
        "down down down down",
        Description = "as many of both, but higher")]
    [TestCase(
        @"\stemUp f16[ r r r \stemDown g, \stemNeutral a] r8 r2",
        "up down up",
        Description = "rests count too")]
    [TestCase(
        @"\stemUp f16[ r \stemDown g, \stemNeutral a] r4 r2",
        "up down down",
        Description = "fewer rests")]
    [TestCase(
        @"\stemUp << { \stemDown f8[ g] } \\ { c8[ b,] } >> f8 g r2",
        "down down down down up up",
        Description = "after two voices")]
    public void StemsOfABeamByHand(string notes, string expected)
    {
        Assert.That(Draw(new HandStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The bracket of a tuplet goes up or down with its notes
    [TestCase("c,4 e, g, } r2", "up")]
    [TestCase("g,4 e, c, } r2", "down")]
    [TestCase("c,4 g, c, } r2", "flat")]
    public void BracketOfATupletIsTilted(string notes, string expected)
    {
        Assert.That(
            Draw(new TiltReader(), CMajor, "4/4", Triplet + notes),
            Is.EqualTo(expected));
    }

    // A beam goes between notes that are 14 steps apart, or more with more beams
    [TestCase("c,8 c' c, c, r2", "up down up up")]
    [TestCase("c,8 b c, c, r2", "up up up up")]
    [TestCase("c,16 c' c, c' r4 r2", "up up up up")]
    [TestCase("c,16 e' c, e' r4 r2", "up down up down")]
    public void BeamBetweenFarNotes(string notes, string expected)
    {
        Assert.That(Draw(new HandStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Where stems of near notes go both ways the beam is so steep that those at its ends are longer
    // than when all are on one side
    [TestCase(@"\stemDown e8[ f \stemUp e f] r2", "4.71 spaces")]
    [TestCase(@"e8 f \stemUp e f r2", "4.71 spaces", Description = "automatic")]
    [TestCase(@"\stemUp e8[ f \stemDown e f] r2", "5.51 spaces", Description = "falling")]
    [TestCase(@"\stemDown e8[ f e f] r2", "4.17 spaces", Description = "all on one side")]
    public void SteepBeamThroughNearNotes(string notes, string expected)
    {
        Assert.That(
            Draw(new LongestStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
    // e one above it and g three
    [TestCase("b,8 e8 r4 r2", "above 2 heads", Description = "beam of b, and e")]
    [TestCase("b,8 g8 r4 r2", "below 2 heads", Description = "beam of b, and g")]
    public void BeamedGroupTurnsItsStemsByItsFarthestNote(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // When b, is as far from it as f, most stems go where they would without a beam
    [TestCase("b,8[ b, f] r r2", "above 3 heads", Description = "beam of two b, and an f")]
    [TestCase("b,8[ f f] r r2", "below 3 heads", Description = "beam of a b, and two f")]
    public void MostStemsDecideWhenTheFarthestNotesAreEquallyFar(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("b,8[ b, f e] r2", "above 4 heads", Description = "beam of low notes")]
    [TestCase("b,8[ c f f] r2", "below 4 heads", Description = "beam of high notes")]
    [TestCase("b,8[ f] r4 r2", "below 2 heads", Description = "beam of b, and f")]
    public void WithAsManyUpAsDownTheNotesFartherAwayDecide(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("c8[ <b, f> c] r r2", "above 4 heads", Description = "beam without a rest")]
    [TestCase("c8[ r <b, f> c] r2", "below 4 heads", Description = "beam with a rest")]
    [TestCase("c8[ s <b, f> c] r2", "above 4 heads", Description = "beam with an s")]
    public void RestCountsAsAStemDown(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
