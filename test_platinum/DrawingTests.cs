using System.Collections.Generic;
using NUnit.Framework;

/// <summary>What is in the picture of some music, and where</summary>
[TestFixture]
public class DrawingTests : BatchedTests
{
    private readonly LunaMusic music = new LunaMusic();

    private const string CMajor = @"c \major";

    private const string DMajor = @"d \major";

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

    // The pedal is under everything else, and all of its signs in a line are equally low
    [Test]
    public void PedalIsUnderEverythingElse_Count()
    {
        Assert.That(
            Count(
                "2 pedal, 2 star",
                CMajor,
                "4/4",
                @"c4\sustainOn d e\sustainOff\sustainOn f\sustainOff"),
            Is.EqualTo("2 pedal, 2 star"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalUnderAStem()
    {
        Assert.That(
            Draw(new UnderReader("pedal"), CMajor, "4/4", @"d8\sustainOn r r4 r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalUnderAP()
    {
        Assert.That(
            Draw(new HeightReader("pedal", "p"), CMajor, "4/4", @"c4\p\sustainOn r r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalUnderWords()
    {
        Assert.That(
            Draw(new HeightReader("pedal", "letter a"), CMajor, "4/4", @"c4_""a""\sustainOn r r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalAndStar()
    {
        Assert.That(
            Draw(
                new HeightReader("pedal", "star"),
                CMajor,
                "4/4",
                @"c,,4\sustainOn r r c'\sustainOff"),
            Is.EqualTo("same height"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_StarBeforeAPedal()
    {
        Assert.That(
            Draw(
                new LeftReader("star", "pedal"),
                CMajor,
                "4/4",
                @"c4\sustainOn r c\sustainOff\sustainOn r"),
            Is.EqualTo("farther right"));
    }

    // The words for the left pedal; where it goes up and down again it stays soft
    [TestCase(@"c4\unaCorda d e\treCorde\unaCorda f", "1 letter u, 0 letter t")]
    [TestCase(@"c4\unaCorda d e f\treCorde", "1 letter u, 1 letter t")]
    [TestCase(@"c4\unaCorda d e f\unaCorda", "2 letter u, 0 letter t")]
    public void WordsForTheLeftPedal_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WordsForTheLeftPedal_UnaCordaUnderALowNote()
    {
        Assert.That(
            Draw(new UnderReader("letter u"), CMajor, "4/4", @"d8\unaCorda r r4 r2"),
            Is.EqualTo("under all"));
    }

    [Test]
    public void WordsForTheLeftPedal_UnaCordaUnderAPedal()
    {
        Assert.That(
            Draw(
                new HeightReader("letter u", "pedal"),
                CMajor,
                "4/4",
                @"c4\sustainOn\unaCorda r r2"),
            Is.EqualTo("under"));
    }

    [TestCase(@"c4\unaCorda c\treCorde r2", "under", Description = "una corda and tre corde")]
    [TestCase(
        @"c1\unaCorda c c\treCorde",
        "same height",
        Description = "una corda and a later tre corde")]
    public void WordsForTheLeftPedal_HeightLetterTAndLetterU(string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader("letter t", "letter u"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // They do not move the notes
    [Test]
    public void PedalSignsDoNotMoveTheNotes_NotesOverUnaCorda()
    {
        Assert.That(
            Draw(new DistanceReader(), CMajor, "4/4", @"d4\unaCorda d\treCorde r2"),
            Is.EqualTo("2.7 spaces"));
    }

    [Test]
    public void PedalSignsDoNotMoveTheNotes_TreCordeAtTheEnd()
    {
        Assert.That(
            Draw(new BarlineReader("letter e"), CMajor, "4/4", @"c4\unaCorda r r d\treCorde"),
            Is.EqualTo("barlines after it: 2"));
    }

    // The bracket for the middle pedal ends where the note starts at which the pedal goes up, and
    // has a peak where it goes down again
    [TestCase(
        @"d4\sostenutoOn d\sostenutoOff d r",
        "S note line hook note note",
        Description = "Sost. Ped.")]
    [TestCase(
        @"d4\sostenutoOn d d\sostenutoOff\sostenutoOn d\sostenutoOff",
        "S note note line peak note line hook note",
        Description = "Sost. Ped. again")]
    [TestCase(
        @"d4\sostenutoOn d\sostenutoOff d\sostenutoOn d\sostenutoOff",
        "S note line hook note S note line hook note",
        Description = "two Sost. Ped.")]
    [TestCase(
        @"d4 d d\sostenutoOn r",
        "note S note note line hook",
        Description = "Sost. Ped. without an end")]
    [TestCase(
        @"d4\sostenutoOn r d\sostenutoOn r",
        "S note S note line hook",
        Description = "Sost. Ped. twice")]
    public void BracketForTheMiddlePedal_Pedal(string notes, string expected)
    {
        Assert.That(Draw(new PedalReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BracketForTheMiddlePedal_SostPedUnderAPedal()
    {
        Assert.That(
            Draw(
                new HeightReader("letter S", "pedal"),
                CMajor,
                "4/4",
                @"c4\sustainOn\sostenutoOn r r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void BracketForTheMiddlePedal_SostPedUnderUnaCorda()
    {
        Assert.That(
            Draw(
                new HeightReader("letter S", "letter u"),
                CMajor,
                "4/4",
                @"c4\unaCorda\sostenutoOn r r2"),
            Is.EqualTo("under"));
    }

    // It goes on in the next line, but has its words only once
    [TestCase(@"c1\sostenutoOn \break c\sostenutoOff c", "1 letter S, 2 pedal line, 1 octave hook")]
    [TestCase(
        @"c1\sostenutoOn \break c \break c\sostenutoOff",
        "1 letter S, 3 pedal line, 1 octave hook")]
    public void PedalBracketGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // The key is on every staff of every line: here two lines of two staves
    [Test]
    public void KeyIsOnEveryStaffOfEveryLine_CountInTwoStaves()
    {
        Assert.That(
            Count("8 sharp", DMajor, "4/4", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1"),
            Is.EqualTo("8 sharp"));
    }

    [Test]
    public void KeyIsOnEveryStaffOfEveryLine_Count()
    {
        Assert.That(Count("1 flat", @"f \major", "4/4", "d1"), Is.EqualTo("1 flat"));
    }

    // The time is on every staff of the first line only
    [Test]
    public void TimeIsOnEveryStaffOfTheFirstLineOnly()
    {
        Assert.That(
            Count("2 common time", CMajor, "4/4", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1"),
            Is.EqualTo("2 common time"));
    }

    // 4/4 is a C and 2/2 one with a line through it, but no other time is
    [TestCase("4/4", "r1", "1 common time, 0 cut time, 0 digit 4")]
    [TestCase("2/2", "r1", "1 cut time, 0 common time, 0 digit 2")]
    [TestCase("8/8", "r1", "2 digit 8, 0 common time")]
    [TestCase("4/2", "r1 r1", "1 digit 4, 1 digit 2, 0 cut time")]
    [TestCase("12/8", "r1.", "1 digit 1, 1 digit 2, 1 digit 8")]
    public void TimeSignaturesWithASignOfTheirOwn_Count(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void TimeSignaturesWithASignOfTheirOwn_CommonTimeAndNote()
    {
        Assert.That(
            Draw(new LeftReader("common time", "whole"), CMajor, "4/4", "d1"),
            Is.EqualTo("farther left"));
    }

    // A pickup is in front of the four bars of the first line, so these take one line, and then
    // two; the music ends with two barlines
    [TestCase("r4 r1 r1 r1 r1", "2 sharp, 6 barline")]
    [TestCase("r4 r1 r1 r1 r1 r1", "4 sharp, 7 barline")]
    public void PickupIsInFrontOfTheFourBarsOfTheFirstLine(string notes, string expected)
    {
        Assert.That(Count(expected, DMajor, @"4/4 \partial 4", notes), Is.EqualTo(expected));
    }

    // The barline after the pickup ends its accidentals
    [TestCase("fis4 fis4 r2.", "2 sharp")]
    [TestCase("d4 d1", "1 whole, 1 quarter stem down, 0 tie")]
    public void BarlineAfterThePickupEndsItsAccidentals(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, @"4/4 \partial 4", notes), Is.EqualTo(expected));
    }

    // Each clef on its line, middle C where it belongs, and the sharps and flats of the keys
    [TestCase("Treble", "G clef: 2", "-2")]
    [TestCase("French", "G clef: 0", "-4")]
    [TestCase("Soprano", "C clef: 0", "0")]
    [TestCase("Mezzo_Soprano", "C clef: 2", "2")]
    [TestCase("Alto", "C clef: 4", "4")]
    [TestCase("Tenor", "C clef: 6", "6")]
    [TestCase("Baritone", "C clef: 8", "8")]
    [TestCase("F_Baritone", "F clef: 4", "8")]
    [TestCase("Subbass", "F clef: 8", "12")]
    [TestCase("Bass", "F clef: 6", "10")]
    public void ClefAndMiddleCOnTheirLines(string clef, string itself, string middleC)
    {
        string name = itself.Split(':')[0];
        IDrawingReader reader = new StepReader(name, "whole");

        string steps = DrawInClefs(reader, new[] { clef }, CMajor, "4/4", "c'1");

        Assert.That(steps, Is.EqualTo(itself + ", whole: " + middleC));
    }

    [TestCase("Treble", "8 5 9 6 3 7 4")]
    [TestCase("French", "6 3 7 4 1 5 2")]
    [TestCase("Soprano", "3 0 4 1 5 2 6")]
    [TestCase("Mezzo_Soprano", "5 2 6 3 0 4 1")]
    [TestCase("Alto", "7 4 8 5 2 6 3")]
    [TestCase("Tenor", "2 6 3 7 4 8 5")]
    [TestCase("Baritone", "4 1 5 2 6 3 7")]
    [TestCase("F_Baritone", "4 1 5 2 6 3 7")]
    [TestCase("Subbass", "8 5 9 6 3 7 4")]
    [TestCase("Bass", "6 3 7 4 1 5 2")]
    public void SharpsOfAKeyInEachClef(string clef, string sharps)
    {
        IDrawingReader reader = new StepReader("sharp");

        string steps = DrawInClefs(reader, new[] { clef }, @"cis \major", "4/4", "r1");

        Assert.That(steps, Is.EqualTo("sharp: " + sharps));
    }

    [TestCase("Treble", "4 7 3 6 2 5 1")]
    [TestCase("French", "2 5 1 4 0 3 -1")]
    [TestCase("Soprano", "6 2 5 1 4 0 3")]
    [TestCase("Mezzo_Soprano", "1 4 0 3 6 2 5")]
    [TestCase("Alto", "3 6 2 5 1 4 0")]
    [TestCase("Tenor", "5 8 4 7 3 6 2")]
    [TestCase("Baritone", "0 3 -1 2 5 1 4")]
    [TestCase("F_Baritone", "0 3 -1 2 5 1 4")]
    [TestCase("Subbass", "4 7 3 6 2 5 1")]
    [TestCase("Bass", "2 5 1 4 0 3 -1")]
    public void FlatsOfAKeyInEachClef(string clef, string flats)
    {
        IDrawingReader reader = new StepReader("flat");

        string steps = DrawInClefs(reader, new[] { clef }, @"ces \major", "4/4", "r1");

        Assert.That(steps, Is.EqualTo("flat: " + flats));
    }

    // The same note has its stem up in a high clef and down in a low one
    [Test]
    public void SameNoteHasItsStemUpInAHighClefAndDownInALowOne()
    {
        Assert.That(
            DrawInClefs(
                new CountReader("1 G clef, 1 F clef, 1 quarter stem up, 1 quarter stem down"),
                new[] { "Treble", "Bass" },
                CMajor,
                "4/4",
                "c'4 r r2",
                "c'4 r r2"),
            Is.EqualTo("1 G clef, 1 F clef, 1 quarter stem up, 1 quarter stem down"));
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

    [Test]
    public void KeyWithFlats()
    {
        Assert.That(
            Count("2 flat", @"bes \major", "4/4", "bes4 ees4 bes4 ees4"),
            Is.EqualTo("2 flat"));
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

    // Not from flats to sharps
    [Test]
    public void NoNaturalsFromFlatsToSharps()
    {
        Assert.That(
            Count("1 double flat, 1 sharp", CMajor, "4/4", "feses4 fis4 r2"),
            Is.EqualTo("1 double flat, 1 sharp"));
    }

    // Where the key changes, naturals cancel only what the new one does not have
    [TestCase(CMajor, @"r1 \key d \major r1", "2 sharp, 0 natural")]
    [TestCase(DMajor, @"r1 \key g \major r1", "3 sharp, 1 natural")]
    [TestCase(DMajor, @"r1 \key f \major r1", "2 sharp, 2 natural, 1 flat")]
    [TestCase(DMajor, @"r1 \key a \minor r1", "2 sharp, 2 natural")]
    [TestCase(@"cis \major", @"r1 \key ces \major r1", "7 sharp, 7 natural, 7 flat")]
    public void WhereTheKeyChangesNaturalsCancelOnlyWhatIsGone(
        string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // The same key is drawn again, but nothing of C major can be
    [TestCase(DMajor, @"r1 \key b \minor r1", "4 sharp, 0 natural")]
    [TestCase(CMajor, @"r1 \key a \minor r1", "0 sharp, 0 natural, 0 flat")]
    public void SameKeyIsDrawnAgain(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // The naturals are where the sharps and flats are
    [TestCase(
        @"a \major", @"r1 \key g \major r1", "natural: 5 9", Description = "naturals for sharps")]
    [TestCase(
        @"ees \major",
        @"r1 \key c \major r1",
        "natural: 4 7 3",
        Description = "naturals for flats")]
    public void NaturalsAreWhereTheSharpsAndFlatsAre(string key, string notes, string expected)
    {
        Assert.That(
            DrawInClefs(new StepReader("natural"), new[] { "Treble" }, key, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Only in the staff that it is written in, though both have room for it
    [Test]
    public void NewKeyIsOnlyInTheStaffThatItIsWrittenIn_CountInTwoStaves()
    {
        Assert.That(
            Count("1 sharp", CMajor, "4/4", @"r1 \key g \major r1", "r1 r1"),
            Is.EqualTo("1 sharp"));
    }

    [Test]
    public void NewKeyIsOnlyInTheStaffThatItIsWrittenIn_ColumnsAfterAChangeOfKey()
    {
        Assert.That(
            Draw(new ColumnReader(), CMajor, "4/4", @"r2 \key g \major a2", "d4 r d4 r"),
            Is.EqualTo("1 and 2 notes, first together: False, second: True"));
    }

    // At a line break it is at the end of the line, and then as the key of the next one
    [TestCase(CMajor, @"r1 r1 r1 r1 \key g \major r1", "2 sharp")]
    [TestCase(DMajor, @"r1 r1 r1 r1 \key c \major r1", "2 sharp, 2 natural")]
    public void NewKeyAtALineBreakIsAtTheEndOfTheLineToo(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // What starts the music is not a change
    [TestCase("4/4", @"\key d \major r1", "2 sharp")]
    [TestCase(@"4/4 \partial 4", @"\key d \major r4 r1", "2 sharp")]
    public void KeyThatStartsTheMusicIsNotAChange(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // Past seven the first ones become double, and they are after the plain ones
    [Test]
    public void KeysWithMoreThanSevenSharpsOrFlats_AKeyWithADoubleSharp()
    {
        Assert.That(
            DrawInClefs(
                new StepReader("sharp", "double sharp"),
                new[] { "Treble" },
                @"gis \major",
                "4/4",
                "r1"),
            Is.EqualTo("sharp: 5 9 6 3 7 4, double sharp: 8"));
    }

    [Test]
    public void KeysWithMoreThanSevenSharpsOrFlats_AKeyWithADoubleFlat()
    {
        Assert.That(
            DrawInClefs(
                new StepReader("flat", "double flat"),
                new[] { "Treble" },
                @"fes \major",
                "4/4",
                "r1"),
            Is.EqualTo("flat: 7 3 6 2 5 1, double flat: 4"));
    }

    [Test]
    public void KeysWithMoreThanSevenSharpsOrFlats_ADoubleSharpAndThePlainOnes()
    {
        Assert.That(
            Draw(new LeftReader("sharp", "double sharp"), @"gis \major", "4/4", "r1"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void KeysWithMoreThanSevenSharpsOrFlats_Count()
    {
        Assert.That(
            Count("14 double sharp, 0 sharp", @"cisis \major", "4/4", "r1 r1 r1 r1 r1"),
            Is.EqualTo("14 double sharp, 0 sharp"));
    }

    // A sharp that becomes double needs no natural before it, but a double one that becomes plain
    // does
    [TestCase(@"cis \major", @"r1 \key gis \major r1", "13 sharp, 1 double sharp, 0 natural")]
    [TestCase(@"gis \major", @"r1 \key cis \major r1", "13 sharp, 1 double sharp, 1 natural")]
    [TestCase(
        @"gis \major",
        @"r1 \key fes \major r1",
        "6 sharp, 1 double sharp, 1 double flat, 6 flat, 7 natural")]
    public void SharpThatBecomesDoubleNeedsNoNaturalBeforeIt(
        string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // Its notes have no accidentals, and those that are only sharp have a natural in front
    [Test]
    public void NotesInAKeyWithDoubleSharps()
    {
        Assert.That(
            Count(
                "1 double sharp, 1 natural sharp, 1 natural",
                @"gis \major",
                "4/4",
                "fisis4 fis f r"),
            Is.EqualTo("1 double sharp, 1 natural sharp, 1 natural"));
    }

    // After a tie from the bar before it is not sure that f is double, so its sharp has no natural
    [Test]
    public void DoubleSharpIsNotSureAfterATieFromTheBarBefore()
    {
        Assert.That(
            Count(
                "7 sharp, 1 double sharp, 1 flat, 0 natural sharp",
                @"gis \major",
                "4/4",
                "fes1~ fes4 fis r2"),
            Is.EqualTo("7 sharp, 1 double sharp, 1 flat, 0 natural sharp"));
    }

    // The accidentals follow the new key: here f has no natural before, and one after
    [TestCase(@"f2 \key g \major f2", "1 sharp, 1 natural")]
    [TestCase(@"f2 \key g \major fis2", "1 sharp")]
    public void AccidentalsFollowTheNewKey(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // In the middle of a bar it cancels those before it, unless there is no key to be seen
    [TestCase(CMajor, @"fis2 \key f \major fis2", "2 sharp, 1 flat")]
    [TestCase(@"f \major", @"fis2 \key d \minor fis2", "2 flat, 2 sharp")]
    [TestCase(CMajor, @"fis2 \key a \minor fis2", "1 sharp")]
    public void NewKeyInTheMiddleOfABarCancelsAccidentals(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // Where the clef changes, there is a small one, and the notes after it are where it puts them:
    // middle C is far above the staff in the bass clef, and just under it in the treble clef
    [TestCase(
        @"c'4 \clef treble c' r2",
        "1 F clef, 1 small G clef, 1 quarter stem up, 1 quarter stem down")]
    [TestCase(
        @"r4 \clef treble r \clef alto r \clef bass r",
        "1 small G clef, 1 small C clef, 1 small F clef, 1 F clef")]
    public void WhereTheClefChanges_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WhereTheClefChanges_SmallClefs()
    {
        Assert.That(
            DrawInClefs(
                new StepReader("small F clef", "small C clef"),
                new[] { "Treble" },
                CMajor,
                "4/4",
                @"r4 \clef bass r \clef alto r \clef tenor r"),
            Is.EqualTo("small F clef: 6, small C clef: 4 6"));
    }

    // A small number says how many octaves the notes are lower or higher than they look
    [Test]
    public void ClefsWithANumber_ClefWithAn8()
    {
        Assert.That(
            Draw(
                new StepReader("quarter stem down"),
                CMajor,
                "4/4",
                @"\clef ""treble_8"" c'4 \clef ""treble^8"" c''' \clef ""treble_15"" c \clef"
                    + @" ""treble^15"" c''''"),
            Is.EqualTo("quarter stem down: 5 5 5 5"));
    }

    [TestCase(
        @"\clef ""treble_8"" r2 \clef ""treble^15"" r2",
        "1 G clef, 1 clef 8, 1 small G clef, 1 clef 15")]
    [TestCase(@"\clef treble r2 \clef ""treble_8"" r", "1 small G clef, 1 clef 8")]
    [TestCase(@"\clef ""treble_8"" r2 \clef ""G_8"" r", "0 small G clef, 1 clef 8")]
    public void ClefsWithANumber_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void ClefsWithANumber_8UnderAClef()
    {
        Assert.That(
            Draw(new HeightReader("clef 8", "G clef"), CMajor, "4/4", @"\clef ""treble_8"" r1"),
            Is.EqualTo("under"));
    }

    [Test]
    public void ClefsWithANumber_15OverAClef()
    {
        Assert.That(
            Draw(new HeightReader("clef 15", "C clef"), CMajor, "4/4", @"\clef ""alto^15"" r1"),
            Is.EqualTo("over"));
    }

    // The next line keeps away from it
    [Test]
    public void NextLineKeepsAwayFromTheNumberOfAClef()
    {
        Assert.That(
            Draw(
                new HeightReader("clef 8", "letter A"),
                CMajor,
                "4/4",
                @"\clef ""alto_8"" r1 \break \clef alto \mark \default r1"),
            Is.EqualTo("over"));
    }

    // The same clef again is not drawn, and neither is one that starts the music
    [TestCase("4/4", @"r2 \clef bass r2", "1 F clef, 0 small F clef")]
    [TestCase("4/4", @"\clef treble r1", "1 G clef, 0 F clef, 0 small G clef")]
    [TestCase(@"4/4 \partial 4", @"\clef treble r4 r1", "1 G clef, 0 small G clef")]
    public void SameClefAgainIsNotDrawn(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // It is in front of a barline, and a new key is after it, where the new clef has it
    [Test]
    public void NewClefIsInFrontOfABarline_ClefAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("small G clef"), CMajor, "4/4", @"r1 \clef treble r1"),
            Is.EqualTo("barlines after it: 3"));
    }

    [Test]
    public void NewClefIsInFrontOfABarline_KeyAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("sharp"), CMajor, "4/4", @"r1 \clef treble \key g \major r1"),
            Is.EqualTo("barlines after it: 2"));
    }

    [Test]
    public void NewClefIsInFrontOfABarline_KeyInANewClef()
    {
        Assert.That(
            Draw(new StepReader("sharp"), CMajor, "4/4", @"r1 \key d \major \clef treble r1"),
            Is.EqualTo("sharp: 8 5"));
    }

    // At a line break it is at the end of the line, and full-sized at the start of the next one
    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_Count()
    {
        Assert.That(
            Count(
                "1 F clef, 1 small G clef, 1 G clef",
                CMajor,
                "4/4",
                @"r1 r1 r1 r1 \clef treble r1"),
            Is.EqualTo("1 F clef, 1 small G clef, 1 G clef"));
    }

    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "3 F clef, 1 small G clef, 1 G clef",
                CMajor,
                "4/4",
                @"r1 r1 r1 r1 \clef treble r1",
                "r1 r1 r1 r1"),
            Is.EqualTo("3 F clef, 1 small G clef, 1 G clef"));
    }

    [Test]
    public void NewClefAtALineBreakIsAtTheEndOfTheLine_ColumnsAfterAChangeOfClef()
    {
        Assert.That(
            Draw(new ColumnReader(), CMajor, "4/4", @"r2 \clef tenor a2", "d4 r d4 r"),
            Is.EqualTo("1 and 2 notes, first together: False, second: True"));
    }

    // An accidental before it no longer holds for sure, so the next note there has one again
    [TestCase(@"cis4 \clef tenor cis cis r", "2 sharp")]
    [TestCase(@"cis4 \clef tenor d c c", "1 sharp, 1 natural")]
    [TestCase(@"cisis4 \clef tenor cis r2", "1 double sharp, 1 sharp, 0 natural sharp")]
    [TestCase(@"cis2~ \clef tenor cis4 cis", "2 sharp")]
    public void AccidentalBeforeANewClefNoLongerHoldsForSure(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // But not when it is only what the key says, or when the clef stays the same
    [TestCase(DMajor, @"cis4 \clef tenor cis cis r", "2 sharp, 0 natural")]
    [TestCase(DMajor, @"c4 cis \clef tenor cis cis", "3 sharp, 1 natural")]
    [TestCase(CMajor, @"cis4 \clef bass cis cis r", "1 sharp")]
    public void NewClefNeedsNoAccidentalForWhatTheKeySays(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

    // A beam goes on over it, and the stems are right for where the notes are
    // In several voices too only a beam that the music asks for goes on over a repeat sign
    [TestCase(
        @"<< { \repeat volta 2 { d'8 } d' d' d' r2 } \\ { d8 d d d r2 } >>",
        "2 beam, 1 eighth stem up, 1 eighth stem down")]
    [TestCase(
        @"<< { \repeat volta 2 { d'8[ } d'] r4 r2 } \\ { d8[ d] r4 r2 } >>",
        "2 beam, 0 eighth stem down")]
    [TestCase(@"<< { \repeat volta 2 { d'1 } d' } \\ { cis1~ cis } >>", "1 sharp")]
    [TestCase(@"c'8 c' \clef treble c'' c'' r2", "1 beam, 1 small G clef")]
    public void BeamGoesOnOverANewClef_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BeamGoesOnOverANewClef_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 tie",
                CMajor,
                "4/4",
                @"<< { \repeat volta 2 { d'1~ } d' } \\ { d1~ d } >>",
                @"\repeat volta 2 { d1 } d"),
            Is.EqualTo("2 tie"));
    }

    [Test]
    public void BeamGoesOnOverANewClef_BeamIntoAnotherClef()
    {
        Assert.That(
            DrawInClefs(
                new BeamReader(), new[] { "Treble" }, CMajor, "4/4", @"c'8 \clef bass c' r4 r2"),
            Is.EqualTo("below 2 heads"));
    }

    [Test]
    public void BeamGoesOnOverANewClef_TempoOverAClef()
    {
        Assert.That(
            Draw(
                new OverReader("tempo quarter"),
                CMajor,
                "4/4",
                @"\tempo 4 = 90 r8 \clef treble r8 r4 r2"),
            Is.EqualTo("over all"));
    }

    // Where the time changes, every staff has the new one, whichever staff it is written in
    [Test]
    public void WhereTheTimeChanges_Count()
    {
        Assert.That(
            Count(
                "1 common time, 1 digit 1, 1 digit 2, 1 digit 8",
                CMajor,
                "4/4",
                @"r1 \time 12/8 r1."),
            Is.EqualTo("1 common time, 1 digit 1, 1 digit 2, 1 digit 8"));
    }

    [Test]
    public void WhereTheTimeChanges_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 common time, 2 digit 4, 2 digit 2, 0 digit 1",
                CMajor,
                "4/4",
                "r1 r2",
                @"r1 \time 2/4 r2"),
            Is.EqualTo("2 common time, 2 digit 4, 2 digit 2, 0 digit 1"));
    }

    // The same one again is drawn again, but the one that starts the music only once
    [TestCase(@"r1 \time 4/4 r1", "2 common time")]
    [TestCase(@"r1 \time 2/2 r1", "1 common time, 1 cut time")]
    public void SameTimeAgainIsDrawnAgain(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Only numbers from where the music asks for them, in every staff, and signs again
    [TestCase(@"\numericTimeSignature r1", "0 common time, 2 digit 4")]
    [TestCase(@"r1 \numericTimeSignature r1", "1 common time, 0 digit 4")]
    [TestCase(@"r2 \numericTimeSignature r2 \time 2/2 r1", "1 common time, 0 cut time, 2 digit 2")]
    public void TimeSignaturesInNumbers_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"r1 \numericTimeSignature r1", "2 common time, 0 cut time, 4 digit 2")]
    [TestCase(
        @"\numericTimeSignature r1 \defaultTimeSignature r1",
        "0 common time, 4 digit 4, 2 cut time")]
    public void TimeSignaturesInNumbers_CountInTwoStaves(string upper, string expected)
    {
        Assert.That(
            Count(expected, CMajor, "4/4", upper, @"r1 \time 2/2 r1"),
            Is.EqualTo(expected));
    }

    // The lower staff decides
    [Test]
    public void LowerStaffDecidesAboutTheNumbers()
    {
        Assert.That(
            Count(
                "0 common time",
                CMajor,
                "4/4",
                @"\defaultTimeSignature r1",
                @"\numericTimeSignature r1"),
            Is.EqualTo("0 common time"));
    }

    // Also at the end of a line, and at the start of the next one
    [TestCase(
        @"r1 \break \numericTimeSignature \time 2/2 r1", "1 common time, 0 cut time, 4 digit 2")]
    [TestCase(@"\time 2/4 r2", "1 digit 2, 1 digit 4")]
    public void TimeSignaturesInNumbersAtTheEndOfALine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The bars are as long as it says, so the note across the barline is cut there
    [Test]
    public void BarsAreAsLongAsTheNewTimeSays_Count()
    {
        Assert.That(
            Count("1 tie, 4 barline", CMajor, "4/4", @"r1 \time 2/4 r4 d2 r4"),
            Is.EqualTo("1 tie, 4 barline"));
    }

    [Test]
    public void BarsAreAsLongAsTheNewTimeSays_CountInTwoStaves()
    {
        Assert.That(
            Count("1 tie, 9 barline", CMajor, "4/4", "r1 r4 d2 r4", @"r1 \time 2/4 r1"),
            Is.EqualTo("1 tie, 9 barline"));
    }

    // It is after the barline and the new key
    [Test]
    public void NewTimeIsAfterTheBarlineAndTheNewKey_TimeAndBarline()
    {
        Assert.That(
            Draw(new BarlineReader("digit 2"), CMajor, "4/4", @"r1 \time 2/4 r2"),
            Is.EqualTo("barlines after it: 2"));
    }

    [Test]
    public void NewTimeIsAfterTheBarlineAndTheNewKey_TimeAndKey()
    {
        Assert.That(
            Draw(
                new LeftReader("sharp", "digit 2"),
                CMajor,
                "4/4",
                @"r1 \time 2/4 \key g \major r2"),
            Is.EqualTo("farther left"));
    }

    // At a line break it is at the end of the line and at the start of the next one; a line has
    // four bars, however long they are
    [TestCase(@"r1 r1 r1 \time 2/4 r2", "1 common time, 1 digit 2, 1 digit 4, 1 F clef")]
    [TestCase(@"r1 r1 r1 r1 \time 2/4 r2", "1 common time, 2 digit 2, 2 digit 4, 2 F clef")]
    [TestCase(@"r1 \time 2/4 r2 r2 r2", "1 F clef")]
    [TestCase(@"r1 \time 2/4 r2 r2 r2 r2", "2 F clef")]
    public void NewTimeAtALineBreakIsOnBothLines(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The new bar has no accidentals yet
    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_Count()
    {
        Assert.That(Count("2 sharp", CMajor, "4/4", @"fis1 \time 2/4 fis2"), Is.EqualTo("2 sharp"));
    }

    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_TempoAndNewTime()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "digit 2"),
                CMajor,
                "4/4",
                @"r1 \time 2/4 \tempo 4 = 90 r2"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void BarAfterANewTimeHasNoAccidentalsYet_TempoAfterNewTime()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "quarter stem down"),
                CMajor,
                "4/4",
                @"r1 \time 2/4 r4 \tempo 4 = 90 d4"),
            Is.EqualTo("same place"));
    }

    // Repeat signs are in place of barlines: # is a thick line, | a thin one and : the dots
    [Test]
    public void RepeatSignsAreInPlaceOfBarlines()
    {
        Assert.That(
            Draw(new SignReader(), CMajor, "4/4", @"r1 \repeat volta 2 { r1 r1 } r1"),
            Is.EqualTo("#|: | :|# |#"));
    }

    // There is none at the start of the music, and the one at the end is the end of the music too
    [TestCase(@"\repeat volta 2 { r1 } r1", ":|# |#")]
    [TestCase(@"r1 \repeat volta 2 { r1 }", "#|: :|#")]
    [TestCase(@"r1 \repeat volta 2 { r1 } \repeat volta 2 { r1 }", "#|: :##: :|#")]
    public void NoRepeatSignAtTheStartOfTheMusic(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They may be inside a bar, also where the music ends in one
    [TestCase(@"r2 \repeat volta 2 { r2 r2 } r2", "#|: | :|# |#")]
    [TestCase(@"r2 \repeat volta 2 { r2 r2 }", "#|: | :|#")]
    public void RepeatSignsMayBeInsideABar(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Repeats that start or end together share one sign
    [TestCase(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } r1 }", "#|: #|: :|# :|#")]
    [TestCase(@"r1 \repeat volta 2 { \repeat volta 2 { r1 } r1 } r1", "#|: :|# :|# |#")]
    [TestCase(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } } r1", "#|: #|: :|# |#")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { r1 } } r1", ":|# |#")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
        "| :|# :|# |#")]
    [TestCase(
        @"\repeat volta 2 { r1 } \alternative { { r1 \repeat volta 2 { r1 } } { r1 } }",
        "| #|: :|# |#")]
    public void RepeatsThatStartOrEndTogetherShareOneSign(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A line has four bars: the start of a repeat is only at the start of a line, and the end only
    // at the end of one
    [TestCase(@"r1 r1 r1 r1 \repeat volta 2 { r1 }", "4 repeat dot, 2 F clef")]
    [TestCase(@"\repeat volta 2 { r1 r1 r1 r1 } r1", "2 repeat dot, 2 F clef")]
    [TestCase(@"\repeat volta 2 { r1 r1 r1 r1 } \repeat volta 2 { r1 }", "6 repeat dot")]
    public void LineHasFourBars_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void LineHasFourBars_RepeatAtANewLine()
    {
        Assert.That(
            Draw(
                new LeftReader("digit 2", "repeat dot"),
                CMajor,
                "4/4",
                @"\time 2/4 r2 r2 r2 r2 \repeat volta 2 { r2 }"),
            Is.EqualTo("farther left"));
    }

    // Every staff has its dots
    [Test]
    public void EveryStaffHasItsDots()
    {
        Assert.That(
            Count(
                "8 repeat dot",
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { r1 }",
                @"r1 \repeat volta 2 { r1 }"),
            Is.EqualTo("8 repeat dot"));
    }

    // Barlines that the music asks for are in place of the usual ones, or inside a bar
    [TestCase(@"r1 \bar ""||"" r2 \bar ""||"" r2 r1", "|| || | |#")]
    [TestCase(@"r1 \bar ""|."" r2 \bar ""|"" r2 r1 \bar ""||""", "|# | | ||")]
    [TestCase(@"r1 \bar "";"" r1", ": |#")]
    [TestCase(@"r2 \bar ""||""", "||")]
    public void BarlinesThatTheMusicAsksForAreInPlaceOfTheUsualOnes(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The first of two staves ends there, and the other one goes on
    [Test]
    public void FirstOfTwoStavesEndsThere()
    {
        Assert.That(
            Count("11 barline", CMajor, "4/4", @"r2 \bar ""||""", "r1 r1"),
            Is.EqualTo("11 barline"));
    }

    // Five dashes on one staff, four dots or one tick; with the usual two lines at the end
    [TestCase(@"r1 \bar ""!"" r1", "7 barline")]
    [TestCase(@"r1 \bar "";"" r1", "4 repeat dot, 2 barline")]
    [TestCase(@"r1 \bar ""'"" r1", "3 barline")]
    public void FiveDashesOnOneStaff_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FiveDashesOnOneStaff_CountInTwoStaves()
    {
        Assert.That(
            Count("8 repeat dot", CMajor, "4/4", @"r1 \bar "";"" r1", "r1 r1"),
            Is.EqualTo("8 repeat dot"));
    }

    // At the end of a line it is there and not at the start of the next one
    [Test]
    public void BarlineAtTheEndOfALineIsOnlyThere()
    {
        Assert.That(
            Count("7 barline, 2 F clef", CMajor, "4/4", @"r1 r1 r1 r1 \bar ""||"" r1"),
            Is.EqualTo("7 barline, 2 F clef"));
    }

    // A beam stops there, in every staff, but not one set by hand
    [TestCase("d8 d d d r2", "1 beam")]
    [TestCase(@"d8 d \bar ""||"" d d r2", "2 beam")]
    [TestCase(@"d8[ d \bar ""||"" d d] r2", "1 beam")]
    public void BeamStopsAtABarlineOfTheMusic_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void BeamStopsAtABarlineOfTheMusic_CountInTwoStaves()
    {
        Assert.That(
            Count("2 beam", CMajor, "4/4", "d8 d d d r2", @"r4 \bar ""!"" r4 r2"),
            Is.EqualTo("2 beam"));
    }

    // Accidentals hold until the end of the bar
    [Test]
    public void AccidentalsHoldUntilTheEndOfTheBar_Count()
    {
        Assert.That(
            Count("1 sharp", CMajor, "4/4", @"fis2 \bar ""||"" fis2"),
            Is.EqualTo("1 sharp"));
    }

    [Test]
    public void AccidentalsHoldUntilTheEndOfTheBar_ClefAndOwnBarline()
    {
        Assert.That(
            Draw(
                new BarlineReader("small G clef"),
                CMajor,
                "4/4",
                @"r2 \bar ""||"" \clef treble r2"),
            Is.EqualTo("barlines after it: 4"));
    }

    // Endings have brackets with the passes they are for: [ is a hook on either side
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "[1.[ [2.")]
    [TestCase(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } }", "[1.2.[ [3.")]
    [TestCase(@"\repeat volta 4 { r1 } \alternative { { r1 } { r1 } }", "[1.3.[ [4.")]
    [TestCase(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } { r1 } }", "[1.[ [2.[ [3.")]
    [TestCase(@"r1 \repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "[1.[ [2.")]
    public void EndingsHaveBracketsWithThePassesTheyAreFor(string notes, string expected)
    {
        Assert.That(Draw(new EndingReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The last one has a second hook only where a repeat around it goes back
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
        "[1.[ [2.[")]
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1 }",
        "[1.[ [2.")]
    public void LastEndingHasASecondHookInsideARepeat(string notes, string expected)
    {
        Assert.That(Draw(new EndingReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Endings inside an ending are under its bracket
    [Test]
    public void EndingsInsideAnEndingAreUnderItsBracket_EndingsInAnEnding()
    {
        Assert.That(
            Draw(
                new HeightReader("small 3", "small 2"),
                CMajor,
                "4/4",
                @"\repeat volta 4 { r1 } \alternative { { \repeat volta 2 { r1 } \alternative {"
                    + @" { r1 } { r1 } } } { r1 } }"),
            Is.EqualTo("over"));
    }

    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "| :|# | |#")]
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "| :|# |#")]
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { r2. } { r2. } } r4 r1", "| :|# | |#")]
    public void EndingsInsideAnEndingAreUnderItsBracket_Sign(string notes, string expected)
    {
        Assert.That(Draw(new SignReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Only the first of its lines has the number, and only the last one the other hook
    [Test]
    public void OnlyTheFirstLineOfAnEndingHasItsNumber()
    {
        Assert.That(
            Count(
                "3 hook, 1 small 1, 1 small 2, 2 F clef",
                CMajor,
                "4/4",
                @"r1 r1 \repeat volta 2 { r1 } \alternative { { r1 r1 } { r1 } }"),
            Is.EqualTo("3 hook, 1 small 1, 1 small 2, 2 F clef"));
    }

    // One set of brackets is enough for all staves
    [Test]
    public void OneSetOfBracketsIsEnoughForAllStaves_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "3 hook, 1 small 1, 1 small 2",
                CMajor,
                "4/4",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }"),
            Is.EqualTo("3 hook, 1 small 1, 1 small 2"));
    }

    [Test]
    public void OneSetOfBracketsIsEnoughForAllStaves_TempoOverAnEnding()
    {
        Assert.That(
            Draw(
                new OverReader("tempo quarter"),
                CMajor,
                "4/4",
                @"\repeat volta 2 { r1 } \alternative { { r1 } { \tempo 4 = 90 r1 } }"),
            Is.EqualTo("over all"));
    }

    // The clef is before the sign, and the key and time after it
    [Test]
    public void ClefIsBeforeARepeatSign_ClefAndRepeat()
    {
        Assert.That(
            Draw(
                new LeftReader("small G clef", "repeat dot"),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \clef treble r1 }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void ClefIsBeforeARepeatSign_RepeatAndKey()
    {
        Assert.That(
            Draw(
                new LeftReader("repeat dot", "sharp"),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \key g \major r1 }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void ClefIsBeforeARepeatSign_RepeatAndTime()
    {
        Assert.That(
            Draw(
                new LeftReader("repeat dot", "digit 2"),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \time 2/4 r2 }"),
            Is.EqualTo("farther left"));
    }

    // One inside a bar does not make the accidentals of that bar new
    [Test]
    public void RepeatSignInsideABarKeepsTheAccidentals()
    {
        Assert.That(
            Count("1 sharp", CMajor, "4/4", @"fis2 \repeat volta 2 { fis2 }"),
            Is.EqualTo("1 sharp"));
    }

    // Stems go up below the middle line, which is d, and down from it; a whole note has none
    [Test]
    public void StemsGoUpBelowTheMiddleLine()
    {
        Assert.That(
            Count(
                "1 quarter stem up, 3 quarter stem down, 1 whole", CMajor, "4/4", "c4 d4 e4 f4 c1"),
            Is.EqualTo("1 quarter stem up, 3 quarter stem down, 1 whole"));
    }

    // Eighths in one beat are beamed as bare heads, and a lone one keeps its flag
    [Test]
    public void EighthsInOneBeatAreBeamedAsBareHeads()
    {
        Assert.That(
            Count("1 beam, 2 head, 1 eighth stem down", CMajor, "4/4", "d8 d8 r4 r8 d8 r4"),
            Is.EqualTo("1 beam, 2 head, 1 eighth stem down"));
    }

    // Sixteenths get a second beam, and a lone one a short one
    [TestCase("d16 d16 d16 d16", "2 beam")]
    [TestCase("d8. d16", "2 beam")]
    public void SixteenthsGetASecondBeam(string notes, string expected)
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

    // A beam set by hand goes over the rests under it, and so do the inner ones where a rest is as
    // short as its neighbors
    [TestCase("d8[ r d d] r2", "1 beam, 3 head, 1 eighth rest")]
    [TestCase("d16[ r d d] r4 r2", "2 beam, 3 head, 1 sixteenth rest")]
    [TestCase("d16[ r8 d16] r4 r2", "3 beam, 2 head, 1 eighth rest")]
    [TestCase(@"d8\noBeam d r4 r2", "0 beam, 2 eighth stem down")]
    public void BeamSetByHandGoesOverTheRestsUnderIt(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A note that is cut stays under its beam
    [Test]
    public void NoteThatIsCutStaysUnderItsBeam_Count()
    {
        Assert.That(
            Count("2 beam, 4 head", CMajor, "4/4", "r4. d16[ d8 d16] r4."),
            Is.EqualTo("2 beam, 4 head"));
    }

    [Test]
    public void NoteThatIsCutStaysUnderItsBeam_AfterARest()
    {
        Assert.That(
            Draw(new ShortBeamReader(), CMajor, "4/4", "d8[ r16 d] r4 r2"),
            Is.EqualTo("before its stem"));
    }

    [Test]
    public void NoteThatIsCutStaysUnderItsBeam_BeamOverARest()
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
    public void NoteThatIsCutStaysUnderItsBeam_RestBeam(string notes, string expected)
    {
        Assert.That(Draw(new RestBeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Grace notes: a line through a flag, but not where there is a beam or neither of the two
    [TestCase(@"\grace d8 e1", "1 head, 1 eighth flag up, 0 grace slash, 0 slur")]
    [TestCase(@"\acciaccatura d8 e1", "1 head, 1 eighth flag up, 1 grace slash, 1 slur")]
    [TestCase(@"\acciaccatura { d16 e } e1", "2 head, 2 beam, 0 grace slash, 1 slur")]
    [TestCase(@"\slashedGrace d4 e1", "1 head, 0 eighth flag up, 0 grace slash")]
    public void GraceNotes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Those that are short enough share a beam, up to a longer one or one with a \noBeam
    [TestCase(@"\grace { d8 e d4 d8 e } e1", "5 head, 2 beam")]
    [TestCase(@"\grace { d8 e d\noBeam } e1", "3 head, 1 beam, 1 eighth flag up")]
    [TestCase(@"\grace { d8[ e] d[ e] } e1", "4 head, 2 beam")]
    [TestCase(@"\grace { d8. e16 f8 } e1", "3 head, 1 dot")]
    public void GraceNotesThatAreShortEnoughShareABeam(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Those at the end of a note are in front of what comes next, whatever other staves have there
    [Test]
    public void AfterGraceNotesAreInFrontOfWhatComesNext_CountInTwoStaves()
    {
        Assert.That(
            Count("2 head, 2 beam, 0 slur", CMajor, "4/4", @"\afterGrace d1 { e16 f }", "r4 r r r"),
            Is.EqualTo("2 head, 2 beam, 0 slur"));
    }

    [Test]
    public void AfterGraceNotesAreInFrontOfWhatComesNext_Count()
    {
        Assert.That(
            Count(
                "2 head, 1 sixteenth flag up, 1 eighth flag up",
                CMajor,
                "4/4",
                @"\afterGrace d2 { e16 } \grace f8 e2"),
            Is.EqualTo("2 head, 1 sixteenth flag up, 1 eighth flag up"));
    }

    // Its own stem is one of the four
    [Test]
    public void AfterGraceNotesAreInFrontOfABarline_SmallNotesAndABarline()
    {
        Assert.That(
            Draw(new BarlineReader("head"), CMajor, "4/4", @"\afterGrace d1 d8 r1"),
            Is.EqualTo("barlines after it: 4"));
    }

    [Test]
    public void AfterGraceNotesAreInFrontOfABarline_SmallNotesAndABreathMark()
    {
        Assert.That(
            Draw(new LeftReader("head", "breath"), CMajor, "4/4", @"\afterGrace d2 e8 \breathe r2"),
            Is.EqualTo("farther left"));
    }

    [TestCase(
        @"\afterGrace d2 e8 r2",
        "r2 d4 d",
        "farther left",
        Description = "small notes and later ones of another staff")]
    [TestCase(
        @"\afterGrace d1 e8",
        "r2. d4",
        "farther right",
        Description = "small notes and earlier ones of another staff")]
    public void AfterGraceNotesAreInFrontOfABarline_LeftHeadAndQuarterStemDownInTwoStaves(
        string upper, string lower, string expected)
    {
        Assert.That(
            Draw(new LeftReader("head", "quarter stem down"), CMajor, "4/4", upper, lower),
            Is.EqualTo(expected));
    }

    [Test]
    public void AfterGraceNotesAreInFrontOfABarline_SmallNotesWhereNothingStarts()
    {
        Assert.That(
            Draw(
                new LeftReader("head", "half stem down"),
                CMajor,
                "4/4",
                @"\afterGrace d2 e8",
                "r1"),
            Is.EqualTo("farther right"));
    }

    // Slurs that start or end at them: one that starts there is below, or on the side of its voice,
    // and the one to the next note goes to its head, also where the stem is
    [TestCase(@"\afterGrace d2( { e16 f) } g2", "1 slur")]
    [TestCase(@"\afterGrace d2( { e16) f( } g2)", "2 slur")]
    [TestCase(@"d4( \afterGrace d) { e16( f) } g2", "2 slur")]
    public void SlursThatStartOrEndAtGraceNotes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The reader leaves out a small note that a slur ends at, as its middle is farther to the left
    [TestCase(
        @"\afterGrace b,2( { b,16 c) } d2", "below all 1", Description = "slur to small notes")]
    [TestCase(
        @"\afterGrace f2( { b,16 c) } b,2", "above all 1", Description = "slur up to small notes")]
    [TestCase(
        @"\slurUp \afterGrace f2 { e16( f } b,2)",
        "below all 2",
        Description = "slur from small notes")]
    [TestCase(
        @"\afterGrace f2 { e16( f) } f2", "below all 1", Description = "slur among small notes")]
    [TestCase(
        @"<< { \afterGrace f2 { e16( f } f2) } \\ { b,2 b, } >>",
        "above all 2",
        Description = "slur from small notes of a voice")]
    public void SlurToAnAfterGraceNote_SlurHead(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader("head"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void SlurToAnAfterGraceNote_SlurToAStemThatGoesDown()
    {
        Assert.That(
            Draw(
                new SmallSlurReader("half stem down"),
                CMajor,
                "4/4",
                @"\afterGrace f2 { e16( f } f2)"),
            Is.EqualTo("ends beside the head"));
    }

    [Test]
    public void SlurToAnAfterGraceNote_SlurOverALineBreak()
    {
        Assert.That(
            Draw(new CountReader("2 slur"), CMajor, "4/4", @"\afterGrace f1 { e16( f } \break f1)"),
            Is.EqualTo("2 slur"));
    }

    // A beam goes on over them
    [TestCase(@"d8 \afterGrace d { e8 } d d r2", "1 beam, 5 head")]
    [TestCase(@"\afterGrace d2 fis8 fis2", "1 sharp, 0 natural")]
    [TestCase(@"r2. \afterGrace d2 e8 r2.", "1 tie, 1 head")]
    public void BeamGoesOnOverGraceNotes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two voices share their columns
    [Test]
    public void GraceNotesOfTwoVoicesShareTheirColumns()
    {
        Assert.That(
            Count(
                "1 eighth flag up, 1 eighth flag down",
                CMajor,
                "4/4",
                @"<< { \afterGrace f2 g8 } \\ { \afterGrace d2 c8 } >> r2"),
            Is.EqualTo("1 eighth flag up, 1 eighth flag down"));
    }

    // An accidental of theirs holds for the notes after them
    [TestCase(@"\grace fis8 fis1", "1 sharp, 0 natural")]
    [TestCase(@"\grace fis8 f1", "1 sharp, 1 natural")]
    public void AccidentalOfAGraceNoteHoldsForTheNotesAfterIt_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void AccidentalOfAGraceNoteHoldsForTheNotesAfterIt_GraceNote()
    {
        Assert.That(
            Draw(new GraceReader(), CMajor, "4/4", @"\grace cis8 fis2 r"),
            Is.EqualTo("sharp, head, sharp, half stem down"));
    }

    // In two staves the notes after them still stand in one column
    [Test]
    public void NotesAfterGraceNotesInTwoStavesStandInOneColumn_GraceNoteInOneStaff()
    {
        Assert.That(
            Draw(new GraceReader(), CMajor, "4/4", @"\grace d8 f2 r", "f2 r"),
            Is.EqualTo("head, half stem down and half stem down"));
    }

    [Test]
    public void NotesAfterGraceNotesInTwoStavesStandInOneColumn_SlurOverGraceNotes()
    {
        Assert.That(
            Draw(new GraceSlurReader(), CMajor, "4/4", @"d2( \grace { d''16 e'' } d2)"),
            Is.EqualTo("over all"));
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

    // A lone one has all of its flags in its glyph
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

    // The flags of a chord are where those of a sixteenth would be, and reach past that by
    // themselves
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

    // The dot of a rest is next to its highest hook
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

    // Four eighths that fill half a bar share a beam, and those that start on beat 2 one for each
    // beat
    [TestCase("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "2 beam")]
    [TestCase("2/4", "d8 d8 d8 d8", "2 beam")]
    [TestCase("4/4", "d4 d8 d8 d8 d8 d4", "2 beam")]
    public void FourEighthsThatFillHalfABarShareABeam(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // Only plain eighths share it: one beam over beat 1, and two over beat 2
    [TestCase("4/4", "d8 d8 d16 d16 d8 r2", "3 beam")]
    [TestCase("3/4", "d8 d8 d8 d8 d8 d8", "1 beam")]
    public void OnlyPlainEighthsShareABeamForHalfABar(string meter, string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, meter, notes), Is.EqualTo(expected));
    }

    // Notes that start together are in one column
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

    // Each note has its own accidental and its own tie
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
            Draw(new HeightReader("tuplet 5", "triplet"), CMajor, "4/4", notes),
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

    private const string Triplet = @"\tuplet 3/2 { ";

    [TestCase(Triplet + "d8 d d } r2.", "no bracket", Description = "its own beam")]
    [TestCase(Triplet + "d4 d d } r2", "bracket", Description = "no beam")]
    [TestCase(Triplet + "r8 d d } r2.", "bracket", Description = "a rest in it")]
    [TestCase(Triplet + "d16 d d } d8 r2.", "bracket", Description = "a beam with another note")]
    public void TripletsInDetail(string notes, string expected)
    {
        Assert.That(Draw(new BracketReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // Both pieces of a note that is cut have theirs
    [Test]
    public void BothPiecesOfANoteThatIsCutHaveTheirTremolo_Count()
    {
        Assert.That(
            Count("2 tremolo 1", CMajor, "4/4", "d4. d4:16 d4."),
            Is.EqualTo("2 tremolo 1"));
    }

    [TestCase("a,4:16 r r2", "above", Description = "a tremolo, stem up")]
    [TestCase("f4:16 r r2", "below", Description = "a tremolo, stem down")]
    [TestCase("a,8:32 a, r4 r2", "above", Description = "a tremolo, beam up")]
    [TestCase("a,1:16", "above", Description = "a whole tremolo")]
    [TestCase("f1:16", "below", Description = "a high whole tremolo")]
    public void BothPiecesOfANoteThatIsCutHaveTheirTremolo_Tremolo(string notes, string expected)
    {
        Assert.That(Draw(new TremoloReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // A beam that the time signature makes ends there
    [Test]
    public void BeamThatTheTimeSignatureMakesEndsThere()
    {
        Assert.That(Count("1 beam", CMajor, "4/4", "d8 d s d s2"), Is.EqualTo("1 beam"));
    }

    // Each line starts with a clef: \break makes one shorter, and the next one has up to four bars
    [TestCase(@"r1 \break r1 r1 r1 r1", "2 F clef")]
    [TestCase(@"r1 \break r1 r1 r1 r1 r1", "3 F clef")]
    [TestCase(@"r1 \break r1 r1 \break r1", "3 F clef")]
    [TestCase(@"r1 r1 r1 r1 \break r1", "2 F clef")]
    public void BreakMakesALineShorter(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // At the end of the music it changes nothing
    [Test]
    public void BreakAtTheEndOfTheMusicChangesNothing()
    {
        Assert.That(Count("1 F clef", CMajor, "4/4", @"r1 r1 \break"), Is.EqualTo("1 F clef"));
    }

    // It is for all staves, also for one that has ended or holds a note
    [TestCase(@"r1 \break", "r1 r1", "4 F clef")]
    [TestCase(@"r1 \break r1", "r2 d1 r2", "4 F clef")]
    public void BreakIsForAllStaves(string upper, string lower, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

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

    // Grace notes are under it too
    [Test]
    public void OttavaBracketIsOverGraceNotesToo()
    {
        Assert.That(
            Draw(new LeftReader("8", "head"), CMajor, "4/4", @"d2 \ottava 1 \grace c''4 d''2"),
            Is.EqualTo("same place"));
    }

    // At a new line the number is there again, and the hook only at the end
    [TestCase(@"\ottava 1 d'1 d' d' d' d'", "2 8, 1 octave hook")]
    [TestCase(@"\ottava 1 d'1 d' d' d' \ottava 0 d", "1 8, 1 octave hook")]
    public void OttavaNumberIsThereAgainAtANewLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each staff has its own
    [Test]
    public void EachStaffHasItsOwnOttava()
    {
        Assert.That(
            Count("1 8, 1 octave hook", CMajor, "4/4", @"\ottava 1 d'1", "d1"),
            Is.EqualTo("1 8, 1 octave hook"));
    }

    // A breath mark is between its note and what comes next, such as a barline or a small clef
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

    // Only its own staff has it, also where that one ends first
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

    // It ends a beam of its own staff, but not one set by hand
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

    // A partial bar ends early, where accidentals end too, and notes are cut as in a pickup
    [TestCase(@"r1 \partial 4 r4 r1 r1", "5 barline")]
    [TestCase(@"r2 \partial 4 fis4 fis1", "2 sharp")]
    [TestCase(@"r1 \partial 2. d2. r1", "1 half stem down, 0 tie")]
    public void PartialBarEndsEarly_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void PartialBarEndsEarly_CountInTwoStaves()
    {
        Assert.That(
            Count("1 tie", CMajor, "4/4", @"r1 \partial 4 r4 r1", "r1 d1 r4"),
            Is.EqualTo("1 tie"));
    }

    // A cadenza is in no bars and has no beams, but for those that it asks for
    [TestCase(@"\cadenzaOn r1 r1 \cadenzaOff r1 r1", "3 barline")]
    [TestCase(@"\cadenzaOn r1 \bar ""|"" r1 \cadenzaOff r1 r1", "4 barline")]
    [TestCase(@"\cadenzaOn d8 d d[ d] \cadenzaOff r1", "1 beam")]
    public void CadenzaIsInNoBarsAndHasNoBeams(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // An accidental holds until its end, also after a barline of its own and in the next line
    [TestCase(@"\cadenzaOn fis4 fis \bar ""|"" fis \cadenzaOff f1", "1 sharp, 1 natural")]
    [TestCase(@"\cadenzaOn fis4 \bar ""|"" \break fis \cadenzaOff r1", "1 sharp, 2 F clef")]
    public void AccidentalHoldsUntilTheEndOfACadenza(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A long one goes on in the next line, after four of its barlines or where the music asks for
    // it
    [TestCase(@"\cadenzaOn r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1", "2 F clef")]
    [TestCase(@"\cadenzaOn r1 r1 \break r1 r1", "2 F clef, 2 barline")]
    [TestCase(@"\cadenzaOn r1 \cadenzaOff \break r1", "2 F clef")]
    public void LongCadenzaGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // But not in the middle of a beam of another staff
    [Test]
    public void CadenzaDoesNotBreakABeamOfAnotherStaff()
    {
        Assert.That(
            Count(
                "2 F clef, 1 beam",
                CMajor,
                "4/4",
                @"\cadenzaOn r8 \break r8 \cadenzaOff r1",
                "d8[ d] r1"),
            Is.EqualTo("2 F clef, 1 beam"));
    }

    // The two strokes of a caesura are in the same places, but do not end a beam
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

    // It is never shorter than a set length, also in front of a single note
    [TestCase(@"c4\arpeggio r2.", "2 high, 2 waves, clear", Description = "arpeggio of one note")]
    [TestCase(
        @"<cis eis gis b>4\arpeggio r2.",
        "4 high, 4 waves, clear",
        Description = "arpeggio and signs")]
    public void ArpeggioIsNeverShorterThanASetLength(string notes, string expected)
    {
        Assert.That(Draw(new ArpeggioReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A head on the other side of the stem has no arpeggio through it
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
    public void OfTwoVoicesOnOneStaffTheFirstOneHasStemsUp_StepQuarterRest(
        string notes, string expected)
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

    // Those set by hand are only for their own voice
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

    // They share an accidental too, and what one voice says holds for the other one from then on
    [TestCase(@"<< { fis4 } \\ { fis } >> r r2", "1 sharp")]
    [TestCase(@"<< { fis4 } \\ { cis } >> r r2", "2 sharp")]
    [TestCase(@"<< { fis4 f } \\ { c fis } >> r2", "1 sharp, 1 natural")]
    [TestCase(@"<< { fis4 d } \\ { c fis } >> r2", "1 sharp")]
    public void TwoVoicesShareAnAccidentalToo(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The dots of the second voice are under its lines
    [TestCase(@"<< { a4. } \\ { d } >> r8 r2", "dot: 9 3")]
    [TestCase(@"<< { g4. } \\ { c } >> r8 r2", "dot: 7 3")]
    public void DotsOfTheSecondVoiceAreUnderItsLines(string notes, string expected)
    {
        Assert.That(Draw(new StepReader("dot"), CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // So are fermatas, ornaments and bow strokes, unless the music says otherwise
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

    // Without a note in the first voice, there is nothing that the third one makes room for
    [TestCase(@"<< { s4 } \\ { c, } \\ { e } >> r r2", "0: -4 5")]
    [TestCase(@"<< { r4 } \\ { c, } \\ { e } >> r r2", "0: -4 5")]
    [TestCase(@"<< { s4 } \\ { s } \\ { a } \\ { c, } >> r r2", "0: -4 8")]
    public void ThirdVoiceMakesNoRoomForAMissingFirstOne(string notes, string expected)
    {
        Assert.That(Draw(new HeadColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // It can have its stems down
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

    // Rests are beyond the stems that point to them, and over each other where all voices rest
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

    // All voices share accidentals and have their dots one under the other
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

    // The words of the second voice are beyond those of the first one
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

    // All open ties of a voice curve to its side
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

    // They start and end clear of the other voice's heads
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

    // A key or time that one voice changes to is for both of them, and for what comes after them
    [TestCase(@"<< { fis'4 fis' } \\ { c \key g \major c } >> fis'4 r", "2 sharp")]
    [TestCase(@"<< { fis'4 \key g \major fis' } \\ { c c } >> fis'4 r", "2 sharp")]
    public void KeyOrTimeThatOneVoiceChangesToIsForBothOfThem(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // One that is there twice is drawn twice
    [TestCase(@"<< { fis'2 } \\ { \key g \major c4 c \key g \major } >> fis' r", "2 sharp")]
    [TestCase(
        @"<< { f1 f2. } \\ { d1 \time 3/4 d2. } >> d2.", "1 common time, 1 digit 3, 1 digit 4")]
    [TestCase(@"<< { f2. } \\ { \time 3/4 d2. } >> d2.", "0 common time, 1 digit 3, 1 digit 4")]
    public void TimeThatIsThereTwiceIsDrawnTwice(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // An octave sign in one voice is one for both of them, and for what comes after them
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

    // A barline or a new system in one voice is for both of them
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

    // Voices inside a tuplet each show its number, but not a voice that has only a part of it; the
    // numbers of all staves are counted together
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

    // It is on the side of the first voice, also when that starts later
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

    // The stems of grace notes go the way of their voice
    [Test]
    public void StemsOfGraceNotesGoTheWayOfTheirVoice_Count()
    {
        Assert.That(
            Count(
                "1 eighth flag up, 1 eighth flag down, 1 grace slash, 1 grace slash below",
                CMajor,
                "4/4",
                @"<< { \slashedGrace f8 e4 } \\ { \slashedGrace d8 c4 } >> r2."),
            Is.EqualTo("1 eighth flag up, 1 eighth flag down, 1 grace slash, 1 grace slash below"));
    }

    [Test]
    public void StemsOfGraceNotesGoTheWayOfTheirVoice_SlurToANoteOfTheFirstVoice()
    {
        Assert.That(
            Draw(new SlurReader(), CMajor, "4/4", @"<< { \appoggiatura f8 e4 } \\ { s4 } >> s2."),
            Is.EqualTo("above all 2"));
    }

    [Test]
    public void StemsOfGraceNotesGoTheWayOfTheirVoice_SlurToANoteOfTheSecondVoice()
    {
        Assert.That(
            Draw(
                new SlurReader("head"),
                CMajor,
                "4/4",
                @"<< { s4 } \\ { \appoggiatura f8 e4 } >> s2."),
            Is.EqualTo("below all 1"));
    }

    // Those that are as long before the notes they belong to stand in one column, unless their
    // heads would touch; two at the same height share a head
    [TestCase(@"<< { \grace a8 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4 8, 5")]
    [TestCase(@"<< { \grace a16 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4, 5 8")]
    [TestCase(@"<< { \grace d8 a4 } \\ { \grace d8 d4 } >> r2.", "4 4")]
    [TestCase(@"<< { \grace d8 a4 } \\ { \grace e8 d4 } >> r2.", "5, 4")]
    [TestCase(@"<< { \grace e8 a4 } \\ { \grace d8 d4 } >> r2.", "5, 4")]
    public void GraceNotesInColumns(string notes, string expected)
    {
        Assert.That(Draw(new GraceColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They share an accidental too, which holds for the notes of both voices
    [TestCase(@"<< { \grace cis'8 a4 } \\ { \grace cis'8 d4 } >> cis' r2", "1 sharp, 0 natural")]
    [TestCase(@"<< { a4 } \\ { \grace cis8 d4 } >> c4 r2", "1 sharp, 1 natural")]
    public void GraceNotesOfTwoVoicesShareAnAccidental(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The dynamics of the first voice are over those of the second one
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

    // A slide is a line from one head to the next, one for each note that both chords have
    [TestCase(@"d4\glissando e r2", "1 slide")]
    [TestCase(@"<d f>4\glissando <e g b> r2", "2 slide")]
    [TestCase(@"<d f>4\glissando e r2", "1 slide")]
    public void SlideIsALineFromOneHeadToTheNext(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A note that is cut slides from its last piece
    [Test]
    public void NoteThatIsCutSlidesFromItsLastPiece_Count()
    {
        Assert.That(Count("1 slide", CMajor, "4/4", @"d2 d1\glissando e2"), Is.EqualTo("1 slide"));
    }

    [TestCase(@"d4\glissando f r2", "2 steps up, clear", Description = "a slide up")]
    [TestCase(@"d'4\glissando d r2", "7 steps down, clear", Description = "a slide down")]
    [TestCase(@"d4\glissando d r2", "0 steps up, clear", Description = "a level slide")]
    [TestCase(
        @"d64\glissando f r32 r16 r8 r2.",
        "2 steps up, clear",
        Description = "a slide in fast notes")]
    [TestCase(@"d4..\glissando fis16 r2", "2 steps up, clear", Description = "a slide to a sharp")]
    public void NoteThatIsCutSlidesFromItsLastPiece_Slide(string notes, string expected)
    {
        Assert.That(Draw(new SlideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The notes of chords go together as they are written, not by their heights
    [Test]
    public void SlidesOfChordsGoTogetherAsTheyAreWritten()
    {
        Assert.That(
            Draw(new SlideReader(), CMajor, "4/4", @"<d g>4\glissando <f e> r2"),
            Is.EqualTo("2 steps up, clear"));
    }

    // At the end of a system it only starts
    [Test]
    public void SlideAtTheEndOfASystemOnlyStarts()
    {
        Assert.That(
            Draw(new SlideReader(), CMajor, "4/4", @"d1 d d d\glissando d'"),
            Is.EqualTo("1.5 steps up, clear"));
    }

    // The 3 is where the stems are
    [TestCase(Triplet + "a,4 a, a, } r2", "above", Description = "a triplet, stems up")]
    [TestCase(Triplet + "f4 f f } r2", "below", Description = "a triplet, stems down")]
    [TestCase(Triplet + "a,8 a, a, } r2.", "above", Description = "a triplet, beam up")]
    public void TripletNumberIsWhereTheStemsAre(string notes, string expected)
    {
        Assert.That(Draw(new TripletReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A slur is one curve, however many notes it is over, and it is not a tie
    [TestCase("d4( e f g)", "1 slur, 0 tie")]
    [TestCase("d4( e)( f~ f)", "2 slur, 1 tie")]
    public void SlurIsOneCurve(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // It goes on in the next line, here over the whole second one and into the third
    [TestCase("d1 d1 d1 d1( d1)", "2 slur")]
    [TestCase("d1( d1 d1 d1 d1 d1 d1 d1 d1)", "3 slur")]
    public void SlurGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Over the notes, unless all of their stems go up; the note in the middle is in the way
    [TestCase("b,4( g, b,) r", "below all 3", Description = "slur, stems up")]
    [TestCase("f4( b f) r", "above all 3", Description = "slur, stems down")]
    [TestCase("b,4( b b,) r", "above all 3", Description = "slur, both")]
    [TestCase("f4( a,8 a, f4)", "above all 4", Description = "slur over a beam")]
    public void SlurIsOverTheNotesUnlessAllStemsGoUp(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The highest place of a slanting one is not in its middle, and it is in the picture too
    [Test]
    public void HighestPlaceOfASlantingSlurIsNotInItsMiddle()
    {
        Assert.That(
            Draw(new SlurInPictureReader(), CMajor, "4/4", "f,4( e' d' c')"),
            Is.EqualTo("inside"));
    }

    // A dynamic is one glyph under its note, also when a stem, a slur or a 3 is there
    [Test]
    public void DynamicIsOneGlyphUnderItsNote_Count()
    {
        Assert.That(
            Count("1 p, 1 mf, 1 fff", CMajor, "4/4", @"d4\p d d\mf d\fff"),
            Is.EqualTo("1 p, 1 mf, 1 fff"));
    }

    [TestCase(@"c4\p r r2", "under all", Description = "p under the staff")]
    [TestCase(@"d8\p r r4 r2", "under all", Description = "p under a stem")]
    [TestCase(@"c,4\p r r2", "under all", Description = "p under a low note")]
    [TestCase(@"g,4( a,\p g,) r", "under all", Description = "p under a slur")]
    [TestCase(Triplet + @"f4 f\p f } r2", "under all", Description = "p under a 3")]
    public void DynamicIsOneGlyphUnderItsNote_UnderP(string notes, string expected)
    {
        Assert.That(Draw(new UnderReader("p"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A hairpin opens one way and closes the other, also when a dynamic or another one ends it
    [TestCase(@"d4\< d d\! r", "opens", Description = "louder")]
    [TestCase(@"d4\> d d\! r", "closes", Description = "softer")]
    [TestCase(@"d4\p\< d d\> d\pp", "opens, closes", Description = "both")]
    public void HairpinOpensOneWayAndClosesTheOther(string notes, string expected)
    {
        Assert.That(Draw(new HairpinReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Even between two sixteenths it is long enough to see
    [Test]
    public void HairpinBetweenTwoSixteenthsIsLongEnoughToSee()
    {
        Assert.That(
            Draw(new HairpinReader(), CMajor, "4/4", @"d16\p\< d\f d8 d4 r2"),
            Is.EqualTo("opens"));
    }

    // One that ends right after a barline or repeat sign ends in front of it, whatever is there,
    // but not when there are grace notes in between, and a barline during its last note does not
    // matter
    [TestCase(@"d2 d\< d1\!", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2 d\< d1\f", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2 d\< d1\> d\!", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2 d\< R1\!", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2 d\< r\! d", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2 d\< \key d \major d1\!", "at a barline", Description = "hairpin in")]
    [TestCase(@"d2\< \bar ""||"" d\! d1", "at a barline", Description = "hairpin in")]
    [TestCase(@"d1 d2 d\< \break d1\!", "at a barline", Description = "hairpin in")]
    [TestCase(@"<< { d'1\< d'\! } \\ { e'1 e' } >>", "at a barline", Description = "hairpin in")]
    [TestCase(
        @"d1 \repeat volta 2 { d2 d\< } \repeat volta 2 { d1\! }",
        "at a barline",
        Description = "hairpin up to a repeat sign")]
    [TestCase(@"d2\< d\! d1", "at a note", Description = "hairpin in")]
    [TestCase(@"d2 d\< \grace e8 d1\!", "at a note", Description = "hairpin in")]
    [TestCase(
        @"<< { d'2.\< d'4\! } \\ { d2 \bar ""||"" d } >>",
        "at a note",
        Description = "hairpin in")]
    public void OneThatEndsRightAfterABarlineOrRepeatSignEndsInFrontOfIt(
        string notes, string expected)
    {
        Assert.That(Draw(new HairpinEndReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // It goes on in the next line, partly open, but not when it ends at the first note there
    [TestCase(
        @"d1\< d d d d d d d d d\!",
        "opens, stays open, opens",
        Description = "over a line break")]
    [TestCase(@"d1\< d d d d\!", "opens", Description = "up to a line break")]
    public void HairpinGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Draw(new HairpinReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A word in its place has dashes after it, up to its end, also in the next line; without room
    // for one there is only the word
    [TestCase(@"c4\cresc d d d\!", "2 words, dashes after them", Description = "cresc.")]
    [TestCase(@"d16\cresc d\f d8 d4 r2", "2 words, no dashes", Description = "short cresc.")]
    public void HairpinWrittenAsAWordHasDashes_DashLetterC(string notes, string expected)
    {
        Assert.That(Draw(new DashReader("letter c"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void HairpinWrittenAsAWordHasDashes_DimAndP()
    {
        Assert.That(
            Draw(new DashReader("letter d", "p"), CMajor, "4/4", @"d4\dim d d d\p"),
            Is.EqualTo("1 words, dashes after them, up to p"));
    }

    // Only what ends it is moved away from it, so the notes over it are as far apart as without it
    [TestCase("d4 d d d", "2.7 spaces")]
    [TestCase(@"d4\decresc d d d\!", "2.7 spaces")]
    public void OnlyWhatEndsItIsMovedAwayFromIt_DistanceIn(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_PAfterDim()
    {
        Assert.That(
            Draw(new LeftReader("p", "letter ."), CMajor, "4/4", @"d16\dim d\p d8 d4 r2"),
            Is.EqualTo("farther right"));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_CrescBeforeABarline()
    {
        Assert.That(
            Draw(new BarlineReader("letter ."), CMajor, "4/4", @"d1 d d d2.. d8\decresc d1\!"),
            Is.EqualTo("barlines after it: 1"));
    }

    [TestCase(
        @"d1\dim d d d d d d d d d\!",
        "1 words, dashes after them, dashes in front of them",
        Description = "cresc. over a line break")]
    [TestCase(
        @"d1\dim d d d d\!",
        "1 words, dashes after them",
        Description = "cresc. up to a line break")]
    public void OnlyWhatEndsItIsMovedAwayFromIt_DashLetterD(string notes, string expected)
    {
        Assert.That(Draw(new DashReader("letter d"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_PAndCresc()
    {
        Assert.That(
            Draw(new HeightReader("p", "letter m"), CMajor, "4/4", @"d4\p\dim d a,, d\!"),
            Is.EqualTo("same height"));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_PBeforeCresc()
    {
        Assert.That(
            Draw(new LeftReader("p", "letter d"), CMajor, "4/4", @"d4\p\dim d d d\!"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_CrescUnderALowNote()
    {
        Assert.That(
            Draw(new HeightReader("letter m", "pedal"), CMajor, "4/4", @"d4\dim\sustainOn d d d\!"),
            Is.EqualTo("over"));
    }

    // It ends where a rest begins, and letters are under the rest, whether or not it has dots
    [TestCase(@"d4\< d r8\! d d4", "a hairpin ends at it", Description = "up to a rest")]
    [TestCase(@"r8\p d d4 d2", "p is under it", Description = "p under a rest")]
    [TestCase(@"r8.\p d16 d4 d2", "p is under it", Description = "p under a dotted rest")]
    [TestCase(@"d4\< d r8\p d d4", "p is under it", Description = "up to a p under a rest")]
    public void HairpinWordsEndWhereARestBegins(string notes, string expected)
    {
        Assert.That(Draw(new RestReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Articulations are at the heads, where the stem is not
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

    // Those of fast notes have room side by side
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

    // A longer slur is around the others, also when they start and end together, and the music may
    // say its side
    [TestCase(@"d4\( e( f) g\)", "over 1", Description = "phrase over a slur")]
    [TestCase(@"d4\(( e) f( g)\)", "over 2", Description = "phrase over two slurs")]
    [TestCase(@"d4\(( e f g)\)", "over 1", Description = "phrase over a slur just as long")]
    public void LongerSlurIsAroundTheOthers_SlurAround(string notes, string expected)
    {
        Assert.That(Draw(new SlurAroundReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"d4\( e f g\)", "above all 4", Description = "side of a phrase")]
    [TestCase(@"d4_\( e f g\)", "below all 4", Description = "phrase under notes")]
    [TestCase(@"\slurDown d4\( e f g\)", "above all 4", Description = "a slur of its own side")]
    public void LongerSlurIsAroundTheOthers_Slur(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void LongerSlurIsAroundTheOthers_SideOfAPhraseInAVoice()
    {
        Assert.That(
            Draw(
                new SlurReader("quarter stem down"),
                CMajor,
                "4/4",
                @"<< { d'4 e f g } \\ { d,4\( e f g\) } >>"),
            Is.EqualTo("below all 4"));
    }

    [Test]
    public void LongerSlurIsAroundTheOthers_PhraseOverALineBreak()
    {
        Assert.That(
            Draw(new CountReader("2 slur"), CMajor, "4/4", @"d1\( d d d d d d\)"),
            Is.EqualTo("2 slur"));
    }

    // A trill over several notes has a wavy line up to the last one, or to the barline before it;
    // it starts again in the next line, but not when it ends at the first note there
    [TestCase(@"d4\startTrillSpan e f\stopTrillSpan g", "over 1 to 2", Description = "trill line")]
    [TestCase(
        @"d4_\startTrillSpan e f\stopTrillSpan g",
        "under 1 to 2",
        Description = "trill line under notes")]
    [TestCase(
        @"d4\startTrillSpan e f\stopTrillSpan\startTrillSpan g d1\stopTrillSpan",
        "over 1 to 2, over 3 to 4",
        Description = "two trill lines")]
    [TestCase(
        @"<< { d'4\startTrillSpan e f g\stopTrillSpan } \\ { d,4\startTrillSpan e f"
            + @" g\stopTrillSpan } >>",
        "under 2 to 6, over 2 to 6",
        Description = "trill lines of two voices")]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_TrillLine(
        string notes, string expected)
    {
        Assert.That(Draw(new TrillLineReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"d1\startTrillSpan d\stopTrillSpan",
        "barlines after it: 3",
        Description = "trill line up to a barline")]
    [TestCase(
        @"d2\startTrillSpan \bar ""||"" d\stopTrillSpan",
        "barlines after it: 4",
        Description = "trill line up to a barline in a bar")]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_BarlineTrillWave(
        string notes, string expected)
    {
        Assert.That(
            Draw(new BarlineReader("trill wave"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_TrillLineOverALineBreak()
    {
        Assert.That(
            Draw(
                new CountReader("2 trill"),
                CMajor,
                "4/4",
                @"d1\startTrillSpan d d d d d d\stopTrillSpan"),
            Is.EqualTo("2 trill"));
    }

    [Test]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_TrillLineUpToALineBreak()
    {
        Assert.That(
            Draw(
                new CountReader("1 trill"),
                CMajor,
                "4/4",
                @"d1\startTrillSpan d d d d\stopTrillSpan"),
            Is.EqualTo("1 trill"));
    }

    [Test]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_FermataOverATrillLine()
    {
        Assert.That(
            Draw(
                new HeightReader("fermata", "trill"),
                CMajor,
                "4/4",
                @"d4\fermata\startTrillSpan e f\stopTrillSpan g"),
            Is.EqualTo("over"));
    }

    [Test]
    public void TrillOverSeveralNotesHasAWavyLineUpToTheLastOne_TrillLineOverASlur()
    {
        Assert.That(
            Draw(
                new OverReader("trill"), CMajor, "4/4", @"g4( a\startTrillSpan g)\stopTrillSpan r"),
            Is.EqualTo("over all"));
    }

    private const string BothWords = @"\header { title = ""Waltz"" composer = ""Anna"" }";

    // The title is over the middle of the music and the composer over its right end, over all else
    [TestCase(
        @"\new Staff { c'1 d' }",
        BothWords,
        "Waltz over the middle, Anna up to the right end",
        Description = "title and composer")]
    [TestCase(
        @"\new Staff { c'1^""a"" d' }",
        BothWords,
        "Waltz over the middle, Anna up to the right end, a somewhere",
        Description = "title and composer over words")]
    [TestCase(
        @"\new Staff { c'1 d' }",
        @"\header { title = ""Waltz"" }",
        "Waltz over the middle",
        Description = "title")]
    [TestCase(
        @"\new Staff { c'1 d' }",
        @"\header { composer = ""Anna"" }",
        "Anna up to the right end",
        Description = "composer")]
    [TestCase(
        @"\new Staff { c'1 }",
        @"\header { composer = ""Annabellavonunduzubeispielhausen"" }",
        "Annabellavonunduzubeispielhausen from the left end",
        Description = "composer wider than the music")]
    public void TitleAndComposer(string staves, string header, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves, header), Is.EqualTo(expected));
    }

    private const string Violin = @"\with { instrumentName = ""Violin"" shortInstrumentName ="
        + @" ""Vln"" } ";

    private const string Piano = @"\with { instrumentName = ""Piano"" shortInstrumentName ="
        + @" ""Pno"" } ";

    [TestCase(
        @"\new Staff " + Violin + @"{ c'1 \break d' }",
        "Violin at 2, 2 at -5.78, Vln at -9",
        Description = "name")]
    [TestCase(
        @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff { c'1 } >>",
        "Piano at -2.5",
        Description = "name of a piano")]
    [TestCase(
        @"\new PianoStaff " + Piano + @"<< \new Staff " + Violin + @"{ c'1 } \new Staff { c'1 }"
            + @" >>",
        "Violin at 2, Piano at -2.5",
        Description = "names of all")]
    public void NamesOfStaves(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    // With three staves its name would be on that of the middle one
    [Test]
    public void WithThreeStavesItsNameWouldBeOnThatOfTheMiddleOne()
    {
        Assert.That(
            DrawScore(
                new WordsReader(),
                @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff " + Violin
                    + @"{ c'1 } \new Staff { c'1 } >>"),
            Is.EqualTo("Piano at -7, Violin at -7"));
    }

    // Every line but the first has the number of its first bar: a pickup does not count, and
    // neither does a bar that the next ending cuts off
    [TestCase(
        @"\new Staff { \repeat unfold 9 { c'1 } }",
        "5 at -5.78, 9 at -16.78",
        Description = "bar numbers")]
    [TestCase(
        @"\new Staff { \partial 4 c'4 \repeat unfold 5 { c'1 } }",
        "5 at -5.78",
        Description = "bar numbers after a pickup")]
    [TestCase(
        @"\new Staff { \partial 4 c'4 \break c'1 }",
        "",
        Description = "no bar number for the first bar")]
    [TestCase(
        @"\new Staff { \repeat volta 2 { c'1 } \alternative { { c'2 } { c'1 \break } } c'1 }",
        "3 at -5.78",
        Description = "bar numbers after endings")]
    public void EveryLineButTheFirstHasTheNumberOfItsFirstBar(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    // Unlike a pickup, a partial bar later on has a number
    [TestCase(
        @"\new Staff { c'1 \partial 4 c'4 \break c'1 }",
        "3 at -5.78",
        Description = "bar numbers after a partial bar")]
    [TestCase(
        @"\new Staff { c'2 \partial 4 c'4 \break c'1 }",
        "2 at -5.78",
        Description = "bar numbers after a \\partial in a bar")]
    [TestCase(
        @"\new Staff { c'1 \cadenzaOn c' \cadenzaOff c' \break c' }",
        "3 at -5.78",
        Description = "bar numbers after a cadenza")]
    [TestCase(
        @"\new Staff { c'1 \cadenzaOn c' \break c' \cadenzaOff c' }",
        "",
        Description = "no bar number where a bar goes on")]
    [TestCase(
        @"\new Staff { \repeat unfold 9 { c'1 } \break c'1 }",
        "5 at -5.78, 9 at -16.78, 10 at -27.78",
        Description = "bar numbers of two digits")]
    [TestCase(
        @"\new Staff { c'1 \break c' } \new Staff { c'1 c' }",
        "2 at -14.78",
        Description = "one bar number for all staves")]
    public void PartialBarLaterOnHasANumber(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    private const string Rit = @"\tweak bound-details.left.text ""rit."" \startTextSpan";

    // Words may have a dashed line up to a note; unlike with cresc., they are written again in the
    // next line
    [TestCase(
        "d4" + Rit + @" d d d\stopTextSpan", "1 words, dashes after them", Description = "rit.")]
    [TestCase(
        "d16" + Rit + @" d\stopTextSpan d8 d4 r2",
        "1 words, no dashes",
        Description = "short rit.")]
    [TestCase(
        "d1" + Rit + @" d d d d d d d d d\stopTextSpan",
        "3 words, dashes after them",
        Description = "rit. over a line break")]
    public void WordsWithADashedLine_DashLetterR(string notes, string expected)
    {
        Assert.That(Draw(new DashReader("letter r"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WordsWithADashedLine_RitOverATrillLine()
    {
        Assert.That(
            Draw(
                new HeightReader("letter r", "trill"),
                CMajor,
                "4/4",
                "d4" + Rit + @"\startTrillSpan d d d\stopTrillSpan\stopTextSpan"),
            Is.EqualTo("over"));
    }

    [Test]
    public void WordsWithADashedLine_WordsOverRit()
    {
        Assert.That(
            Draw(
                new HeightReader("letter a", "letter r"),
                CMajor,
                "4/4",
                "d4^\"a\"" + Rit + @" d d d\stopTextSpan"),
            Is.EqualTo("over"));
    }

    [Test]
    public void WordsWithADashedLine_RitUnderP()
    {
        Assert.That(
            Draw(
                new HeightReader("letter r", "p"),
                CMajor,
                "4/4",
                @"d4\p_" + Rit + @" d d d\stopTextSpan"),
            Is.EqualTo("under"));
    }

    [Test]
    public void WordsWithADashedLine_RitOfTheLowerVoice()
    {
        Assert.That(
            Draw(
                new HeightReader("letter r", "quarter stem up"),
                CMajor,
                "4/4",
                "<< { d'4 e f g } \\\\ { d,4" + Rit + @" d d d\stopTextSpan } >> r1"),
            Is.EqualTo("over"));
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

    // Those after a chord are over it, and nearer than those of its notes
    [Test]
    public void FingersAfterAChordAreOverIt()
    {
        Assert.That(
            Draw(new FingerReader(), CMajor, "4/4", "<c-1 e-2>4-3-4 r r2"),
            Is.EqualTo("3 4 2 over, 1 under"));
    }

    // They are under a fermata and a bow stroke, which are in this order, and over an articulation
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

    // Its first note becomes two, and the slur starts at the first of them
    [Test]
    public void SlurStartsAtTheFirstPieceOfANoteThatIsCut()
    {
        Assert.That(
            Draw(new SlurReader(), CMajor, "4/4", "b,2. b,2^( b,2.)"),
            Is.EqualTo("above all 3"));
    }

    // Words are over or under everything at their notes, and start where those do
    [Test]
    public void WordsAreOverOrUnderEverythingAtTheirNotes_Count()
    {
        Assert.That(
            Count("1 letter A, 1 letter b", CMajor, "4/4", @"c4^""A"" d_""b"" r2"),
            Is.EqualTo("1 letter A, 1 letter b"));
    }

    [TestCase(@"c4^""A"" r r2", "over all")]
    [TestCase(@"c'4^""A"" r r2", "over all")]
    [TestCase(@"c'4^""A""\fermata r r2", "over all")]
    [TestCase(@"c'4^""A""\downbow-1\trill r r2", "over all")]
    [TestCase(@"g4^""A""( a' g) r", "over all")]
    [TestCase(@"cis'4^""A"" r r2", "over all")]
    [TestCase(@"r4^""A"" r r2", "over all")]
    [TestCase(@"\tuplet 3/2 { c8 c^""A"" c } r2.", "over all")]
    public void WordsAreOverOrUnderEverythingAtTheirNotes_WordsOver(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("letter A"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"c4_""b"" r r2", "under all")]
    [TestCase(@"c,4_""b"" r r2", "under all")]
    [TestCase(@"c,4_""b""\ff r r2", "under all")]
    [TestCase(@"c,4\<_""b"" d\! r2", "under all")]
    [TestCase(@"<c,-1 e-2>4-""b"" r r2", "under all")]
    public void WordsAreOverOrUnderEverythingAtTheirNotes_WordsUnder(string notes, string expected)
    {
        Assert.That(Draw(new UnderReader("letter b"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WordsAreOverOrUnderEverythingAtTheirNotes_StartOfWords()
    {
        Assert.That(
            Draw(new LeftReader("letter A", "head"), CMajor, "4/4", @"r2. <c e>4^""A"""),
            Is.EqualTo("same place"));
    }

    // The first ones are the nearest, and those that would touch are at different heights
    [TestCase(@"c4^""A""^""b"" r r2", "under", Description = "two words over a note")]
    [TestCase(@"c4_""A""_""b"" r r2", "over", Description = "two words under a note")]
    [TestCase(@"c4^""A long one"" c^""b"" r2", "under", Description = "long words")]
    [TestCase(@"c4^""A"" c^""b"" r2", "same height", Description = "short words")]
    public void FirstWordsAreTheNearest(string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader("letter A", "letter b"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // There is room under long words that start over a high note
    [Test]
    public void ThereIsRoomUnderLongWordsThatStartOverAHighNote_WordsUnderLongOnes()
    {
        Assert.That(
            Draw(
                new HeightReader("letter A", "letter b"),
                CMajor,
                "4/4",
                @"c''4^""A long one"" c,^""b"" r2"),
            Is.EqualTo("over"));
    }

    [Test]
    public void ThereIsRoomUnderLongWordsThatStartOverAHighNote_TempoOverWords()
    {
        Assert.That(
            Draw(
                new HeightReader("letter A", "tempo quarter"),
                CMajor,
                "4/4",
                @"r4 \tempo 4 = 90 c^""A"" r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void ThereIsRoomUnderLongWordsThatStartOverAHighNote_StavesApartForWords()
    {
        Assert.That(
            Draw(new StaffDistanceReader(), CMajor, "4/4", @"c,1_""b""_""b""", @"a'1^""b"""),
            Is.EqualTo("more than 9 spaces"));
    }

    // A tempo mark is a note, a = of two lines, and a number, once over all of the staves
    [TestCase(@"\tempo 4 = 90 c4 d e f", "1 tempo quarter, 1 small 9, 1 small 0")]
    [TestCase(@"c4 \tempo 8.. = 100 d e f", "1 tempo eighth, 2 tempo dot, 1 small 1, 2 small 0")]
    [TestCase(@"\tempo 32 = 200 c1", "1 tempo thirty-second, 1 small 2, 2 small 0")]
    public void TempoMarkIsANote_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void TempoMarkIsANote_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "2 tempo quarter",
                CMajor,
                "4/4",
                @"\tempo 4 = 90 c2 d",
                @"\tempo 4 = 90 c4 \tempo 4 = 80 r2."),
            Is.EqualTo("2 tempo quarter"));
    }

    [TestCase(@"c4 \tempo 4 = 90 d r2", "over all", Description = "tempo")]
    [TestCase(@"c4 \tempo 4 = 90 c' r2", "over all", Description = "tempo over a high note")]
    [TestCase(@"c4 \tempo 4 = 90 c'\fermata r2", "over all", Description = "tempo over a fermata")]
    [TestCase(
        @"c16 \tempo 4 = 90 d \tempo 4 = 80 e \tempo 4 = 70 f r2.",
        "over all",
        Description = "tempos close together")]
    public void TempoMarkIsANote_OverTempoQuarter(string notes, string expected)
    {
        Assert.That(
            Draw(new OverReader("tempo quarter"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // The third one starts after the short second one ends, but the long first one is still there
    [Test]
    public void ThirdWordsStartAfterTheShortSecondOnes()
    {
        Assert.That(
            Draw(
                new StackReader(),
                CMajor,
                "4/4",
                @"\tempo 16.. = 999 c16 \tempo 1 = 20 d e f \tempo 1 = 30 g4 r2"),
            Is.EqualTo("3 heights"));
    }

    // A rehearsal mark is over everything, once for all staves, and in the middle of its barline
    [Test]
    public void RehearsalMarkIsOverEverything_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "1 letter A, 1 letter B",
                CMajor,
                "4/4",
                @"\mark \default d1 \mark \default d",
                @"d1 \mark 2 d"),
            Is.EqualTo("1 letter A, 1 letter B"));
    }

    [Test]
    public void RehearsalMarkIsOverEverything_MarkOverAKey()
    {
        Assert.That(
            DrawInClefs(
                new OverReader("letter A"),
                new[] { "Treble" },
                @"a \major",
                "4/4",
                @"\mark \default r1"),
            Is.EqualTo("over all"));
    }

    [TestCase(@"c4 \mark \default d r2", "over all")]
    [TestCase(@"c4 \mark \default c' r2", "over all")]
    [TestCase(@"c4 \mark \default c'\fermata r2", "over all")]
    [TestCase(@"c4 \mark \default \tempo 4 = 90 d r2", "over all")]
    [TestCase(@"c4 \mark \default d^""b"" r2", "over all")]
    [TestCase(@"\repeat volta 2 { r1 } \alternative { { \mark \default r1 } { r1 } }", "over all")]
    public void RehearsalMarkIsOverEverything_MarkOver(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("letter A"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void RehearsalMarkIsOverEverything_MarkAtABarline()
    {
        Assert.That(
            Draw(
                new MarkReader("letter A", 0.4 * 2.2 * 1.25 * Drawing.StaffSpace),
                CMajor,
                "4/4",
                @"d1 \mark \default d d"),
            Is.EqualTo("at barline 1"));
    }

    [Test]
    public void RehearsalMarkIsOverEverything_MarkAtARepeatSign()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "quarter stem down"),
                CMajor,
                "4/4",
                @"r1 \repeat volta 2 { \mark \default d4 r2. }"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void RehearsalMarkIsOverEverything_MarkInsideABar()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "eighth rest"),
                CMajor,
                "4/4",
                @"r8 \mark \default d4 r8 r2"),
            Is.EqualTo("farther right"));
    }

    // Not over the end of the line before
    [Test]
    public void MarkAtALineBreakIsNotOverTheEndOfTheLineBefore_MarkAtTheStartOfALine()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "common time"),
                CMajor,
                "4/4",
                @"r1 \break \mark \default r1"),
            Is.EqualTo("farther left"));
    }

    [TestCase(
        @"c16 \mark ""AAA"" d \mark 2 e f r2.", "under", Description = "marks close together")]
    [TestCase(
        @"d1 \mark \default d \mark \default d", "same height", Description = "marks at two bars")]
    public void MarkAtALineBreakIsNotOverTheEndOfTheLineBefore_HeightLetterAAndLetterB(
        string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader("letter A", "letter B"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Those of every voice count, but the same one only once
    [TestCase(
        @"<< { d'2 \mark \default d' } \\ { d4 \mark ""B"" d \mark \default d2 } >>",
        "1 letter A, 1 letter B")]
    [TestCase(
        @"<< { d'2 \tempo 4 = 90 d' } \\ { d4 \tempo ""L"" 4 = 80 d \tempo 4 = 90 d2 } >>",
        "2 tempo quarter, 1 letter L")]
    public void MarksOfEveryVoiceCount(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Here the second voice stands aside
    [Test]
    public void MarkWhereTheSecondVoiceStandsAside_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "1 tempo quarter",
                CMajor,
                "4/4",
                @"<< { c1 } \\ { \tempo 4 = 90 d1 } >>",
                @"\tempo 4 = 90 c1"),
            Is.EqualTo("1 tempo quarter"));
    }

    [TestCase(
        @"<< { d'1 d' d' } \\ { \textMark ""T"" d1 \segnoMark 1 d \codaMark 2 d \textEndMark"
            + @" ""F"" } >>",
        "1 segno, 2 coda, 1 letter T, 1 letter F")]
    [TestCase(@"<< { d'1 } \\ { \numericTimeSignature d1 } >>", "0 common time")]
    [TestCase(@"<< { d'1 d' } \\ { d1 \repeat volta 2 { d } } >> d", "4 repeat dot")]
    public void MarkWhereTheSecondVoiceStandsAside_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The first segno is one sign, the second is two, and the third has its number between two
    [Test]
    public void FirstSegnoIsOneSign_CountInTwoStaves()
    {
        Assert.That(
            Count(
                "1 segno, 2 coda",
                CMajor,
                "4/4",
                @"d1 \segnoMark 1 d \codaMark 2 d",
                @"d1 \segnoMark 1 d d"),
            Is.EqualTo("1 segno, 2 coda"));
    }

    [Test]
    public void FirstSegnoIsOneSign_ThirdSegno()
    {
        Assert.That(
            Draw(new CountReader("2 segno, 1 letter 3"), CMajor, "4/4", @"d1 \segnoMark 3 d"),
            Is.EqualTo("2 segno, 1 letter 3"));
    }

    [Test]
    public void FirstSegnoIsOneSign_SegnoAtABarline()
    {
        Assert.That(
            Draw(new MarkReader("segno", 0.65 * 300), CMajor, "4/4", @"d1 \segnoMark 1 d d"),
            Is.EqualTo("at barline 1"));
    }

    [Test]
    public void FirstSegnoIsOneSign_TwoCodasAtABarline()
    {
        Assert.That(
            Draw(new BarlineReader("coda"), CMajor, "4/4", @"d1 \codaMark 2 d"),
            Is.EqualTo("barlines after it: 3"));
    }

    // Between two lines a coda is at the end of the first one, and a segno at the start of the
    // second
    [Test]
    public void BetweenTwoLinesACodaIsAtTheEndOfTheFirstOne_CodaAtALineBreak()
    {
        Assert.That(
            Draw(new MarkReader("coda", 0.65 * 300), CMajor, "4/4", @"d1 d \codaMark 1 \break d"),
            Is.EqualTo("at barline 2"));
    }

    [Test]
    public void BetweenTwoLinesACodaIsAtTheEndOfTheFirstOne_SegnoAtALineBreak()
    {
        Assert.That(
            Draw(new LeftReader("segno", "F clef"), CMajor, "4/4", @"d1 d \segnoMark 1 \break d"),
            Is.EqualTo("farther left"));
    }

    [TestCase(@"d1 \segnoMark 1 \break d \codaMark 1 \break d", "1 segno, 1 coda")]
    [TestCase(@"d1 d \segnoMark 1", "1 segno")]
    public void BetweenTwoLinesACodaIsAtTheEndOfTheFirstOne_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // From the staff up: words, a tempo, a sign and a mark
    [Test]
    public void OrderOfWhatIsOverTheStaff_MarkOverASegno()
    {
        Assert.That(
            Draw(
                new HeightReader("letter A", "segno"),
                CMajor,
                "4/4",
                @"d1 \segnoMark 1 \mark \default d"),
            Is.EqualTo("over"));
    }

    [Test]
    public void OrderOfWhatIsOverTheStaff_SegnoOverATempo()
    {
        Assert.That(
            Draw(
                new HeightReader("segno", "tempo quarter"),
                CMajor,
                "4/4",
                @"d1 \segnoMark 3 \tempo 4 = 90 d"),
            Is.EqualTo("over"));
    }

    [Test]
    public void OrderOfWhatIsOverTheStaff_SegnoOverWords()
    {
        Assert.That(
            Draw(
                new HeightReader("segno", "letter e"),
                CMajor,
                "4/4",
                @"d1 \segnoMark 1 \textEndMark ""Fine"" d"),
            Is.EqualTo("over"));
    }

    [Test]
    public void OrderOfWhatIsOverTheStaff_CodaOverAHighNote()
    {
        Assert.That(
            Draw(new OverReader("coda"), CMajor, "4/4", @"r2. a'4 \codaMark 1 r1"),
            Is.EqualTo("over all"));
    }

    // Words start where their barline or note does, and at the start of a line where the staff does
    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsAtABarline()
    {
        Assert.That(
            Draw(new BarlineReader("letter A"), CMajor, "4/4", @"d1 \textMark ""A"" d"),
            Is.EqualTo("barlines after it: 2"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsInsideABar()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "quarter stem down"),
                CMajor,
                "4/4",
                @"r2 \textMark ""A"" d4 r"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsAtTheStartOfALine()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "F clef"),
                CMajor,
                "4/4",
                @"\textMark ""A"" d1",
                @"d1 \break \textMark ""A"" d"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsOverAHighNote()
    {
        Assert.That(
            Draw(new OverReader("letter A"), CMajor, "4/4", @"r2. \textMark ""A"" a'4 r1"),
            Is.EqualTo("over all"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsAtBothSidesOfABarline()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "letter B"),
                CMajor,
                "4/4",
                @"d1 \textMark ""A"" \textEndMark ""B"" d"),
            Is.EqualTo("farther right"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_LongWordsAtABarline()
    {
        Assert.That(
            Draw(
                new HeightReader("letter A", "letter B"),
                CMajor,
                "4/4",
                @"d16 \textMark ""AAAAAA"" d \textMark ""B"" d8 d4 d2"),
            Is.EqualTo("under"));
    }

    // Words end where their barline does
    [Test]
    public void WordsEndWhereTheirBarlineDoes_EndWords()
    {
        Assert.That(
            Draw(
                new LeftReader("letter F", "quarter stem down"),
                CMajor,
                "4/4",
                @"r2. r8 \textEndMark ""Fine"" d8 r1",
                @"r2. d4 r1"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void WordsEndWhereTheirBarlineDoes_EndWordsBeforeABarline()
    {
        Assert.That(
            Draw(new BarlineReader("letter e"), CMajor, "4/4", @"d1 \textEndMark ""Fine"" d"),
            Is.EqualTo("barlines after it: 3"));
    }

    [Test]
    public void WordsEndWhereTheirBarlineDoes_EndWordsOverAHighNote()
    {
        Assert.That(
            Draw(new OverReader("letter e"), CMajor, "4/4", @"r2. a'4 \textEndMark ""e"" r1"),
            Is.EqualTo("over all"));
    }

    // Its words are letters, and what is after them is in parentheses, a letter each too
    [TestCase(
        @"\tempo ""All"" 4 = 90 c4 d e f",
        "1 letter A, 2 letter l, 1 letter (, 1 letter ), 1 tempo quarter, 1 small 9")]
    [TestCase(@"c4 \tempo ""a a"" d e f", "2 letter a, 0 letter (, 0 letter ), 0 tempo quarter")]
    public void WordsOfATempoAreLetters_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WordsOfATempoAreLetters_CountInTwoStaves()
    {
        Assert.That(
            Count("1 letter a", CMajor, "4/4", @"\tempo ""a"" d1", @"\tempo ""a"" d1"),
            Is.EqualTo("1 letter a"));
    }

    [Test]
    public void WordsOfATempoAreLetters_WordsThenATempo()
    {
        Assert.That(
            Draw(
                new OrderReader("letter A", "letter (", "tempo quarter", "small 9",
                    "letter )"),
                CMajor,
                "4/4",
                @"\tempo ""A"" 4 = 90 c1"),
            Is.EqualTo("in order"));
    }

    [Test]
    public void WordsOfATempoAreLetters_ASpaceBetweenWords()
    {
        Assert.That(
            Draw(new OrderReader("letter a", "letter b"), CMajor, "4/4", @"\tempo ""a b"" c1"),
            Is.EqualTo("in order, 2 letters apart"));
    }

    [TestCase(@"c4 \tempo ""A"" c' r2", "over all", Description = "words over a high note")]
    [TestCase(@"c4 \tempo ""A"" c'\fermata r2", "over all", Description = "words over a fermata")]
    [TestCase(
        @"c16 \tempo 4 = 90 d \tempo ""A"" e f r2.",
        "over all",
        Description = "words over a tempo")]
    public void WordsOfATempoAreLetters_OverLetterA(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("letter A"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"c16 \tempo ""Allegro"" d \tempo 4 = 90 e f r2.",
        "over all",
        Description = "a tempo over words")]
    [TestCase(
        @"\tempo 4 = 90 r8 \key a \major r8 r4 r2",
        "over all",
        Description = "tempo over a change of key")]
    [TestCase(
        @"r1 r1 r1 r2.. \tempo 4 = 90 r8 \key a \major r1",
        "over all",
        Description = "tempo at the end of a line")]
    public void WordsOfATempoAreLetters_OverTempoQuarter(string notes, string expected)
    {
        Assert.That(
            Draw(new OverReader("tempo quarter"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void WordsOfATempoAreLetters_FirstWords()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "common time"),
                CMajor,
                "4/4",
                @"\tempo ""A"" 4 = 90 c4 r r2"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WordsOfATempoAreLetters_LaterWords()
    {
        Assert.That(
            Draw(
                new LeftReader("letter A", "quarter stem down"),
                CMajor,
                "4/4",
                @"r2. \tempo ""A"" d4"),
            Is.EqualTo("same place"));
    }

    // The first one is over the time signature, and the others where their notes start
    [Test]
    public void FirstTempoIsOverTheTimeSignature_FirstTempo()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "common time"),
                CMajor,
                "4/4",
                @"\tempo 4 = 90 c4 r r2"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void FirstTempoIsOverTheTimeSignature_LaterTempo()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "quarter stem down"),
                CMajor,
                "4/4",
                @"r2. \tempo 4 = 90 d4"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void FirstTempoIsOverTheTimeSignature_TempoOfTheLowerStaff()
    {
        Assert.That(
            Draw(
                new LeftReader("tempo quarter", "quarter stem down"),
                CMajor,
                "4/4",
                "r1",
                @"r2. \tempo 4 = 90 d4"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void FirstTempoIsOverTheTimeSignature_StavesWithATempo()
    {
        Assert.That(
            Draw(
                new StaffDistanceReader(),
                CMajor,
                "4/4",
                @"\tempo 4 = 90 d1",
                @"d2 \tempo 4 = 80 d2"),
            Is.EqualTo("9 spaces"));
    }

    // Staves move apart to make room for what is between them
    [TestCase("d1", "9 spaces", Description = "staves")]
    [TestCase(@"d1\p", "9 spaces", Description = "staves with a p")]
    public void StavesMoveApartToMakeRoomForWhatIsBetweenThem(string upper, string expected)
    {
        Assert.That(
            Draw(new StaffDistanceReader(), CMajor, "4/4", upper, "d1"),
            Is.EqualTo(expected));
    }

    // Only the line at the start joins all staves; a piano has a brace, unless it is a single
    // staff, and barlines through all of its staves, and is a bit away from the next one
    [TestCase("", 2, "start 13; brace ; end 4 4; apart 9")]
    [TestCase("(0, 1)", 2, "start 13; brace 13; end 13; apart 9")]
    [TestCase("(1, 2)", 3, "start 22; brace 13; end 4 13; apart 9 9")]
    [TestCase("(0, 1)", 3, "start 23.5; brace 13; end 13 4; apart 9 10.5")]
    [TestCase("(0, 1), (2, 4)", 5, "start 41.5; brace 13 22; end 13 22; apart 9 10.5 9 9")]
    [TestCase("(0, 0)", 2, "start 14.5; brace ; end 4 4; apart 10.5")]
    public void OnlyTheLineAtTheStartJoinsAllStaves(string pianos, int staves, string expected)
    {
        Assert.That(JoinStaves(pianos, staves), Is.EqualTo(expected));
    }

    // Notes on the other staff go by its clef, 18 steps down, and so do rests, also after a barline
    // and after a new system starts
    [TestCase(
        @"c''4 \left c d \right e'",
        "s1",
        "quarter stem up: -15 0, quarter stem down: 5 -14",
        Description = "notes")]
    [TestCase(
        @"c''2. \left c4 | \break c4 r2.",
        "s1 s1",
        "quarter stem up: -15 -55, quarter stem down:",
        Description = "over a new system")]
    [TestCase(
        @"<< { c''4 \left e } \\ { c'4 c' } >> r2",
        "s1",
        "quarter stem up: 5 -17.6, quarter stem down: -2 -2",
        Description = "two voices")]
    public void NotesOnTheOtherStaff_StepQuarterStemUpAndQuarterStemDown(
        string rightHand, string leftHand, string expected)
    {
        Assert.That(
            DrawPiano(new StepReader("quarter stem up", "quarter stem down"), rightHand, leftHand),
            Is.EqualTo(expected));
    }

    [Test]
    public void NotesOnTheOtherStaff_OverABarline()
    {
        Assert.That(
            DrawPiano(
                new StepReader("half stem up", "half stem down"), @"c''2. \left c2 c'2.", "s1 s1"),
            Is.EqualTo("half stem up:, half stem down: 5 -8"));
    }

    // Every staff has accidentals of its own
    [Test]
    public void EveryStaffHasAccidentalsOfItsOwn_TheSameNoteTwice()
    {
        Assert.That(
            DrawPiano(new CountReader("2 sharp"), @"fis'4 \left fis' fis' \right fis'", "s1"),
            Is.EqualTo("2 sharp"));
    }

    [Test]
    public void EveryStaffHasAccidentalsOfItsOwn_AfterTheOtherHand()
    {
        Assert.That(
            DrawPiano(new CountReader("1 sharp, 1 natural"), @"r2 \left f4 f4", "fis2 s2"),
            Is.EqualTo("1 sharp, 1 natural"));
    }

    [TestCase(@"\left gis1", "two columns", Description = "beside the other hand")]
    [TestCase(@"\left gis'1", "one column", Description = "far from the other hand")]
    public void EveryStaffHasAccidentalsOfItsOwn_CrossingSign(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingSignReader(), rightHand, "eis1"), Is.EqualTo(expected));
    }

    // Beams go between the staves when there is room for them, and else on one side
    [TestCase(
        @"c''8 \left c \right c'' \left c r2",
        "down up down up with 1 of 1 beams between",
        Description = "far apart")]
    [TestCase(
        @"c''16 \left c c c r2.",
        "down up up up with 2 of 2 beams between",
        Description = "sixteenths")]
    [TestCase(
        @"e'8 \left d \right e' \left d r2",
        "down up down up with 1 of 1 beams between",
        Description = "just far enough")]
    [TestCase(
        @"e'8 \left e \right e' \left e r2",
        "up up up up with 0 of 1 beams between",
        Description = "too near")]
    [TestCase(
        @"b'8 \left b \right b' \left b r2",
        "down down down down with 0 of 1 beams between",
        Description = "too near, but higher")]
    [TestCase(
        @"<< { c'''4 c''' } \\ { c''8 \left c \right c'' \left c } >> r2",
        "down down down down with 0 of 1 beams between",
        Description = "one of two voices")]
    public void BeamsBetweenStaves(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingBeamReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // Staves do not move apart for them, but for the notes themselves
    [TestCase(@"c''8 \left c \right c'' \left c r2", "9 spaces", Description = "room for a beam")]
    [TestCase(@"c''2( \left c)", "9 spaces", Description = "room for a slur")]
    [TestCase(@"\left c'''1", "more than 9 spaces", Description = "room for a high note")]
    public void StavesDoNotMoveApartForBeams(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new StaffDistanceReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // Marks are around the staff that their note is on, and a hairpin under the lower one of two
    [TestCase(@"c''2 \left c\fermata\p", "fermata between, p under", Description = "marks")]
    [TestCase(
        @"c''2\fermata\p \left c",
        "fermata over, p between",
        Description = "marks on the right staff")]
    [TestCase(@"c''2\p\< \left c\!", "p under", Description = "a hairpin")]
    [TestCase(@"\tuplet 3/2 { c''8 \left c c } r2.", "triplet between", Description = "a triplet")]
    public void MarksOfNotesOnTheOtherStaff(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingMarkReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // A score has to have the staff that a note goes to
    [TestCase(1, "start 13; brace ; end 4 4; apart 9")]
    [TestCase(2, "nothing is drawn")]
    public void ScoreHasToHaveTheStaffThatANoteGoesTo(int staff, string expected)
    {
        Assert.That(DrawNoteOnStaff(staff), Is.EqualTo(expected));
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
        @"\stemUp << { \stemDown f8 g } \\ { c8 b, } >> f8 g r2",
        "down down down down up up",
        Description = "after two voices")]
    public void StemsOfABeamByHand(string notes, string expected)
    {
        Assert.That(Draw(new HandStemReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A stem that points away from the other staff keeps the whole beam on one side
    [TestCase(
        @"c''8 \left \stemUp c \right \stemNeutral c'' \left c r2",
        "down up down up with 1 of 1 beams between",
        Description = "stem into the gap")]
    [TestCase(
        @"c''8 \left \stemDown c \right \stemNeutral c'' \left c r2",
        "down down down down with 0 of 1 beams between",
        Description = "stem away from the gap")]
    public void StemThatPointsAwayFromTheOtherStaff(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingBeamReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // Slurs and ties by hand; a ^( or _( is stronger
    [TestCase(@"\slurUp b,4( g, b,) r", "above all 3", Description = "slur up")]
    [TestCase(@"\slurDown f4( b f) r", "below all 3", Description = "slur down")]
    [TestCase(@"\slurDown b,4^( g, b,) r", "above all 3", Description = "slur by hand")]
    [TestCase(@"b,4( \slurUp g, b,) r", "below all 3", Description = "changed under the slur")]
    [TestCase(@"\stemUp f4( b f) r", "below all 3", Description = "slur at a set stem")]
    public void SlursAndTiesByHand_Slur(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\tieUp b,2~ b,", "up", Description = "tie up")]
    [TestCase(@"\tieUp <c e>2~ q", "up, up", Description = "ties up")]
    [TestCase(@"\tieUp b,4~ b, \tieNeutral b,~ b,", "up, down", Description = "tie neutral")]
    [TestCase(@"b,2~ \tieUp b,", "down", Description = "tie changed too late")]
    [TestCase(
        @"<< { \tieDown b2~ b } \\ { \tieUp c2~ c } >>",
        "down, up",
        Description = "ties of voices")]
    public void SlursAndTiesByHand_Tie(string notes, string expected)
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void SlursAndTiesByHand_OpenTie()
    {
        Assert.That(
            Draw(new OpenTieReader(), CMajor, "4/4", @"\tieUp b,1\laissezVibrer"),
            Is.EqualTo("after 0 down"));
    }

    // Between the two voices, not around the other one
    [Test]
    public void SlurByHandBetweenTheTwoVoices()
    {
        Assert.That(
            Draw(
                new SlurReader("quarter stem down"),
                CMajor,
                "4/4",
                @"<< { \slurDown b4( a b) r } \\ { c4 c c r } >>"),
            Is.EqualTo("above all 3"));
    }

    // Whose stems go the other way, or the same one
    [Test]
    public void SlurToANoteWhoseStemGoesTheOtherWay_Beside()
    {
        Assert.That(
            Draw(
                new BesideReader(), CMajor, "4/4", @"<< { \stemDown f4 } \\ { \stemUp f4 } >> r2."),
            Is.EqualTo("same"));
    }

    [TestCase(
        @"<< { \stemDown f4 } \\ { \stemUp c4 } >> r2.",
        "up at 34, down at 0",
        Description = "swapped stems")]
    [TestCase(
        @"<< { \stemDown a4 } \\ { \stemUp g,4 } >> r2.",
        "up at 34, down at 0",
        Description = "swapped stems far apart")]
    [TestCase(
        @"<< { f4 } \\ { \stemUp c4 } >> r2.", "up at 0, up at 0", Description = "both stems up")]
    public void SlurToANoteWhoseStemGoesTheOtherWay_BothStems(string notes, string expected)
    {
        Assert.That(Draw(new BothStemsReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // These are not in order, or have staves that are not there
    [TestCase("(2, 3), (0, 1)", 4, "nothing is drawn")]
    [TestCase("(0, 1), (1, 2)", 3, "nothing is drawn")]
    [TestCase("(1, 0)", 2, "nothing is drawn")]
    [TestCase("(1, 2)", 2, "nothing is drawn")]
    public void PianosWithWrongStavesAreNotDrawn_JoinStaves(
        string pianos, int staves, string expected)
    {
        Assert.That(JoinStaves(pianos, staves), Is.EqualTo(expected));
    }

    [Test]
    public void PianosWithWrongStavesAreNotDrawn_StavesFarApart()
    {
        Assert.That(
            Draw(new StaffDistanceReader(), CMajor, "4/4", @"c,1\p", "a'1"),
            Is.EqualTo("more than 9 spaces"));
    }

    // Ties curve away from the stems
    [TestCase("b,2~ b,2", "down", Description = "tie under stems up")]
    [TestCase("f2~ f2", "up", Description = "tie over stems down")]
    public void TiesCurveAwayFromTheStems(string notes, string expected)
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // So do those to nothing and from nothing
    [Test]
    public void OpenTiesCurveAwayFromTheStems()
    {
        Assert.That(
            Draw(
                new TieReader(),
                CMajor,
                "4/4",
                @"b,4\laissezVibrer b,\repeatTie f\laissezVibrer f\repeatTie"),
            Is.EqualTo("down, down, up, up"));
    }

    // They have room of their own; in a chord the lower half curves down
    [TestCase(
        @"<f a>16\laissezVibrer <f a> <f a> <fis ais>\repeatTie r2.",
        "after 2 down, after 2 up, after 6 down, after 6 up",
        Description = "open ties of fast chords")]
    [TestCase(
        @"f8[\laissezVibrer fis] r2.",
        "after 1 up",
        Description = "an open tie after a beamed note")]
    [TestCase(
        @"r2. <fis ais>4\repeatTie",
        "after 0 down, after 0 up",
        Description = "open ties before sharps")]
    [TestCase(
        @"<b, d f>8.\laissezVibrer r8 r16 r8 r2",
        "after 3 down, after 3 down, after 3 up",
        Description = "open ties before a rest")]
    public void OpenTiesHaveRoomOfTheirOwn(string notes, string expected)
    {
        Assert.That(Draw(new OpenTieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A note that is cut has them at its ends
    [Test]
    public void NoteThatIsCutHasOpenTiesAtItsEnds()
    {
        Assert.That(
            Count("3 tie", CMajor, "4/4", @"r2. d2\repeatTie\laissezVibrer r2."),
            Is.EqualTo("3 tie"));
    }

    // Where the clef changes in between, the two stems may differ, and the first one decides
    [Test]
    public void WhereTheClefChangesInBetween_TieFromAStemUp()
    {
        Assert.That(
            DrawInClefs(new TieReader(), new[] { "Treble" }, CMajor, "4/4", @"c'2~ \clef bass c'2"),
            Is.EqualTo("down"));
    }

    [Test]
    public void WhereTheClefChangesInBetween_TieFromAStemDown()
    {
        Assert.That(
            DrawInClefs(new TieReader(), new[] { "Bass" }, CMajor, "4/4", @"c'2~ \clef treble c'2"),
            Is.EqualTo("up"));
    }

    // A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
    // e one above it and g three
    [TestCase("b,8 e8", "above 2 heads", Description = "beam of b, and e")]
    [TestCase("b,8 g8", "below 2 heads", Description = "beam of b, and g")]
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

    // With as many up as down, the notes farther away in all decide
    [TestCase("b,8[ b, f e] r2", "above 4 heads", Description = "beam of low notes")]
    [TestCase("b,8[ c f f] r2", "below 4 heads", Description = "beam of high notes")]
    [TestCase("b,8[ f] r4 r2", "below 2 heads", Description = "beam of b, and f")]
    public void WithAsManyUpAsDownTheNotesFartherAwayDecide(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A rest counts as a stem down, but an s does not
    [TestCase("c8[ <b, f> c] r r2", "above 4 heads", Description = "beam without a rest")]
    [TestCase("c8[ r <b, f> c] r2", "below 4 heads", Description = "beam with a rest")]
    [TestCase("c8[ s <b, f> c] r2", "above 4 heads", Description = "beam with an s")]
    public void RestCountsAsAStemDown(string notes, string expected)
    {
        Assert.That(Draw(new BeamReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    private const string TwelveBars = @"\new Staff { \clef bass \repeat unfold 12 { d4 d d d }"
        + @" }";

    // On pages every line but the last one goes from margin to margin, with as many bars as fit;
    // the paper of these tests has room for two systems of one staff
    [TestCase(0, TwelveBars, "2 lines, 0 from the margin", Description = "the first page")]
    [TestCase(1, TwelveBars, "1 lines, -8 from the margin", Description = "the last page")]
    [TestCase(9, TwelveBars, "no page", Description = "no more pages")]
    [TestCase(
        0,
        @"\new Staff { d1 d \pageBreak d d }",
        "1 lines, 0 from the margin",
        Description = "a \\pageBreak")]
    public void Pages_Page(int page, string staves, string expected)
    {
        Assert.That(DrawPage(new PageReader(), page, staves), Is.EqualTo(expected));
    }

    [Test]
    public void Pages_AfterAPageBreak()
    {
        Assert.That(
            DrawPage(new CountReader("2 whole"), 1, @"\new Staff { d1 d \pageBreak d d }"),
            Is.EqualTo("2 whole"));
    }

    // Without pages it is only a new line
    [Test]
    public void WithoutPagesAPageBreakIsOnlyANewLine()
    {
        Assert.That(
            DrawScore(
                new CountReader("2 F clef"), @"\new Staff { \clef bass d1 d \pageBreak d d }"),
            Is.EqualTo("2 F clef"));
    }

    // Lines are as long with a name in front of them, and one that a \break ends after one bar is
    // spread out too
    [Test]
    public void LinesAreAsLongWithANameInFrontOfThem()
    {
        Assert.That(
            DrawPage(
                new PageReader(),
                0,
                @"\new Staff " + Violin + @"{ d1 \break \repeat unfold 30 { d1 } }"),
            Is.EqualTo("2 lines, 0 from the margin"));
    }

    // A bar that is too wide is squeezed
    [Test]
    public void BarThatIsTooWideIsSqueezed()
    {
        Assert.That(
            DrawPage(new PageReader(), 0, @"\new Staff { \repeat unfold 32 { d32 } d1 }"),
            Is.EqualTo("2 lines, -49 and 0 from the margin"));
    }

    private const string Header = @"\header { title = ""Sonata"" composer = ""Nobody"" }";

    // The title is on the first page, and the others have a number, on the outer side of a book
    [Test]
    public void WordsAndNumbersOnPages_WordsOnTheFirstPage()
    {
        Assert.That(
            DrawPage(new WordsReader(), 0, TwelveBars, Header),
            Is.EqualTo("Sonata over the middle, Nobody up to the right end, 5 at -5.78"));
    }

    [Test]
    public void WordsAndNumbersOnPages_TheNumberOfTheSecondPage()
    {
        Assert.That(
            DrawPage(new PageNumberReader(), 1, TwelveBars, Header),
            Is.EqualTo("2 at the left"));
    }

    [Test]
    public void WordsAndNumbersOnPages_TheNumberOfTheThirdPage()
    {
        Assert.That(
            DrawPage(new PageNumberReader(), 2, @"\new Staff { d1 \pageBreak d1 \pageBreak d1 }"),
            Is.EqualTo("3 at the right"));
    }

    // A system that is taller than the page still gets a page of its own
    [Test]
    public void SystemThatIsTallerThanThePageStillGetsAPageOfItsOwn()
    {
        Assert.That(
            DrawPage(
                new PageReader(),
                1,
                @"\new Staff { d1 \break d1 } \new Staff { d1 d1 } \new Staff { d1 d1 } \new"
                    + @" Staff { d1 d1 }"),
            Is.EqualTo("4 lines, -49 from the margin"));
    }

    // In a window, music that fits is one drawing of its own size, and any other has pages that are
    // as large as the window; this one is 600 by 300 pixels
    [TestCase(@"\new Staff { d1 d d d d }", "1, smaller", Description = "short music")]
    [TestCase(
        @"\new Staff { \repeat unfold 80 { d4 d d d } }",
        "5, as large",
        Description = "long music")]
    [TestCase(
        @"\new Staff { d1 \pageBreak d }",
        "2, as large",
        Description = "a \\pageBreak in short music")]
    [TestCase(
        @"\new Staff { << { d1 } \\ { b,1 \pageBreak } >> d1 }",
        "2, as large",
        Description = "a \\pageBreak in a second voice")]
    public void PagesInAWindow(string staves, string expected)
    {
        Assert.That(PagesInWindow(staves), Is.EqualTo(expected));
    }

    // Where each page starts, in quarters after the first note, also when that is in a pickup
    [TestCase(@"\new Staff { d1 d \pageBreak d \pageBreak d }", "0, 8, 12")]
    [TestCase(@"\new Staff { \partial 4 d4 d1 \pageBreak d }", "0, 5")]
    [TestCase(@"\new Staff { d1 \pageBreak d } \new Staff { R1*2 }", "0, 4")]
    [TestCase(@"\new Staff { \partial 4 d4 d1 }", "0")]
    public void WhereEachPageStarts(string staves, string expected)
    {
        Assert.That(PageStarts(staves), Is.EqualTo(expected));
    }

    /// <summary>How many there are of each thing named in the text, such as "1 tie, 2 sharp"
    /// </summary>
    private string Count(string things, string key, string meter, params string[] parts)
    {
        return Draw(new CountReader(things), key, meter, parts);
    }

    /// <summary>What the reader sees in the drawing of these parts, each on its own staff with a
    /// bass clef</summary>
    private string Draw(IDrawingReader reader, string key, string meter, params string[] parts)
    {
        return DrawInClefs(reader, BassClefs(parts.Length), key, meter, parts);
    }

    /// <summary>The same with a clef for each part</summary>
    private string DrawInClefs(
        IDrawingReader reader, string[] clefs, string key, string meter, params string[] parts)
    {
        return DrawStaves(reader, "", clefs, key, meter, parts);
    }

    /// <summary>What the reader sees in a whole score</summary>
    private string DrawScore(IDrawingReader reader, string staves, string header = "")
    {
        return Read(reader, "svg_of(" + music.Score(staves, header) + ")");
    }

    /// <summary>The same for one of its pages, counted from 0</summary>
    private string DrawPage(IDrawingReader reader, int page, string staves, string header = "")
    {
        return Read(reader, "page_of(" + music.Score(staves, header) + ", " + page + ")");
    }

    /// <summary>A piano: the music of its right hand, which can go to the "left" staff, and that of
    /// its left hand, both in C major</summary>
    private string DrawPiano(IDrawingReader reader, string rightHand, string leftHand)
    {
        string staves = @"\new PianoStaff << \new Staff = ""right"" { \clef treble " + rightHand
            + @" } \new Staff = ""left"" { \clef bass " + leftHand + " } >>";
        staves = staves.Replace(@"\left", @"\change Staff = ""left""");
        staves = staves.Replace(@"\right", @"\change Staff = ""right""");
        return DrawScore(reader, staves);
    }

    /// <summary>Two staves, where the note of the first one is on the staff at this place</summary>
    private string DrawNoteOnStaff(int staff)
    {
        string score = music.Score(@"\new Staff { \clef bass c1 } \new Staff { \clef bass c1 }");
        return Read(new JoinReader(), "svg_on_staff(" + score + ", " + staff + ")");
    }

    /// <summary>How the staves are joined, when each of them is a whole rest; "(0, 1)" is a piano
    /// of the top two</summary>
    private string JoinStaves(string pianos, int staves)
    {
        string[] parts = new string[staves];
        for (int i = 0; i < staves; i++) parts[i] = "r1";
        return DrawStaves(new JoinReader(), pianos, BassClefs(staves), CMajor, "4/4", parts);
    }

    private string PageStarts(string staves)
    {
        return Answer("page_starts(" + music.Score(staves) + ")");
    }

    /// <summary>How many drawings a window has for the music, and how large they are</summary>
    private string PagesInWindow(string staves)
    {
        return Answer("in_window(" + music.Score(staves) + ")");
    }

    private string DrawStaves(
        IDrawingReader reader, string pianos, string[] clefs, string key, string meter,
        string[] parts)
    {
        List<string> staves = new List<string>();
        foreach (string part in parts) staves.Add(music.Part(part));
        List<string> constants = new List<string>();
        // Treble -> Clef::TREBLE
        foreach (string clef in clefs) constants.Add("Clef::" + clef.ToUpperInvariant());
        return Read(reader, "svg(" + LunaMusic.Key(key) + ", " + LunaMusic.Meter(meter)
            + ", &[" + string.Join(", ", constants) + "], &[" + string.Join(", ", staves) + "], &["
            + pianos + "])");
    }

    private static string[] BassClefs(int count)
    {
        string[] clefs = new string[count];
        for (int i = 0; i < count; i++) clefs[i] = "Bass";
        return clefs;
    }

    private string Read(IDrawingReader reader, string question)
    {
        return reader.Read(new Drawing(Answer(question)));
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates = { "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi" };
        return music.Ask("drawing", crates, Rust, questions);
    }

    /// <summary>The functions in Rust that the questions call</summary>
    private const string Rust = """
        use diana_glyph_spi::{Bounds, GlyphSource, Outline};
        use diana_music::*;

        /// Every glyph is a small box whose path names its code point, so the SVG says what was drawn
        struct NamedBoxes;

        impl GlyphSource for NamedBoxes {
            fn outline(&self, character: char) -> Option<Outline> {
                Some(Outline {
                    svg_path: format!("M0 0 H300 V250 H0 Z glyph-{:X}", character as u32),
                    bounds: Bounds { x_min: 0.0, y_min: 0.0, x_max: 300.0, y_max: 250.0 },
                })
            }

            fn advance(&self, _: char) -> Option<f32> {
                Some(400.0)
            }

            fn units_per_em(&self) -> f32 {
                1000.0
            }
        }

        /// A staff for each clef and its music; each piano is the places of its top and bottom staff
        fn svg(
            key: Key,
            meter: Meter,
            clefs: &[Clef],
            parts: &[&[Event]],
            pianos: &[(usize, usize)],
        ) -> String {
            let staves = clefs.iter().zip(parts).map(|(clef, events)| Staff {
                name: InstrumentName::default(),
                clef: *clef,
                key,
                time: meter.time,
                pickup: meter.pickup,
                events: events.to_vec(),
            }).collect();
            let pianos = pianos.iter().map(|&(first, last)| PianoStaff {
                first,
                last,
                name: InstrumentName::default(),
            }).collect();
            svg_of(&Score { title: None, composer: None, staves, pianos })
        }

        /// The score with the only note of its first staff on this one
        fn svg_on_staff(score: &Score, staff: usize) -> String {
            let mut score = score.clone();
            let note = score.staves[0].events[0].clone();
            score.staves[0].events = vec![note.with_staff(staff)];
            svg_of(&score)
        }

        const RASTRAL: diana_rastral_spi::Rastral = diana_rastral_spi::Rastral {
            staff_height_mm: 7.0,
            line_count: 5,
            line_thickness_mm: 0.15,
        };

        fn engraver() -> diana_gfx::Engraver {
            diana_gfx::Engraver::new(diana_gfx::Fonts {
                music: Box::new(NamedBoxes),
                text: Box::new(NamedBoxes),
                bold_text: Box::new(NamedBoxes),
                italic_text: Box::new(NamedBoxes),
            })
        }

        fn svg_of(score: &Score) -> String {
            engraver().score(&RASTRAL, score).map(|drawing| drawing.svg).unwrap_or_default()
        }

        /// Where its pages in a window start, in quarters after its first note
        fn page_starts(score: &Score) -> String {
            let pages = engraver().window_pages(&RASTRAL, score, 600.0, 300.0).unwrap_or_default();
            let mut starts: Vec<String> = Vec::new();
            for page in &pages {
                starts.push((page.start / Duration::Quarter.ticks()).to_string());
            }
            starts.join(", ")
        }

        /// How many drawings the score has in a window, and whether they are as large as it
        fn in_window(score: &Score) -> String {
            let pages = engraver().window_pages(&RASTRAL, score, 600.0, 300.0).unwrap_or_default();
            let mut size = "as large";
            for page in &pages {
                if (page.width_px - 600.0).abs() > 0.1 || (page.height_px - 300.0).abs() > 0.1 {
                    size = if page.width_px <= 600.0 && page.height_px <= 300.0 {
                        "smaller"
                    } else {
                        "larger"
                    };
                }
            }
            format!("{}, {size}", pages.len())
        }

        /// The page at this place, from 0, on paper that is small enough for short music
        fn page_of(score: &Score, page: usize) -> String {
            let paper = diana_gfx::Paper {
                width_mm: 120.0,
                height_mm: 50.0,
                side_margin_mm: 10.0,
                end_margin_mm: 5.0,
            };
            let pages = engraver().pages(&RASTRAL, score, paper).unwrap_or_default();
            pages.get(page).map(|page| page.svg.clone()).unwrap_or_default()
        }
        """;
}
