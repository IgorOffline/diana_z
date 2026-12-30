using NUnit.Framework;

/// <summary>How notes, chords and rests are drawn, with their accidentals</summary>
[TestFixture]
public class NoteDrawingTest : DrawingTest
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
            Draw(new LeftReader("sharp", "whole"), CMajor, "4/4", @"fis1~ \break fis1"),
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
    public void NoteAcrossTheBarlineIsDrawnAsTwoTiedNotes()
    {
        Assert.That(
            Count("2 half stem down, 0 whole, 1 tie", CMajor, "4/4", "r2 f1 r2"),
            Is.EqualTo("2 half stem down, 0 whole, 1 tie"));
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
            Draw(new LeftReader("left parenthesis", "natural"), CMajor, "4/4", "c?1"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void AccidentalShownOnATiedNote_AParenthesisAfter()
    {
        Assert.That(
            Draw(new LeftReader("right parenthesis", "natural"), CMajor, "4/4", "c?1"),
            Is.EqualTo("farther right"));
    }

    [Test]
    public void AccidentalShownOnATiedNote_AParenthesisAndItsNote()
    {
        Assert.That(
            Draw(new LeftReader("right parenthesis", "whole"), CMajor, "4/4", "c?1"),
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

    // A double whole note has no stem, and one that is longer than its bar is cut like others
    [TestCase("4/2", @"d\breve r\breve", "1 double whole, 1 double whole rest")]
    [TestCase("4/2", @"<d f>\breve", "2 double whole head")]
    [TestCase(
        "4/4", @"d\breve r\breve", "2 whole, 0 double whole, 0 double whole rest, 2 whole rest")]
    public void DoubleWholeNoteHasNoStem_Count(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // A longa has a stem at its square head, and 256ths have six beams or flags
    [TestCase("4/1", @"d\longa r\longa", "1 longa head, 1 longa rest, 0 dot")]
    [TestCase("6/1", @"<d f>\longa.", "2 longa head, 2 dot")]
    [TestCase("4/4", @"\time 4/2 d\longa", "2 double whole, 0 longa head, 1 tie")]
    [TestCase(
        "4/4",
        "g,256 r e r <e g>",
        "1 256th stem up, 1 256th stem down, 1 256th flag down, 2 256th rest")]
    [TestCase("4/4", "e256[ e e]", "6 beam, 3 head")]
    // Written as they are without a *
    [TestCase("4/4", "d4*2/3 d d r8*2 d4", "4 quarter stem down, 1 eighth rest")]
    [TestCase("4/4", "d8*2/3 d d d2.", "1 beam, 0 triplet, 1 tie")]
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
    [TestCase(CMajor, "r2. <c e>1 r4", "2 tie, 2 head, 2 half head")]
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
    [TestCase(@"s1\p", "0 whole rest, 2 barline")]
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
            Draw(new ParenthesesReader(first, last), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Those next to them move away
    [TestCase("d4 d d d", "2.7 spaces")]
    [TestCase(@"\parenthesize dis4 \parenthesize disis d d", "5.7 spaces")]
    public void ParenthesesMoveNotesApart(string notes, string expected)
    {
        Assert.That(
            Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Many bars in one, with their number: up to ten in signs that add up to it
    [TestCase("R1*2 c1 R1", "W | W | - | W")]
    [TestCase(@"\compressMMRests { R1 R1*2 R1*3 R1*4 }", "W | 2D | 3DW | 4L")]
    [TestCase(@"\compressMMRests { R1*7 R1*10 R1*11 R1*120 }", "7LDW | 10MD | 11= | 120=")]
    [TestCase(@"\compressEmptyMeasures R1*2 \expandEmptyMeasures R1*2", "2D | W | W")]
    // The signs of both voices, but one number
    [TestCase(@"\compressMMRests { << { R1*2 } \\ { R1*2 } >> c1 }", "2D | -")]
    [TestCase(@"\compressMMRests { << { R1*2 } \\ { c1 c } >> c1 }", "W | W | -")]
    [TestCase(@"\repeat volta 2 { \compressMMRests R1*2 } c1", "2D | -")]
    public void ManyBarsOfRestInOne(string notes, string expected)
    {
        Assert.That(Draw(new ManyRestReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each bar counts as much as the sign for one of them
    [TestCase(@"\time 3/4 \compressMMRests { R2.*5 c2. }", "5LW | -")]
    [TestCase(@"\time 4/2 \compressMMRests { R1*2 R1*4 R1*10 }", "D | 2L | 5MD")]
    public void ManyBarsOfRestInOtherMeters(string notes, string expected)
    {
        string staff = @"\new Staff { " + notes + " }";
        Assert.That(DrawScore(new ManyRestReader(), staff), Is.EqualTo(expected));
    }

    // Only where all staves rest, up to what any of them has next
    [TestCase(@"\compressMMRests R1*3 c1", "R1*3 c1", "3DW | -")]
    [TestCase("R1*3 c1", @"\compressMMRests R1*3 c1", "3DW | -")]
    [TestCase(@"\compressMMRests R1*3 c1", "c1 R1*2 c1", "W | 2D | -")]
    [TestCase(@"\compressMMRests R1*3 c1", "R1*2 c1 c", "2D | W | -")]
    [TestCase(@"\compressMMRests R1*4", "R1 R1*3", "W | 3DW")]
    [TestCase(@"\compressMMRests R1*4", @"R1*2 \bar ""||"" R1*2", "2D | 2D")]
    [TestCase(@"\compressMMRests R1*3 c1", "R1*2", "2D | W | -")]
    [TestCase(@"\compressMMRests R1*3", "c4 c c c c1 c", "W | W | W")]
    public void ManyBarsOfRestInTwoStaves(string upper, string lower, string expected)
    {
        Assert.That(
            Draw(new ManyRestReader(), CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

    [Test]
    public void ManyBarsOfRestHaveTheirMarksOverTheNumber()
    {
        Assert.That(
            Draw(
                new HeightReader("fermata", "time 3"),
                CMajor,
                "4/4",
                @"\compressMMRests R1*3\fermata"),
            Is.EqualTo("over"));
    }

    // What starts with its bar is at the start of it
    [TestCase("c4 c c c", "same place", Description = "p at R1")]
    [TestCase("cis4 c c c", "same place", Description = "p at R1 over a sharp")]
    public void WhatStartsWithABarOfRestIsAtItsStart_LeftPAndQuarterStemUpInTwoStaves(
        string lower, string expected)
    {
        Assert.That(
            Draw(new LeftReader("p", "quarter stem up"), CMajor, "4/4", @"R1\p", lower),
            Is.EqualTo(expected));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_TempoAtR1()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "quarter stem up"),
                CMajor,
                "4/4",
                @"c1 \tempo 4 = 90 R1",
                "c1 c4 c c c"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_FermataAtR1()
    {
        Assert.That(
            Draw(new LeftReader("fermata", "whole rest"), CMajor, "4/4", @"R1\fermata", "c4 c c c"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_FermataOverR1()
    {
        Assert.That(
            Draw(new OverReader("fermata"), CMajor, "4/4", @"R1\fermata"),
            Is.EqualTo("over all"));
    }

    // Heads of other shapes have stems and flags of their own, as no glyph has them all
    [TestCase(@"\xNotesOn c4 d8 r r2", "2 cross, 1 eighth flag down, 0 quarter stem up")]
    [TestCase(@"\xNotesOn c2 d4. e8", "1 hollow cross, 2 cross, 1 dot, 0 half stem up")]
    [TestCase(@"\xNotesOn c1", "1 hollow cross, 0 cross, 0 whole")]
    [TestCase(@"\harmonicsOn c4 r d2", "2 diamond, 0 half stem up")]
    [TestCase(@"\harmonicsOn c1", "1 whole diamond, 0 whole")]
    [TestCase(@"<c g\harmonic>4 c\harmonic c2", "1 head, 2 diamond, 1 half stem up")]
    [TestCase(@"\xNotesOn c8 d e <f a> r2", "5 cross, 1 beam, 0 head")]
    [TestCase(
        @"\xNote c4 d <\xNote c g>2",
        "1 cross, 1 hollow cross, 1 quarter stem down, 1 half head")]
    [TestCase(@"<\xNote c g>4 q <c g> r", "2 cross, 4 head")]
    // The head of each piece of a note that is cut at a barline is the same
    [TestCase(@"\xNotesOn r2. c2", "2 cross, 1 tie")]
    [TestCase(@"\xNotesOn \grace d8 c4 r2.", "2 cross, 1 eighth flag up")]
    public void HeadsOfOtherShapes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two voices share a head only if it has the same shape in both
    [TestCase(@"\xNotesOn e4", "1 quarter stem up, 1 cross", "beside")]
    [TestCase(@"\harmonicsOn e4", "1 quarter stem up, 1 diamond", "beside")]
    [TestCase(@"\xNotesOn e4", "2 cross", "same place")]
    public void HeadsOfTwoVoicesOnOneLine(string lower, string count, string expected)
    {
        string upper = count == "2 cross" ? @"\xNotesOn e4" : "e4";
        string notes = "<< { " + upper + @" } \\ { " + lower + " } >> r2.";
        Assert.That(Count(count, CMajor, "4/4", notes), Is.EqualTo(count));
        Assert.That(Draw(new TwoHeadsReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Heads, stems, flags, dots, accidentals, ledger lines and rests are gone, but not what is at
    // the notes
    [TestCase(@"\hideNotes d4 r8 cis8 d4. e8", "0 quarter stem down, 0 eighth rest, 0 dot, 0 sharp")]
    [TestCase(@"\hideNotes <c e>4 d4:16 r2", "0 head, 0 half rest")]
    [TestCase(@"d4 \hideNotes d \unHideNotes d d", "3 quarter stem down")]
    [TestCase(@"\hideNotes d4\p d\fermata d2~ d1", "1 p, 1 fermata, 1 tie, 0 half stem down")]
    [TestCase(@"\hideNotes \grace e8 d4 r2.", "0 eighth flag up, 0 head")]
    // Each piece of a note that is cut at a barline is hidden, but not the tie
    [TestCase(@"r2. \hideNotes d2 \unHideNotes r2.", "1 tie, 0 quarter stem down")]
    // A rest for a whole bar is still there
    [TestCase(@"\hideNotes R1", "1 whole rest")]
    // The beam stays while one of its notes can be seen
    [TestCase(@"d8 \hideNotes e f \unHideNotes e r2", "2 head, 1 beam")]
    [TestCase(@"\hideNotes d8 e \unHideNotes f e r2", "2 head, 1 beam")]
    [TestCase(@"\hideNotes d8 e f e r2", "0 head, 0 beam")]
    public void HiddenNotesAreNotDrawn(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The last note is as far from the first one when those between them are hidden
    [TestCase(@"g4 cis8 <d a> r4 g", "2675")]
    [TestCase(@"g4 \hideNotes cis8 <d a> r4 \unHideNotes g", "2675")]
    public void HiddenNotesTakeTheirRoom(string notes, string expected)
    {
        Assert.That(
            Draw(new NoteRoomReader("quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Only the head or the rest itself is gone
    [TestCase(
        @"\hide cis4. \hide d8 \hide r4. \hide r8",
        "1 sharp, 2 dot, 1 eighth flag down, 2 stem")]
    [TestCase(@"<\hide c g>4 q r2", "2 head, 1 half rest, 2 stem")]
    [TestCase(
        @"\hide c,4 d2.",
        "1 half stem down, 1 quarter stem down, 1 stem, 2 ledger line, 1 tie")]
    [TestCase(@"\hide c8[ d] r4 r2", "1 head, 1 half rest, 1 quarter rest, 2 stem, 1 beam")]
    [TestCase(@"\hide d4-. \hide d\p \hide d2~ d1", "1 p, 1 staccato above, 3 stem, 1 tie")]
    [TestCase(
        @"\grace \hide d8 c4 r2.",
        "1 quarter stem up, 1 eighth flag up at 70%, 1 half rest, 1 quarter rest")]
    public void HiddenHeadsLeaveTheRest(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"g4 \hide cis8 \hide <d a> \hide r4 g", "2675")]
    public void HiddenHeadsTakeTheirRoom(string notes, string expected)
    {
        Assert.That(
            Draw(new NoteRoomReader("quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Heads, rests and signs are smaller, but stems are as long and as thick as others
    [TestCase(
        @"\tiny cis4. r8 r4. d8",
        "2 head at 79%, 1 sharp at 79%, 2 dot at 79%, 1 eighth flag down at 79%, 1"
            + " quarter rest at 79%, 1 eighth rest at 79%, 2 stem")]
    [TestCase(
        @"\teeny d4 \small d \large d \huge d",
        "1 head at 71%, 1 head at 89%, 1 head at 112%, 1 head at 126%, 4 stem")]
    [TestCase(
        @"\once \tiny d4 d2.",
        "1 head at 79%, 1 half stem down, 1 quarter stem down, 1 stem, 1 tie")]
    [TestCase(
        @"\tiny d8 e r4 r2",
        "2 head at 79%, 1 half rest at 79%, 1 quarter rest at 79%, 2 stem, 1 beam")]
    [TestCase(
        @"\tiny \tuplet 3/2 { d4 e f } r2",
        "3 head at 79%, 1 half rest at 79%, 1 triplet at 79%, 5 stem")]
    [TestCase(
        @"\tiny d4-. d\p d2\fermata",
        "2 head at 79%, 1 half head at 79%, 1 p at 79%, 1 staccato above at 79%, 1"
            + " fermata at 79%, 3 stem")]
    [TestCase(@"\tiny <d f>4\arpeggio c,2.", "3 head at 79%, 1 half head at 79%, 3 stem, 1 tie")]
    [TestCase(@"\tiny R1", "1 whole rest at 79%")]
    [TestCase(
        @"<< { \tiny b4 c' } \\ { g,4 a, } >> r2",
        "2 head at 79%, 2 quarter stem down, 1 half rest, 2 stem")]
    public void SmallAndLargeNotes(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A flag or a beam is where the stem would end
    [TestCase(@"\omit Stem d4 d8 r d2", "2 head, 1 half head, 1 eighth flag down, 1 eighth rest")]
    [TestCase(@"\omit Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 1 beam")]
    [TestCase(@"\omit Flag d8 r d16 r8. r2", "2 head, 1 dot, 1 half rest, 2 eighth rest, 2 stem")]
    [TestCase(@"\omit Dots d4. r4. r4", "1 quarter stem down, 2 quarter rest, 1 eighth rest")]
    [TestCase(
        @"\omit Accidental cis4 dis! eis? r",
        "1 quarter stem up, 2 quarter stem down, 1 sharp, 1 quarter rest")]
    [TestCase(
        @"\omit TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 2 stem")]
    [TestCase(
        @"\omit TupletBracket \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 1 triplet")]
    [TestCase(
        @"\omit TupletBracket \omit TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest")]
    [TestCase(
        @"\once \omit TupletNumber \tuplet 3/2 { d8 e f } \tuplet 3/2 { d e f } r2",
        "6 head, 1 half rest, 1 triplet, 6 stem, 2 beam")]
    [TestCase(@"\omit NoteHead d4. e8 c,2", "1 dot, 1 eighth flag down, 3 stem")]
    [TestCase(@"\omit Rest r4 d d r", "2 quarter stem down")]
    [TestCase(
        @"\omit Beam d8 e r4 \undo \omit Beam d8 e r4",
        "4 head, 2 quarter rest, 4 stem, 1 beam")]
    [TestCase(@"\omit Tie d2~ d", "2 half stem down")]
    [TestCase(@"\omit Slur d2( d)", "2 half stem down")]
    [TestCase(@"\omit Script d4-. d\fermata d2", "1 half stem down, 2 quarter stem down")]
    [TestCase(@"\omit Fingering d2-. d-1", "2 half stem down, 1 staccato above")]
    [TestCase(@"\omit DynamicText d2\p \once \hide BreathingSign d\breathe", "2 half stem down")]
    public void SignsThatAreLeftOut(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Hidden ones are not drawn either, but the first stem hides its beams too
    [TestCase(@"\hide Stem d4 d8 r d2", "2 head, 1 half head, 1 eighth rest")]
    [TestCase(@"\hide Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest")]
    [TestCase(@"\once \hide Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 1 stem")]
    [TestCase(
        @"d8 \once \hide Stem e r4 r2",
        "2 head, 1 half rest, 1 quarter rest, 1 stem, 1 beam")]
    [TestCase(@"\hide Flag d8 r d16 r8. r2", "2 head, 1 dot, 1 half rest, 2 eighth rest, 2 stem")]
    [TestCase(@"\hide Dots d4. r4. r4", "1 quarter stem down, 2 quarter rest, 1 eighth rest")]
    [TestCase(
        @"\hide Accidental cis4 dis r2",
        "1 quarter stem up, 1 quarter stem down, 1 half rest")]
    [TestCase(
        @"\hide TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 2 stem")]
    [TestCase(
        @"\hide TupletBracket \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 1 triplet")]
    [TestCase(@"\hide NoteHead d4. e8 d2", "1 dot, 1 eighth flag down, 3 stem")]
    [TestCase(@"\hide Rest r4 d d r", "2 quarter stem down")]
    [TestCase(@"\hide Beam d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 2 stem")]
    [TestCase(@"\once \hide Tie d4~ d~ d2", "1 half stem down, 2 quarter stem down, 1 tie")]
    [TestCase(@"\hide Slur \hide Hairpin d2(\< d)\!", "2 half stem down")]
    [TestCase(@"\hide Script d4-. d\fermata d2", "1 half stem down, 2 quarter stem down")]
    [TestCase(
        @"\hide Fingering \hide DynamicText d2-.\p d-1",
        "2 half stem down, 1 staccato above")]
    public void SignsThatAreHidden(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each quarter of a \tupletSpan 4 has a number of its own
    [TestCase(@"\tupletSpan 4 \tuplet 3/2 { d8 e f d e f } r2", "2 triplet")]
    [TestCase(@"\tupletSpan 2 \tuplet 3/2 { d8 e f d e f } r2", "1 triplet")]
    public void TupletSpan(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Slashes are hollow from a half on, and have no accidentals
    [TestCase(@"\improvisationOn d4 d8 r d2", "2 slash head, 1 hollow slash head, 0 head, 0 dot")]
    [TestCase(@"\improvisationOn cis1", "1 hollow slash head, 0 whole, 0 sharp")]
    [TestCase(@"\improvisationOn <d fis>4 d8 d r2", "4 slash head, 1 beam, 0 sharp")]
    [TestCase(@"\improvisationOn r2. d2", "2 slash head, 1 tie")]
    [TestCase(@"\improvisationOn \grace d8 d4 r2.", "2 slash head, 1 eighth flag up")]
    // The next note has its own accidental, as nobody saw that of the slash
    [TestCase(@"\improvisationOn cis4 \improvisationOff cis cis r", "1 slash head, 1 sharp")]
    [TestCase(@"\improvisationOn cis4 \improvisationOff c r2", "1 slash head, 0 natural")]
    public void SlashesForARhythm(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They are twice as high as other heads
    [TestCase(@"\improvisationOn e4-. d d2", "staccato above", "2 high, staccato above over it")]
    [TestCase(@"\improvisationOn a4-> d d2", "accent above", "2 high, accent above over it")]
    public void SlashesHaveRoomForSigns(string notes, string sign, string expected)
    {
        Assert.That(Draw(new SlashReader(sign), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The second note of a trill is a small head after its note, dots and flag
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 1")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan e d2.\stopTrillSpan", "natural 5 after 1")]
    [TestCase(@"\pitchedTrill d4.\startTrillSpan fis e8\stopTrillSpan d2", "sharp 6 after 1")]
    [TestCase(@"\pitchedTrill c8\startTrillSpan d d4.\stopTrillSpan d2", "natural 4 after 1")]
    [TestCase(@"\pitchedTrill <d f>4\startTrillSpan g e2.\stopTrillSpan", "natural 7 after 2")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan c'' d2.\stopTrillSpan", "natural 17 after 1")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan cis d2.\stopTrillSpan", "sharp 3 after 1")]
    [TestCase(
        @"\afterGrace \pitchedTrill d2\startTrillSpan ees { c16 d } e2\stopTrillSpan",
        "flat 5 after 1")]
    [TestCase(
        @"\pitchedTrill \parenthesize d4\startTrillSpan ees d2.\stopTrillSpan",
        "flat 5 after 1")]
    public void SecondNoteOfATrillIsASmallHeadInParentheses(string notes, string expected)
    {
        Assert.That(Draw(new TrillHeadReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Its accidental is left out only after the same sharp or flat in the bar, and it holds for the
    // notes after it
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "5 after 2")]
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan ees! d2\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan e d2\stopTrillSpan", "natural 5 after 2")]
    [TestCase(@"ees1 \pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"ees'4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"\pitchedTrill <d ees>4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 2")]
    [TestCase(
        @"\pitchedTrill d4\startTrillSpan ees \pitchedTrill d\stopTrillSpan\startTrillSpan ees"
            + @" d2\stopTrillSpan",
        "flat 5 after 1; 5 after 2")]
    [TestCase(@"ees1~ ees4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "flat 5 after 3")]
    [TestCase(
        @"<< { d4 e2. } \\ { ees,4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan } >>",
        "flat 5 after 4")]
    public void SecondNoteOfATrillHasItsAccidental(string notes, string expected)
    {
        Assert.That(Draw(new TrillHeadReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d4\stopTrillSpan ees2", "1 flat, 0 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d4\stopTrillSpan e2", "1 flat, 1 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan ees1", "2 flat, 0 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan e d4\stopTrillSpan ees2", "1 flat, 1 natural")]
    [TestCase(
        @"<< { r4 c' ees2 } \\ { \pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan } >>",
        "1 flat, 0 natural")]
    // Its own note counts more
    [TestCase(@"\pitchedTrill ees4\startTrillSpan e d4\stopTrillSpan e2", "1 flat, 2 natural")]
    [TestCase(@"\pitchedTrill ees4\startTrillSpan e d4\stopTrillSpan ees2", "1 flat, 1 natural")]
    public void SecondNoteOfATrillCountsForTheNotesAfterIt(string notes, string expected)
    {
        Assert.That(
            Draw(new CountReader("0 flat, 0 natural"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
