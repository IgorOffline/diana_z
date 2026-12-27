using NUnit.Framework;

/// <summary>How notes, chords and rests are drawn, with their accidentals</summary>
[TestFixture]
public class NoteDrawingTest : DrawingTest
{
    // A dotted note has its dots and its own glyph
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

    // Four bars fill a line, so the tie from bar 4 to bar 5 is drawn in two halves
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

    // The second half of the tie ends in front of that accidental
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

    // A note across the barline is drawn as two tied notes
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

    // Also on a tied note, and then what comes after it needs none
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

    // Each accidental holds until the next one, and one octave does not change another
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

    // Heads a step apart cannot be above each other: one of them is across the stem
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

    // A rest for a whole bar is in the middle of it, and any other one is where it starts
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
}
