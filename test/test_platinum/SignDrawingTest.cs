using NUnit.Framework;

/// <summary>Signs at a note, such as articulations, fingers, breath marks and arpeggios</summary>
[TestFixture]
public class SignDrawingTest : DrawingTest
{
    // \ottava 1 writes d' where d is without it; the bracket has a number at its left end and a
    // hook at its right one
    [TestCase(@"\ottava 1 c''4 d'' e'' f''", "1 8, 1 octave hook")]
    [TestCase(
        @"\ottava 1 c''4 \ottava 2 d''' \ottava 0 e \ottava -3 f,,",
        "1 8, 1 15, 1 22, 3 octave hook")]
    [TestCase(@"\ottava 1 c''4 d'' \ottava 1 e'' f''", "2 8, 2 octave hook")]
    [TestCase(@"\ottava 0 c''4 d'' e'' f''", "0 8, 0 octave hook")]
    public void OttavaMovesTheNotesAndHasABracket_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\ottava 1 d''4 e'' \ottava 0 f g",
        "over all, from note 1 to 2",
        Description = "8 over notes")]
    [TestCase(
        @"d4 \ottava 1 e''4\fermata f''\trill g''",
        "over all, from note 2 to 4",
        Description = "8 over other notes")]
    [TestCase(
        @"d4 \ottava -1 e,\f d, \ottava 0 g",
        "under all, from note 2 to 3",
        Description = "8 under notes")]
    public void OttavaMovesTheNotesAndHasABracket_Ottava(string notes, string expected)
    {
        Assert.That(Draw(new OttavaReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\ottava 1 d'4 r2.", "4 steps up")]
    [TestCase(@"\ottava 2 d''4 r2.", "4 steps up")]
    [TestCase(@"\ottava 3 d'''4 r2.", "4 steps up")]
    [TestCase(@"\ottava -1 d,4 r2.", "4 steps up")]
    [TestCase(@"\ottava -2 d,,4 r2.", "4 steps up")]
    [TestCase("d4 r2.", "4 steps up")]
    public void OttavaMovesTheNotesAndHasABracket_HeightOf(string notes, string expected)
    {
        Assert.That(Draw(new HighReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OttavaBracketIsOverGraceNotesToo()
    {
        Assert.That(
            Draw(new LeftReader("8", "head"), CMajor, "4/4", @"d2 \ottava 1 \grace c''4 d''2"),
            Is.EqualTo("same place"));
    }

    [TestCase(@"\ottava 1 d'1 d' d' d' d'", "2 8, 1 octave hook")]
    [TestCase(@"\ottava 1 d'1 d' d' d' \ottava 0 d", "1 8, 1 octave hook")]
    public void OttavaNumberIsThereAgainAtANewLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void EachStaffHasItsOwnOttava()
    {
        Assert.That(
            Count("1 8, 1 octave hook", CMajor, "4/4", @"\ottava 1 d'1", "d1"),
            Is.EqualTo("1 8, 1 octave hook"));
    }

    [Test]
    public void BreathMarkIsBetweenItsNoteAndWhatComesNext_Count()
    {
        Assert.That(
            Count("3 breath", CMajor, "4/4", @"d4 \breathe e2. \breathe d1 \breathe"),
            Is.EqualTo("3 breath"));
    }

    [Test]
    public void BreathMarkIsBetweenItsNoteAndWhatComesNext_BreathAndNote()
    {
        Assert.That(
            Draw(new LeftReader("breath", "sharp"), CMajor, "4/4", @"d4 \breathe fis r2"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void BreathMarkIsBetweenItsNoteAndWhatComesNext_NoteAndBreath()
    {
        Assert.That(
            Draw(
                new LeftReader("quarter stem down", "breath"), CMajor, "4/4", @"d4 \breathe r4 r2"),
            Is.EqualTo("farther left"));
    }

    [TestCase(@"r1 \breathe r1", "barlines after it: 3", Description = "breath and barline")]
    [TestCase(@"r1 r2 \breathe", "barlines after it: 2", Description = "breath at the end")]
    public void BreathMarkIsBetweenItsNoteAndWhatComesNext_BarlineBreath(
        string notes, string expected)
    {
        Assert.That(Draw(new BarlineReader("breath"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"r1 \breathe \clef treble r1", "farther left", Description = "breath and clef")]
    [TestCase(
        @"r2 \breathe \clef treble r2", "farther left", Description = "breath and clef in a bar")]
    public void BreathMarkIsBetweenItsNoteAndWhatComesNext_LeftBreathAndSmallGClef(
        string notes, string expected)
    {
        Assert.That(
            Draw(new LeftReader("breath", "small G clef"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [TestCase(@"r2 \breathe", "r1 r1", "1 breath")]
    [TestCase(@"r4 \breathe r4 r2", @"r2 \breathe r2", "2 breath")]
    public void OnlyItsOwnStaffHasABreathMark(string upper, string lower, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

    // A note that is cut has one, after its last piece, and one at the end of a line stays there
    [TestCase(@"r2 d1 \breathe r2", "1 breath, 1 tie")]
    [TestCase(@"r1 r1 r1 r1 \breathe r1", "1 breath, 2 F clef")]
    public void NoteThatIsCutHasOneBreathMark(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BreathMarkEndsABeamOfItsOwnStaff_CountInTwoStaves()
    {
        Assert.That(
            Count("3 beam", CMajor, "4/4", @"d8 d \breathe d d r2", "d8 d d d r2"),
            Is.EqualTo("3 beam"));
    }

    [Test]
    public void BreathMarkEndsABeamOfItsOwnStaff_Count()
    {
        Assert.That(
            Count("1 beam", CMajor, "4/4", @"d8[ d \breathe d d] r2"),
            Is.EqualTo("1 beam"));
    }

    [TestCase(@"d8 d \caesura d d r2", "1 beam, 1 caesura, 0 breath")]
    [TestCase(@"r2 d1 \caesura r2", "1 caesura, 1 tie")]
    public void TwoStrokesOfACaesuraAreInTheSamePlaces_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TwoStrokesOfACaesuraAreInTheSamePlaces_CaesuraAndNote()
    {
        Assert.That(
            Draw(new LeftReader("caesura", "sharp"), CMajor, "4/4", @"d4 \caesura fis r2"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void TwoStrokesOfACaesuraAreInTheSamePlaces_CaesuraAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("caesura"), CMajor, "4/4", @"r1 \caesura r1"),
            Is.EqualTo("barlines after it: 3"));
    }

    [Test]
    public void TwoStrokesOfACaesuraAreInTheSamePlaces_CountInTwoStaves()
    {
        Assert.That(
            Count("2 caesura", CMajor, "4/4", @"r2 \caesura r2", @"r1 \caesura"),
            Is.EqualTo("2 caesura"));
    }

    // Two voices share it, but one of each kind are side by side
    [Test]
    public void TwoVoicesShareACaesura_Count()
    {
        Assert.That(
            Count("1 caesura", CMajor, "4/4", @"<< { f2 \caesura } \\ { d2 \caesura } >> r2"),
            Is.EqualTo("1 caesura"));
    }

    [Test]
    public void TwoVoicesShareACaesura_CaesuraAndBreath()
    {
        Assert.That(
            Draw(
                new LeftReader("breath", "caesura"),
                CMajor,
                "4/4",
                @"<< { f2 \caesura } \\ { d2 \breathe } >> r2"),
            Is.EqualTo("farther left"));
    }

    // An arpeggio goes from the lowest head to the highest one, and half a space past both
    [Test]
    public void ArpeggioGoesFromTheLowestHeadToTheHighestOne_Count()
    {
        Assert.That(
            Count("1 arpeggio", CMajor, "4/4", @"<c e g>4\arpeggio <c e g> r2"),
            Is.EqualTo("1 arpeggio"));
    }

    [TestCase(@"<c e g>4\arpeggio r2.", "3 high, 3 waves, clear", Description = "arpeggio")]
    [TestCase(@"<c c''>4\arpeggio r2.", "8 high, 8 waves, clear", Description = "wide arpeggio")]
    public void ArpeggioGoesFromTheLowestHeadToTheHighestOne_Arpeggio(string notes, string expected)
    {
        Assert.That(Draw(new ArpeggioReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // An arrow takes up part of the height, and a bracket reaches past the heads, but a parenthesis
    // does not
    [TestCase(@"\arpeggioArrowUp <c e g>4\arpeggio r2.", "up 3")]
    [TestCase(@"\arpeggioArrowDown <c c''>4\arpeggio r2.", "down 8")]
    [TestCase(@"\arpeggioArrowDown c4\arpeggio r2.", "down 2")]
    [TestCase(@"\arpeggioBracket <c e g>4\arpeggio r2.", "bracket 3.4")]
    [TestCase(@"\arpeggioBracket c4\arpeggio r2.", "bracket 1.4")]
    [TestCase(@"\arpeggioParenthesis <c e g>4\arpeggio r2.", "parenthesis 2")]
    [TestCase(@"\arpeggioParenthesis c4\arpeggio r2.", "parenthesis 1.2")]
    public void ShapesOfArpeggios(string notes, string expected)
    {
        Assert.That(Draw(new ArpeggioShapeReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each of these has a wavy line, or none
    [TestCase(@"\arpeggioArrowUp <c e>4\arpeggio r2.", "1 arpeggio, 1 arrow")]
    [TestCase(@"\arpeggioBracket <c e>4\arpeggio r2.", "0 arpeggio, 1 bracket")]
    [TestCase(@"\arpeggioParenthesis <c e>4\arpeggio r2.", "0 arpeggio, 1 parenthesis")]
    // Only the first of two tied notes has one
    [TestCase(@"\arpeggioArrowUp r2 c1\arpeggio r2", "1 arpeggio, 1 arrow, 1 tie")]
    public void ShapesOfArpeggios_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"c4\arpeggio r2.", "2 high, 2 waves, clear", Description = "arpeggio of one note")]
    [TestCase(
        @"<cis eis gis b>4\arpeggio r2.",
        "4 high, 4 waves, clear",
        Description = "arpeggio and signs")]
    public void ArpeggioIsNeverShorterThanASetLength(string notes, string expected)
    {
        Assert.That(Draw(new ArpeggioReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void HeadOnTheOtherSideOfTheStemHasNoArpeggioThroughIt()
    {
        Assert.That(
            Draw(new ArpeggioReader(), CMajor, "4/4", @"r2. <d' e'>4\arpeggio"),
            Is.EqualTo("2 high, 2 waves, clear"));
    }

    // A slide ends before it, and a cut chord has it once
    [Test]
    public void SlideEndsBeforeAnArpeggio_ArpeggioAndSlide()
    {
        Assert.That(
            Draw(new ArpeggioReader(), CMajor, "4/4", @"r2. c16 d e\glissando <d f>\arpeggio"),
            Is.EqualTo("2 high, 2 waves, clear"));
    }

    [Test]
    public void SlideEndsBeforeAnArpeggio_Count()
    {
        Assert.That(
            Count("1 arpeggio, 1 tie", CMajor, "4/4", @"r2 c1\arpeggio r2"),
            Is.EqualTo("1 arpeggio, 1 tie"));
    }

    [Test]
    public void ArticulationsAreAtTheHeads_StaccatoStemUp()
    {
        Assert.That(
            Draw(new NearReader("staccato below"), CMajor, "4/4", "a,4-. r r2"),
            Is.EqualTo("3 steps below"));
    }

    [TestCase("e4-. r r2", "2 steps above", Description = "staccato, stem down")]
    [TestCase("d4-. r r2", "3 steps above", Description = "staccato on a line")]
    public void ArticulationsAreAtTheHeads_NearStaccatoAbove(string notes, string expected)
    {
        Assert.That(
            Draw(new NearReader("staccato above"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // The dot is next to the head, whichever is written first
    [Test]
    public void DotIsNextToTheHead_StaccatoAndAccent()
    {
        Assert.That(
            Draw(new NearReader("staccato above", "accent above"), CMajor, "4/4", "e4->-. r r2"),
            Is.EqualTo("2 steps above, outside"));
    }

    [TestCase("e4-> f-> a,-^ a,-_", "2 accent above, 1 marcato below, 1 portato below")]
    [TestCase("e4-- a,-! r2", "1 tenuto above, 1 wedge below")]
    public void DotIsNextToTheHead_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void DotIsNextToTheHead_PUnderAnAccent()
    {
        Assert.That(
            Draw(new UnderReader("p"), CMajor, "4/4", @"g,4\p-> r r2"),
            Is.EqualTo("under all"));
    }

    // Articulations inside a chord are where those after it are: next to all of its heads, each on
    // its own side, that of its voice, or where the stem is not
    [TestCase("<c-. e-.>4 r r2", "2 staccato above")]
    [TestCase("<c_. e-> >4-- r r2", "1 staccato below, 1 accent above, 1 tenuto above")]
    [TestCase("<e,-. g,>4 r r2", "1 staccato below")]
    [TestCase(@"\grace <c-. e>8 d4 r r2", "1 staccato below")]
    [TestCase(@"<< { <c'-. e'>4 } \\ { <c-. e>4 } >> r2.", "1 staccato above, 1 staccato below")]
    [TestCase("r2. <c-. e>2 r2.", "1 staccato above, 2 tie")]
    public void ArticulationsInsideAChord_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void ArticulationsInsideAChord_DotIsNextToTheHeads()
    {
        Assert.That(
            Draw(
                new NearReader("staccato above", "accent above"),
                CMajor,
                "4/4",
                "<c-> e-.>4 r r2"),
            Is.EqualTo("4 steps above, outside"));
    }

    // The other signs inside a chord are where those after it are as well
    [TestCase(@"<c\trill e\mordent>4 r r2", "1 trill, 1 mordent")]
    [TestCase(@"<c_\fermata e\downbow>4 r r2", "1 fermata below, 1 down bow")]
    [TestCase(@"<c e_\upbow>4\fermata r r2", "1 up bow below, 1 fermata")]
    [TestCase(@"<c\fermata e>4 q r2", "1 fermata")]
    [TestCase(@"\grace <c\trill e>8 d4 r r2", "1 trill")]
    public void SignsInsideAChord_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A fermata is over all the others, whichever way the stem goes, also on a rest
    [Test]
    public void FermataIsOverAllOtherSigns_Count()
    {
        Assert.That(
            Count("2 fermata", CMajor, "4/4", @"c4\fermata r\fermata d2"),
            Is.EqualTo("2 fermata"));
    }

    [TestCase(@"c4\fermata r r2", "over all", Description = "fermata")]
    [TestCase(@"r8\fermata d d4 r2", "over all", Description = "fermata on a rest")]
    [TestCase(@"c'4\fermata r r2", "over all", Description = "fermata on a high note")]
    [TestCase(@"g4\fermata-> r r2", "over all", Description = "fermata and accent")]
    [TestCase(@"g4( a\fermata g) r", "over all", Description = "fermata over a slur")]
    [TestCase(Triplet + @"c4 c\fermata c } r2", "over all", Description = "fermata over a 3")]
    [TestCase(@"cis'4\fermata r r2", "over all", Description = "fermata over a sharp")]
    [TestCase(@"d16 d\fermata d\fermata d\fermata d4 r2", "over all", Description = "two fermatas")]
    public void FermataIsOverAllOtherSigns_OverFermata(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("fermata"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"d16 d\verylongfermata d\verylongfermata d\verylongfermata d4 r2",
        "over all",
        Description = "long fermatas")]
    [TestCase(@"g4( a\verylongfermata g) r", "over all", Description = "long fermata over a slur")]
    public void FermataIsOverAllOtherSigns_OverLongFermata(string notes, string expected)
    {
        Assert.That(
            Draw(new OverReader("long fermata"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // A bow stroke is over all of that, and over a fermata too
    [Test]
    public void BowStrokeIsOverAllOtherSigns_Count()
    {
        Assert.That(
            Count("2 down bow, 1 up bow", CMajor, "4/4", @"c4\downbow g\upbow <c e>2\downbow"),
            Is.EqualTo("2 down bow, 1 up bow"));
    }

    [TestCase(@"c4\downbow r r2", "over all")]
    [TestCase(@"c'4\downbow r r2", "over all")]
    [TestCase(@"g4\downbow-> r r2", "over all")]
    [TestCase(@"g4\downbow( a g\downbow) r", "over all")]
    [TestCase(@"g4( a\downbow g) r", "over all")]
    [TestCase(@"c4\downbow\fermata r r2", "over all")]
    [TestCase(@"c4 c16\fermata d\downbow e\fermata\downbow f\downbow r2", "over all")]
    [TestCase(@"cis'4\downbow r r2", "over all")]
    [TestCase(@"\repeat volta 2 { c'2\downbow d\downbow }", "over all")]
    [TestCase(@"b,8 e\downbow r4 r2", "over all")]
    [TestCase(Triplet + @"c4 c\downbow c } r2", "over all")]
    public void BowStrokeIsOverAllOtherSigns_BowOver(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("down bow"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TempoIsOverABowStroke()
    {
        Assert.That(
            Draw(new OverReader("tempo quarter"), CMajor, "4/4", @"c4 \tempo 4 = 90 c'\downbow r2"),
            Is.EqualTo("over all"));
    }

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
            Draw(new HeightReader("p", "fermata below"), CMajor, "4/4", @"c4_\fermata\p r r2"),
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
            Draw(new LeftReader("schleifer", next), CMajor, "4/4", notes),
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
