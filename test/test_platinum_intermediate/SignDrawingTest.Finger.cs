using NUnit.Framework;

/// <summary>
/// Ornaments, fingers, accidentals, strings, the signs of small notes, and slides
/// </summary>
public partial class SignDrawingTest
{
    // Most ornaments are under the fingers, as they are written, and a trill is over them
    [TestCase(@"c4\trill-1\turn\downbow\fermata r r2", "turn 1 trill fermata bow over")]
    [TestCase(@"g4\turn\open-1 r r2", "turn open 1 over")]
    [TestCase(@"g4\open\turn-1 r r2", "open turn 1 over")]
    [TestCase(@"g4\flageolet\open-1 r r2", "open harmonic 1 over")]
    [TestCase(@"<c-1 e-2>4\trill r r2", "2 trill over, 1 under")]
    public void MostOrnamentsAreUnderTheFingers(string notes, string expected)
    {
        Assert.That(Draw(new FingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OrnamentsOfFastNotesHaveRoomSideBySide_MordentsOfSixteenths()
    {
        Assert.That(
            Draw(
                new MordentReader(),
                CMajor,
                "4/4",
                @"g16\mordent g\mordent g\mordent g\mordent r4 r2"),
            Is.EqualTo("equally high"));
    }

    [Test]
    public void OrnamentsOfFastNotesHaveRoomSideBySide_TrillOverASlur()
    {
        Assert.That(
            Draw(new OverReader("trill"), CMajor, "4/4", @"g4( a\trill g) r"),
            Is.EqualTo("over all"));
    }

    // Fingers are over the note, the first one nearest to it, whichever way the stem goes
    [TestCase("c4-1 r r2", "1 over")]
    [TestCase("g4-3-1 r r2", "3 1 over")]
    [TestCase("e'4-0 r r2", "0 over")]
    public void FingersAreOverTheNote(string notes, string expected)
    {
        Assert.That(Draw(new FingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // In a chord the lower half of them is under it, and the lowest one is the farthest away
    [TestCase("<c-1 e-2>4 r r2", "2 over, 1 under")]
    [TestCase("<c-1 e-2 g-3>4 r r2", "2 3 over, 1 under")]
    [TestCase("<c-1 e-2 g-3 c'-4>4 r r2", "3 4 over, 2 1 under")]
    [TestCase("<c'-4 e-2 g-3 c-1>4 r r2", "3 4 over, 2 1 under")]
    [TestCase("<c e-2>4 r r2", "2 over")]
    public void FingersInAChord(string notes, string expected)
    {
        Assert.That(Draw(new FingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FingersAfterAChordAreOverIt()
    {
        Assert.That(
            Draw(new FingerReader(), CMajor, "4/4", "<c-1 e-2>4-3-4 r r2"),
            Is.EqualTo("3 4 2 over, 1 under"));
    }

    [Test]
    public void FingersAreUnderAFermataAndABowStroke_Finger()
    {
        Assert.That(
            Draw(new FingerReader(), CMajor, "4/4", @"<c e-2>4\downbow-1\fermata r r2"),
            Is.EqualTo("1 2 fermata bow over"));
    }

    [TestCase("g4-1-> r r2", "over all", Description = "finger over an accent")]
    [TestCase("g4( a-1 g) r", "over all", Description = "finger over a slur")]
    [TestCase("c'8 b,-1 r4 r2", "over all", Description = "finger over a stem")]
    public void FingersAreUnderAFermataAndABowStroke_OverFinger1(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("finger 1"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FingersAreUnderAFermataAndABowStroke_PUnderAFinger()
    {
        Assert.That(
            Draw(new UnderReader("p"), CMajor, "4/4", @"<c-1 e-2>4\p r r2"),
            Is.EqualTo("under all"));
    }

    // With a ^ or _ a sign is on that side, whichever way the stem goes; some are upside down there
    [TestCase(
        "c4^. g_. c^> g_>", "1 staccato above, 1 staccato below, 1 accent above, 1 accent below")]
    [TestCase(
        @"c4_\fermata r_\fermata c_\downbow c_\upbow",
        "0 fermata, 2 fermata below, 1 down bow below, 1 up bow below")]
    public void SignsAboveOrBelowByHand_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"c4_1_2 r r2", "1 2 under")]
    [TestCase(@"c4_\trill_1_\turn^2 r r2", "2 over, turn 1 trill under")]
    [TestCase("<c^1 e_2>4 r r2", "1 over, 2 under")]
    [TestCase("<c_1 e_3>4 r r2", "3 1 under")]
    [TestCase("<c^1 e^3>4 r r2", "1 3 over")]
    public void SignsAboveOrBelowByHand_Finger(string notes, string expected)
    {
        Assert.That(Draw(new FingerReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The others are shared out as if these were not there
    [Test]
    public void OtherFingersAreSharedOutAsIfThoseByHandWereNotThere_Finger()
    {
        Assert.That(
            Draw(new FingerReader(), CMajor, "4/4", "<c-1 e^2 g-3>4 r r2"),
            Is.EqualTo("2 3 over, 1 under"));
    }

    [TestCase("c4^> r r2", "over all")]
    [TestCase("c8^> c r4 r2", "over all")]
    [TestCase("<c e>4^> r r2", "over all")]
    [TestCase("c4^>( e g) r", "over all")]
    [TestCase("c'4^> r r2", "over all")]
    [TestCase("c'1^>", "over all")]
    public void OtherFingersAreSharedOutAsIfThoseByHandWereNotThere_Over(
        string notes, string expected)
    {
        Assert.That(
            Draw(new OverReader("accent above"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [TestCase("g4_> r r2", "under all")]
    [TestCase("g8_> g r4 r2", "under all")]
    [TestCase("<g b>4_> r r2", "under all")]
    [TestCase("c,4_> r r2", "under all")]
    [TestCase("c,1_>", "under all")]
    public void OtherFingersAreSharedOutAsIfThoseByHandWereNotThere_Under(
        string notes, string expected)
    {
        Assert.That(
            Draw(new UnderReader("accent below"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void OtherFingersAreSharedOutAsIfThoseByHandWereNotThere_FermataUnder()
    {
        Assert.That(
            Draw(new UnderReader("fermata below"), CMajor, "4/4", @"c,4_\fermata r r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void OtherFingersAreSharedOutAsIfThoseByHandWereNotThere_PUnderAFermata()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("p")
                .Other("fermata below")
                .Build(), CMajor, "4/4", @"c4_\fermata\p r r2"),
            Is.EqualTo("under"));
    }

    // A whole note has no stem, so a small dot fits into the staff on both sides of it
    [Test]
    public void StaccatoOfAWholeNoteFitsIntoTheStaff_StaccatoOverAWholeNote()
    {
        Assert.That(
            Draw(new StepReader("staccato above", "whole"), CMajor, "4/4", "e1^."),
            Is.EqualTo("staccato above: 6, whole: 5"));
    }

    [Test]
    public void StaccatoOfAWholeNoteFitsIntoTheStaff_StaccatoUnderAWholeNote()
    {
        Assert.That(
            Draw(new StepReader("staccato below", "whole"), CMajor, "4/4", "d1_."),
            Is.EqualTo("staccato below: 0, whole: 4"));
    }

    [TestCase("b,4^( g, b,) r", "above all 3", Description = "slur over stems up")]
    [TestCase("f4_( b f) r", "below all 3", Description = "slur under stems down")]
    public void StaccatoOfAWholeNoteFitsIntoTheStaff_Slur(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A reminder of what differs in another octave of the bar, or in the bar before
    [TestCase(@"cis4 c' r2 c1", "1 sharp, 2 natural")]
    [TestCase(@"cis1 r1 c1", "1 sharp, 0 natural", Description = "a bar later")]
    [TestCase(@"\compressMMRests { cis1 R1*3 c1 }", "1 sharp, 0 natural")]
    [TestCase(@"cis1 \break c1", "1 sharp, 1 natural, 2 F clef", Description = "on a new line")]
    [TestCase(@"cis1 \key d \minor c1", "1 sharp, 0 natural, 1 flat")]
    [TestCase(@"cis1~ cis1 c1", "1 sharp, 1 natural", Description = "after a tie")]
    [TestCase(@"<< { cis'2 c' } \\ { cis2 c } >> << { c'1 } \\ { cis1 } >>", "3 sharp, 2 natural")]
    // A note of the chord itself needs none, in whichever order they are written
    [TestCase(@"<cis c'>2 c'", "1 sharp, 0 natural")]
    [TestCase(@"<c' cis>2 cis", "1 sharp, 0 natural")]
    [TestCase(@"cis2 \clef treble c2 cis1 c1", "2 sharp, 2 natural")]
    [TestCase(@"\grace cis8 c'1 c1", "1 sharp, 2 natural")]
    [TestCase(@"beses4 bes r2", "1 double flat, 1 flat, 0 natural flat")]
    [TestCase(@"cis1 \accidentalStyle default c1 cis1", "2 sharp, 0 natural")]
    [TestCase(@"cis2 cis' c'1", "2 sharp, 1 natural")]
    public void ModernAccidentals(string notes, string expected)
    {
        string music = @"\accidentalStyle modern " + notes;
        Assert.That(Count(expected, CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // Only what the usual style would not write is in parentheses
    [TestCase(@"modern-cautionary cis4 c c' cis r1", "2 sharp, 1 natural, 0 left parenthesis")]
    [TestCase(@"modern-cautionary cis4 c' r2 c1", "1 sharp, 2 natural, 2 left parenthesis")]
    [TestCase(@"modern-cautionary cis4 c'! c'? r", "1 sharp, 2 natural, 1 left parenthesis")]
    [TestCase(@"forget cis4 cis c c!", "2 sharp, 1 natural")]
    [TestCase(@"dodecaphonic cis4 c cis2~ cis4 b, cisis cis", "3 sharp, 2 natural, 1 double sharp")]
    public void OtherStylesOfAccidentals(string notes, string expected)
    {
        string music = @"\accidentalStyle " + notes;
        Assert.That(Count(expected, CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // An accidental other than that of the key is there again, but not right after itself
    [TestCase(@"neo-modern cis4 cis d cis", "2 sharp, 0 natural, 0 left parenthesis")]
    [TestCase(@"neo-modern cis4 r cis2", "2 sharp")]
    [TestCase(@"neo-modern-cautionary cis4 d cis2", "2 sharp, 1 left parenthesis")]
    [TestCase(@"modern cis4 d cis2", "1 sharp")]
    [TestCase(@"teaching cis4 d cis cis", "2 sharp, 1 left parenthesis")]
    [TestCase(@"teaching cis2 c c1", "1 sharp, 1 natural, 0 left parenthesis")]
    [TestCase(@"teaching cis1 c1", "1 sharp, 1 natural, 1 left parenthesis")]
    public void StylesThatWriteAccidentalsAgain(string notes, string expected)
    {
        string music = @"\accidentalStyle " + notes;
        Assert.That(Count(expected, CMajor, "4/4", music), Is.EqualTo(expected));
    }

    // The notes of the other hand count too, for both of them, but not those at the same time
    [TestCase(@"\accidentalStyle piano cis'2 c'", "s2 c'2", "1 sharp, 2 natural")]
    [TestCase(@"cis'2 c'", @"\accidentalStyle piano s2 c'2", "1 sharp, 2 natural")]
    [TestCase(@"cis'2 c'", "s2 c'2", "1 sharp, 1 natural")]
    [TestCase(@"\accidentalStyle modern cis'2 r", "s2 c'2", "1 sharp, 0 natural")]
    [TestCase(
        @"\accidentalStyle piano cis'2 r",
        @"\accidentalStyle default s2 c'2",
        "1 sharp, 0 natural")]
    [TestCase(@"\accidentalStyle piano cis'1", "c'1", "1 sharp, 0 natural")]
    [TestCase(
        @"\accidentalStyle piano-cautionary cis'2 r",
        "s2 c'2",
        "1 sharp, 1 natural, 1 left parenthesis")]
    public void StyleOfAccidentalsForAPiano(string right, string left, string expected)
    {
        Assert.That(
            DrawPiano(new CountReader(expected), right, left),
            Is.EqualTo(expected));
    }

    [Test]
    public void StyleOfAccidentalsIsForItsStaff()
    {
        Assert.That(
            Count("2 sharp, 1 natural", CMajor, "4/4", @"\accidentalStyle modern cis1 c1", "cis1 c1"),
            Is.EqualTo("2 sharp, 1 natural"));
    }

    // A string is a number in a circle, farther from the note than the fingers
    [TestCase(@"c4\5 r r2", "(5) over")]
    [TestCase(@"c4_\5 r r2", "(5) under")]
    [TestCase(@"c4\10 r r2", "(10) over")]
    [TestCase(@"g4\3-1\fermata r r2", "1 (3) fermata over")]
    [TestCase(@"<c\5 e\4 g\3>4 r r2", "(4) (3) over, (5) under")]
    [TestCase(@"<c-3\5 e-2\4 g-0\3>4 r r2", "2 0 (4) (3) over, 3 (5) under")]
    [TestCase(@"<c_\5 e_\4 g^\6>4 r r2", "(6) over, (4) (5) under")]
    [TestCase(@"<< { g'4\1 r r2 } \\ { c4\9 r r2 } >>", "(1) over, (9) under")]
    [TestCase(@"c1\5~ c", "(5) over", Description = "only at the first of two tied notes")]
    public void StringsAreInCircles(string notes, string expected)
    {
        Assert.That(Draw(new StringReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Left feet are under the notes and right ones over them
    [TestCase(@"c4\lheel c\ltoe c\rheel c\rtoe",
        "U under, V under, upside-down U over, upside-down V over")]
    [TestCase(@"c4\heel c\toe c_\heel c_\toe",
        "U over, upside-down V over, U under, upside-down V under")]
    // Also those of the other voice
    [TestCase(@"<< { c'1\ltoe } \\ { c1\rheel } >>", "V under, upside-down U over")]
    [TestCase(@"<< { c'1\toe } \\ { c1\heel } >>", "U under, upside-down V over")]
    [TestCase(@"c4\thumb c-1\thumb c_\thumb r",
        "thumb over, finger 1 over, thumb over, thumb under")]
    [TestCase(@"<c\thumb g-1>4 r r2", "thumb under, finger 1 over")]
    // Where the stem is not, as an accent
    [TestCase(@"c2\espressivo c'2\espressivo", "swell under, swell over")]
    [TestCase(@"c2^\espressivo c'2_\espressivo\fermata", "swell over, swell under, fermata over")]
    [TestCase(@"c2\halfopen c_\halfopen", "cut ring over, cut ring under")]
    [TestCase(@"c4\segno\fermata c\coda-1 c\varcoda r",
        "segno over, fermata over, coda over, finger 1 over, square coda over")]
    [TestCase(@"c4\veryshortfermata c_\henzeshortfermata c\henzelongfermata r",
        "very short fermata over, Henze short fermata under, Henze long fermata over")]
    [TestCase(@"c4\varheel c_\vartoe c\heelcircle c\signumcongruentiae",
        "upside-down U over, V under, ring over, signum over")]
    [TestCase(@"<< { c'1\signumcongruentiae } \\ { c1\signumcongruentiae } >>",
        "signum under, signum over")]
    public void SignsAtNotes(string notes, string expected)
    {
        Assert.That(Draw(new DrawnSignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The fingers of the right hand are letters after the heads, unless they have a side
    [TestCase(
        @"c4\rightHandFinger 1 e\rightHandFinger 2 g\rightHandFinger 3 b\rightHandFinger 4",
        "p after, i after, m after, a after")]
    [TestCase(@"c4^\rightHandFinger 1 c_\rightHandFinger 5 r2", "p over, x under")]
    [TestCase(
        @"<c\rightHandFinger 1 e\rightHandFinger 2 g\rightHandFinger 3>4 r r2",
        "p after, i after, m after")]
    [TestCase(
        @"<c_\rightHandFinger 1 e^\rightHandFinger 2 g^\rightHandFinger 3>4 r r2",
        "p under, i over, m over")]
    // Side by side where the heads are a step apart
    [TestCase(@"<c\rightHandFinger 1 d\rightHandFinger 2>4 r r2", "p after, i after")]
    [TestCase(@"c4.\rightHandFinger 1 c8\rightHandFinger 2 r2", "p after, i after")]
    [TestCase(@"c4\rightHandFinger 1\glissando g\bendAfter -4 \rightHandFinger 2 r2",
        "p after, i after")]
    [TestCase(@"<< { b4\rightHandFinger 2 r r2 } \\ { c4\rightHandFinger 1 r r2 } >>",
        "p after, i after")]
    [TestCase(@"<< { e4\rightHandFinger 2 r r2 } \\ { d4\rightHandFinger 1 r r2 } >>",
        "i after, p after")]
    [TestCase(@"<< { e4 r r2 } \\ { d4\rightHandFinger 1 r r2 } >>", "p after")]
    [TestCase(@"<< { e4\rightHandFinger 2 r r2 } \\ { d4 r r2 } >>", "i after")]
    [TestCase(@"<< { e4\rightHandFinger 2 r r2 } \\ { e4\rightHandFinger 1 r r2 } >>",
        "i after, p after")]
    [TestCase(@"c4\rightHandFinger 1~ c r2", "p after")]
    public void FingersThatPluck(string notes, string expected)
    {
        Assert.That(Draw(new PluckReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // From the note outward: the finger, the letter and the string
    [Test]
    public void LetterIsBetweenTheFingerAndTheString()
    {
        Assert.That(
            Draw(new OverReader("letter p"), CMajor, "4/4", @"c4-1\3^\rightHandFinger 1 r r2"),
            Is.EqualTo("over all"));
    }

    // Those of grace notes are as small as their notes
    [TestCase(@"\grace c'8-1 c'4-2 r r2", "1 over, large 2 over")]
    [TestCase(@"\grace { c'16-1 d'-2 e'\3 } c'4 r r2", "1 over, 2 over, string 3 over")]
    [TestCase(@"\grace c'8_1 c'4\2 r r2", "1 under, large string 2 over")]
    [TestCase(@"\acciaccatura c'8_1 c'4 r r2", "1 under")]
    [TestCase(@"\grace <c-1 e-2>8 c'4 r r2", "1 under, 2 over")]
    [TestCase(@"\grace <c\rightHandFinger 1 e\rightHandFinger 2>8 c'4 r r2", "p beside, i beside")]
    [TestCase(@"\afterGrace c'2 { d'16-3 c'-1 } r2", "3 over, 1 over")]
    [TestCase(@"\appoggiatura { c'16_1 d'_2 } c'4 r r2", "1 under, 2 under")]
    // On the side of their voice
    [TestCase(@"<< { \grace c'8-1 c'2 } \\ { \grace e8-2 e2 } >> r2", "2 under, 1 over")]
    public void SmallNotesHaveSmallMarks(string notes, string expected)
    {
        Assert.That(Draw(new SmallMarkReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The slur is right under the heads, and the fingers are under the slur
    [Test]
    public void SlurOfGraceNotesIsOverTheirFingers()
    {
        Assert.That(
            Draw(new FingerUnderSlurReader(), CMajor, "4/4", @"\appoggiatura { c'16_1 d'_1 } c'4 r r2"),
            Is.EqualTo("under the slur"));
    }

    // Where the stem is not, as at other notes, but smaller
    [TestCase(@"\grace d8-. c'4-. r r2", "staccato in; large staccato over")]
    [TestCase(@"\grace d8-> c'4 r r2", "accent under")]
    [TestCase(@"\grace d8^> c'4 r r2", "accent over")]
    [TestCase(@"\grace { d16\turn e\upbow } c'4\trill r r2", "turn over; up over; large trill over")]
    [TestCase(@"\grace d8_\fermata c'4 r r2", "fermata under")]
    [TestCase(@"\afterGrace c'2 { d16-. e-> } r2", "staccato in; accent under")]
    // A dot is between its head and the slur, and an accent is outside
    [TestCase(@"\appoggiatura d8-. c4 r r2", "staccato in, over the slur")]
    [TestCase(@"\appoggiatura d8-> c4 r r2", "accent under, under the slur")]
    [TestCase(@"<< { \grace c'8-> c'2 } \\ { \grace e8-> e2 } >> r2", "accent under; accent over")]
    public void SmallNotesHaveSmallSigns(string notes, string expected)
    {
        Assert.That(Draw(new SmallSignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two signs that are wider than their notes have room side by side
    [Test]
    public void WideSignsOfSmallNotesAreSideBySide()
    {
        Assert.That(
            Draw(new FarApartReader(), CMajor, "4/4", @"\grace { d16\espressivo e\espressivo } c'2 r2"),
            Is.EqualTo("apart"));
    }

    // Its end is at the lowest head, and accidentals and an arpeggio are on either side of it
    [TestCase(@"c'4\bachschleifer r r2", "quarter stem down")]
    [TestCase(@"cis'4\bachschleifer r r2", "sharp")]
    public void ASlideIsInFrontOfItsNote(string notes, string next)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("schleifer")
                .Other(next)
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo("farther left"));
    }

    // In a chord its end is at the note it is written after, a third higher here; without a note of
    // its own it is at the lowest one, and in front of a grace note it is smaller
    [TestCase(@"c4\bachschleifer r r2", "0.75 staff spaces")]
    [TestCase(@"e4\bachschleifer r r2", "1.75 staff spaces")]
    [TestCase(@"<c\bachschleifer e>4 r r2", "0.75 staff spaces")]
    [TestCase(@"<c e>4\bachschleifer r r2", "0.75 staff spaces")]
    [TestCase(@"<c e\bachschleifer>4 r r2", "1.75 staff spaces")]
    [TestCase(@"\grace <c e\bachschleifer>8 d4 r r2", "1.98 staff spaces")]
    public void ASlideIsAsHighAsItsNote(string notes, string expected)
    {
        Assert.That(
            Draw(new GlyphHeightReader("schleifer"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }
}
