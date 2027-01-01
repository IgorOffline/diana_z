using NUnit.Framework;

/// <summary>How notes, chords and rests are drawn, with their accidentals</summary>
[TestFixture]
public partial class NoteDrawingTest : DrawingTest
{
    [Test]
    public void DottedNoteHasItsDotsAndItsOwnGlyph()
    {
        Assert.That(
            Count("2 dot, 1 half stem down, 1 eighth rest", CMajor, "4/4", "d2.. r8"),
            Is.EqualTo("2 dot, 1 half stem down, 1 eighth rest"));
    }

    // A tie is drawn once; the bar keeps the first sharp, and the tie carries it into the next bar
    [Test]
    public void TieIsDrawnOnce()
    {
        Assert.That(
            Count("1 tie, 1 sharp", CMajor, "4/4", "fis2 fis2~ fis2"),
            Is.EqualTo("1 tie, 1 sharp"));
    }

    // The tie leaves the next bar unsure, so what comes after it there has an accidental again
    [TestCase("fis1~ fis4 f4 f4 r4", "1 sharp, 1 natural")]
    [TestCase("fis1~ fis4 fis4 fis4 r4", "2 sharp")]
    [TestCase("fisis1~ fisis4 fis4 r2", "1 double sharp, 1 sharp")]
    public void TieLeavesTheNextBarUnsure(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FourBarsFillALine()
    {
        Assert.That(Count("2 tie", CMajor, "4/4", "d1 d1 d1 d1~ d1"), Is.EqualTo("2 tie"));
    }

    // The second half starts a line, so its accidental is written again, and so is the next one, as
    // it is after any tie from the bar before; one that is in the key needs none
    [TestCase(CMajor, @"fis1~ \break fis1", "2 sharp")]
    [TestCase(CMajor, @"fis1~ \break fis4 fis f fis", "4 sharp, 1 natural")]
    [TestCase(CMajor, "d1 d1 d1 fis1~ fis1", "2 sharp")]
    [TestCase(DMajor, @"fis1~ \break fis1", "4 sharp")]
    [TestCase(DMajor, @"f1~ \break f1", "4 sharp, 2 natural")]
    [TestCase(CMajor, @"fis1~ fis \break d", "1 sharp")]
    [TestCase(CMajor, @"fis1~ \break fis2~ fis", "2 sharp")]
    [TestCase(CMajor, @"<cis e bes>1~ \break q", "2 sharp, 2 flat")]
    public void SecondHalfOfATieStartsALineWithItsAccidental_Count(
        string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void SecondHalfOfATieStartsALineWithItsAccidental_ASharpAtALineStart()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("sharp")
                .Other("whole")
                .Build(), CMajor, "4/4", @"fis1~ \break fis1"),
            Is.EqualTo("farther left"));
    }

    [TestCase(
        @"r2 r4 fis4~ \break fis1",
        "after 0 up, after 0 up",
        Description = "broken tie before a sharp")]
    [TestCase(
        @"r2 r4 <fis ais>4~ \break q1",
        "after 2 down, after 0 down, after 2 up, after 0 up",
        Description = "broken ties before sharps")]
    public void SecondHalfOfATieEndsInFrontOfTheAccidental(string notes, string expected)
    {
        Assert.That(Draw(new OpenTieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void NoteThatGoesOnOverABarlineIsDrawnOnce()
    {
        Assert.That(
            Count("1 whole, 1 dot, 0 tie, 4 barline", CMajor, "2/4", "r4 f1. r4"),
            Is.EqualTo("1 whole, 1 dot, 0 tie, 4 barline"));
    }

    // Bars where nothing starts are as wide as others with a note as long
    [Test]
    public void BarWithoutANoteOfItsOwnHasRoom()
    {
        Assert.That(
            Draw(new BarWidthReader(), CMajor, "2/4", "r4 f1. r4"),
            Is.EqualTo("4.1 and 4.1 spaces"));
    }

    // A beam is one over the barline too, and a tuplet has one number; when a line ends there each
    // line has its own part of them
    [TestCase("r2.. d8[ d d] r4 r2", "1 beam")]
    [TestCase("r2.. d8 d d r4 r2", "1 beam")]
    [TestCase("r2. d8. d8 d16 d8 r2.", "3 beam")]
    [TestCase(@"r2. \repeat tremolo 4 { d16 f } r2.", "2 beam")]
    [TestCase(@"r2. \tuplet 3/2 { d4 d d } r2.", "1 triplet")]
    [TestCase(@"r2. \tuplet 3/2 { d2 d d } r4", "1 triplet")]
    [TestCase(@"r2.. d8[ \break d d] r4 r2", "2 beam, 2 F clef")]
    [TestCase(@"r2.. d8[ \break d16 d] r2..", "3 beam, 2 F clef")]
    [TestCase(@"r2.. r16 d16[ \break d16 d8.] r2.", "4 beam, 2 F clef")]
    [TestCase(
        @"<< { r2. \repeat tremolo 4 { d16 f } r2. } \\ { s1 \break s1 } >>",
        "4 beam, 2 F clef")]
    [TestCase(@"r2. \tuplet 3/2 { d4 d \bar """" \break d } r2.", "2 triplet, 2 F clef")]
    [TestCase(@"r2. \omit TupletNumber \tuplet 3/2 { d4 d \bar """" \break d } r2.", "0 triplet")]
    public void BeamsAndTupletsGoOnOverABarline(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A line has four bars, but it does not end under a note or rest; one for a whole bar fills it,
    // and the music may ask for the end of a line anyway
    [TestCase("r1 r1 r1 r2. d2 r2.", "1 F clef")]
    [TestCase("r1 r1 r1 r2. r2 d2.", "1 F clef")]
    [TestCase("r1 r1 r1 r2. s2 d2.", "2 F clef")]
    [TestCase("r1 r1 r1 R1 R1", "2 F clef")]
    [TestCase("r1 r1 r1 r2.. d8[ d] r2..", "1 F clef")]
    [TestCase("r1 r1 r1 r2.. d8 d r2..", "2 F clef")]
    [TestCase(@"r1 r1 r1 r2. \tuplet 3/2 { d4 r8 r8 d4 } r2.", "2 F clef")]
    [TestCase(@"<< { r1 r2. d2 r2. } \\ { s1 s1 \break s1 } >>", "2 F clef")]
    public void LineDoesNotEndUnderANoteOrBeam(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // With a ! or ? an accidental is drawn in any case, and it holds for the rest of the bar
    [TestCase(
        CMajor,
        "fis4 fis! fis? f!",
        "3 sharp, 1 natural, 1 left parenthesis, 1 right parenthesis")]
    [TestCase(DMajor, "fis!4 f fis r", "4 sharp, 1 natural, 0 left parenthesis")]
    public void AccidentalsThatAreShownInAnyCase(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("fis1~ fis!4 fis r2", "2 sharp")]
    [TestCase("<c e! g>4 q <c? e> r", "2 natural, 0 sharp")]
    [TestCase("fisis4 fis? r2", "1 natural sharp, 1 left parenthesis")]
    [TestCase(@"\grace fis?8 fis?4 fis r2", "2 sharp, 2 left parenthesis")]
    public void AccidentalShownOnATiedNote_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void AccidentalShownOnATiedNote_AParenthesisBefore()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("left parenthesis")
                .Other("natural")
                .Build(), CMajor, "4/4", "c?1"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void AccidentalShownOnATiedNote_AParenthesisAfter()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("right parenthesis")
                .Other("natural")
                .Build(), CMajor, "4/4", "c?1"),
            Is.EqualTo("farther right"));
    }

    [Test]
    public void AccidentalShownOnATiedNote_AParenthesisAndItsNote()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("right parenthesis")
                .Other("whole")
                .Build(), CMajor, "4/4", "c?1"),
            Is.EqualTo("farther left"));
    }

    // Bar 1: fis is in the key, f needs a natural once, and then fis its sharp back
    // Bar 2: the barline cancels them, so f needs its natural again
    [Test]
    public void BarlineCancelsAccidentals()
    {
        Assert.That(
            Count("2 natural, 3 sharp", DMajor, "4/4", "fis4 f4 f4 fis4 f4"),
            Is.EqualTo("2 natural, 3 sharp"));
    }

    [TestCase("bes4 bes4 b4 bes,4", "2 flat, 1 natural")]
    [TestCase("fisis4 fisis4 beses4 beses4", "1 double sharp, 1 double flat")]
    public void EachAccidentalHoldsUntilTheNextOne(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Back from two sharps or flats to one: a natural takes the other away
    [TestCase(CMajor, "fisis4 fis4 fis4 r4", "1 double sharp, 1 natural sharp, 0 sharp")]
    [TestCase(@"f \major", "beses4 bes4 bes4 r4", "1 flat, 1 double flat, 1 natural flat")]
    public void BackFromTwoSharpsOrFlatsToOne(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // A double whole note has no stem, and one may be longer than its bar
    [TestCase("4/2", @"d\breve r\breve", "1 double whole, 1 double whole rest")]
    [TestCase("4/2", @"<d f>\breve", "2 double whole head")]
    [TestCase(
        "4/4", @"d\breve r\breve", "0 whole, 1 double whole, 1 double whole rest, 0 whole rest")]
    public void DoubleWholeNoteHasNoStem_Count(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // A longa has a stem at its square head, and 256ths have six beams or flags
    [TestCase("4/1", @"d\longa r\longa", "1 longa head, 1 longa rest, 0 dot")]
    [TestCase("6/1", @"<d f>\longa.", "2 longa head, 2 dot")]
    [TestCase("4/4", @"\time 4/2 d\longa", "0 double whole, 1 longa head, 0 tie")]
    [TestCase(
        "4/4",
        "g,256 r e r <e g>",
        "1 256th stem up, 1 256th stem down, 1 256th flag down, 2 256th rest")]
    [TestCase("4/4", "e256[ e e]", "6 beam, 3 head")]
    // Written as they are without a *
    [TestCase("4/4", "d4*2/3 d d r8*2 d4", "4 quarter stem down, 1 eighth rest")]
    [TestCase("4/4", "d8*2/3 d d d2.", "1 beam, 0 triplet, 0 tie")]
    public void LongestShortestAndMultipliedNotes(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void DoubleWholeNoteHasNoStem_ADoubleWholeTremolo()
    {
        Assert.That(Draw(new TremoloReader(), CMajor, "4/2", @"a,\breve:16"), Is.EqualTo("above"));
    }

    [Test]
    public void NotesThatStartTogetherAreInOneColumn()
    {
        Assert.That(
            Draw(new ColumnReader(), CMajor, "4/4", "a2", "d4 d4"),
            Is.EqualTo("1 and 2 notes, first together: True, second: False"));
    }

    // The heads of a chord share one stem, which is a box, like the lines; its flag is a glyph
    [TestCase("<c e g>4 r4 r2", "3 head, 0 quarter stem up, 0 quarter stem down")]
    [TestCase("<b, d>8 r8 r4 r2", "2 head, 1 eighth flag up")]
    [TestCase("<e g>8 r8 r4 r2", "2 head, 1 eighth flag down")]
    [TestCase("<e g>8 <e g>8 r4 r2", "4 head, 1 beam, 0 eighth flag down")]
    [TestCase("<e g>2. r4", "2 half head, 2 dot")]
    [TestCase("<e g>1", "2 whole head")]
    public void HeadsOfAChordShareOneStem(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(DMajor, "<bes f a>1", "1 flat, 1 natural, 2 sharp")]
    [TestCase(CMajor, "<c e>2~ <c e>2", "2 tie")]
    [TestCase(CMajor, "<c e>2~ <c g>2", "1 tie")]
    [TestCase(CMajor, "r2. <c e>1 r4", "0 tie, 2 whole head")]
    public void EachNoteHasItsOwnAccidentalAndItsOwnTie_Count(
        string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void EachNoteHasItsOwnAccidentalAndItsOwnTie_TiesOfAChord()
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", "<c e>2~ <c e>2"), Is.EqualTo("down, up"));
    }

    // The ties between two chords: the lower half curve down and the upper half up, and a middle
    // one, or one alone, away from the stems; a ~ inside a chord ties only its own note
    [TestCase("<e,~ g,>2 <e, a,>", "down", Description = "alone, stems up")]
    [TestCase("<c~ e>2 <c f>", "up", Description = "alone, stems down")]
    [TestCase("<c e~>2 <d e>", "up", Description = "the upper one alone")]
    [TestCase("<e,~ g, b,~>2 <e, a, b,>", "down, up", Description = "two of three")]
    [TestCase("<c e~ g~ c'~>2 <d e g c'>", "down, up, up", Description = "three of four")]
    [TestCase("<e, g, b,>2~ <e, g, b,>", "down, down, up", Description = "all, stems up")]
    [TestCase("<c e g>2~ <c e g>", "down, up, up", Description = "all, stems down")]
    [TestCase("<c e>2~ <c g>", "up", Description = "only one comes again")]
    [TestCase("e2~ <c e>", "up", Description = "from a single note")]
    public void TiesOfChordsCurveAsAGroup(string notes, string expected)
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A tied note keeps its accidental in the next bar, and one that is not tied shows it again
    [TestCase("r2 <cis'~ e'>2 | <cis' e'>1", "1 sharp, 1 tie")]
    [TestCase("r2 <cis' e'~>2 | <cis' e'>1", "2 sharp, 1 tie")]
    public void ATieInsideAChordCarriesItsAccidentalOn(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("<c e>4 r4 r2", "below, same", Description = "a third")]
    [TestCase("<b, c>4 r4 r2", "below, right", Description = "a second, stem up")]
    [TestCase("<f g>4 r4 r2", "below, right", Description = "a second, stem down")]
    [TestCase("<a, b, c>4 r4 r2", "below, right; below, left", Description = "a cluster")]
    public void HeadsAStepApartCannotBeAboveEachOther(string notes, string expected)
    {
        Assert.That(Draw(new HeadReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Accidentals close together are next to each other, and those far apart above each other
    [TestCase("<cis eis>4 r4 r2", "apart", Description = "sharps a third apart")]
    [TestCase("<cis cis'>4 r4 r2", "in line", Description = "sharps an octave apart")]
    public void AccidentalsCloseTogetherAreNextToEachOther(string notes, string expected)
    {
        Assert.That(Draw(new SharpReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // One as high as a note, in the bass clef: G2 is on the bottom line. Whole rests hang a space
    // higher; long rests away from the lines of the staff have short ones of their own
    [TestCase("quarter rest", @"d4\rest a\rest c\rest c,\rest", "4 8 3 -4")]
    [TestCase("whole rest", @"d1\rest g,\rest", "6 2")]
    [TestCase("whole rest", @"c1\rest b\rest", "5 11 with lines at 5 11")]
    [TestCase("half rest", @"d2\rest f\rest e\rest c'\rest", "4 6 5 10 with lines at 5 10")]
    [TestCase("quarter rest", @"\clef treble b'4\rest \ottava 1 b''\rest r2", "4 4")]
    [TestCase("quarter rest", @"\transpose c d { c4\rest r r2 }", "4 4")]
    public void RestsAsHighAsNotes(string rest, string notes, string expected)
    {
        Assert.That(
            Draw(new RestHeightReader(rest), CMajor, "4/4", notes),
            Is.EqualTo(rest + ": " + expected));
    }

    // Two lines around it, unless the staff has one of them
    [TestCase(@"d\breve\rest", "4")]
    [TestCase(@"c\breve\rest", "3 with lines at 3 5")]
    [TestCase(@"a\breve\rest", "8")]
    [TestCase(@"c'\breve\rest", "10 with lines at 10 12")]
    public void DoubleWholeRestsAsHighAsNotes(string notes, string expected)
    {
        Assert.That(
            Draw(new RestHeightReader("double whole rest"), CMajor, "4/2", notes),
            Is.EqualTo("double whole rest: " + expected));
    }

    // The dot is in a space, next to a rest that is in one
    [TestCase(@"d4.\rest r8 r2", "dot: 5")]
    [TestCase(@"c4.\rest r8 r2", "dot: 3")]
    [TestCase(@"c1.\rest", "dot: 3")]
    public void DotsOfRestsAsHighAsNotes(string notes, string expected)
    {
        string meter = notes.StartsWith("c1") ? "6/4" : "4/4";
        Assert.That(Draw(new StepReader("dot"), CMajor, meter, notes), Is.EqualTo(expected));
    }

    // Where an s is there is no rest, only what else is at it; a cut one has none either
    [TestCase("d'4 s8 s8 d'4 s4 s1", "0 whole rest, 0 eighth rest, 2 quarter stem down")]
    [TestCase(@"s1\p", "0 whole rest, 1 barline")]
    [TestCase(@"s4\fermata s4^""a"" s2", "1 fermata, 1 letter a, 0 quarter rest")]
    [TestCase("s4 s1 s2.", "0 quarter rest, 0 whole rest")]
    [TestCase("d8[ s d] s8 s2", "1 beam")]
    [TestCase(@"\tuplet 3/2 { d8 s d } s2.", "1 triplet")]
    public void SpacerHasNoRest(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    private const string InTheMiddle = "in the middle of bar 2";

    [Test]
    public void RestForAWholeBarIsInItsMiddle_R1()
    {
        Assert.That(Draw(new BarRestReader(), CMajor, "4/4", "c1 R1 c1"), Is.EqualTo(InTheMiddle));
    }

    [TestCase("c1 r1 c1", "c1 c4 c c c c1", "left of the middle", Description = "r1")]
    [TestCase("c1 R1 c1", "c1 c2 c c1", InTheMiddle, Description = "R1 over half notes")]
    [TestCase(
        @"c1 R1 \clef treble c1",
        "c1 c4 c c c c1",
        "left of the middle",
        Description = "R1 before a clef")]
    public void RestForAWholeBarIsInItsMiddle_BarRestInTwoStaves(
        string upper, string lower, string expected)
    {
        Assert.That(Draw(new BarRestReader(), CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

    // Small ones, close to all that they have inside: accidentals and dots too
    [TestCase(
        @"\parenthesize d2 r", "half stem down", "half stem down", "0.2 before, 0.2 after, 0 over")]
    [TestCase(@"\parenthesize dis2 r", "sharp", "half stem down", "0.2 before, 0.2 after, 0 over")]
    [TestCase(@"\parenthesize d2. r4", "half stem down", "dot", "0.2 before, 0.2 after, 0 over")]
    [TestCase(
        @"\parenthesize <d f>2 r", "half head", "half head", "0.2 before, 0.2 after, 0.5 over")]
    [TestCase(
        @"<\parenthesize d f \parenthesize a>2 r", "half head", "half head", "0.2 before, 0.2 after, 0 over; 0.2 before, 0.2 after, 2 over")]
    [TestCase(
        @"\parenthesize r4 r r2", "quarter rest", "quarter rest", "0.2 before, 0.2 after, 0.5 over")]
    [TestCase(@"\grace \parenthesize d8 d1", "head", "head", "0.14 before, 0.14 after, 0 over")]
    [TestCase(
        @"<< { \parenthesize fis'2 r } \\ { d2 r } >>", "sharp", "half stem up", "0.2 before, 0.2 after, 0 over")]
    public void ParenthesesAreAroundTheirNote(
        string notes, string first, string last, string expected)
    {
        Assert.That(
            Draw(new ParenthesesReader.Builder()
                .First(first)
                .Last(last)
                .Build(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("d4 d d d", "2.9 spaces")]
    [TestCase(@"\parenthesize dis4 \parenthesize disis d d", "4.8 spaces")]
    public void ParenthesesMoveNotesApart(string notes, string expected)
    {
        Assert.That(
            Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
