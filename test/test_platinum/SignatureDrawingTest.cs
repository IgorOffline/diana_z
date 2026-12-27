using NUnit.Framework;

/// <summary>Where clefs, keys and time signatures are drawn, and where they change</summary>
[TestFixture]
public class SignatureDrawingTest : DrawingTest
{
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

    [Test]
    public void KeyWithFlats()
    {
        Assert.That(
            Count("2 flat", @"bes \major", "4/4", "bes4 ees4 bes4 ees4"),
            Is.EqualTo("2 flat"));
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
}
