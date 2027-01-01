using NUnit.Framework;

/// <summary>Where clefs, keys and time signatures are drawn, and where they change</summary>
[TestFixture]
public partial class SignatureDrawingTest : DrawingTest
{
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

    [Test]
    public void TimeIsOnEveryStaffOfTheFirstLineOnly()
    {
        Assert.That(
            Count("2 common time", CMajor, "4/4", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1"),
            Is.EqualTo("2 common time"));
    }

    // The naturals are a sign of their own
    [TestCase(@"\omit Staff.Clef r1 r r r r", "0 F clef, 1 common time")]
    [TestCase(@"\once \hide Staff.Clef r1 r r r r", "1 F clef, 1 common time")]
    [TestCase(@"\omit Staff.TimeSignature r1 \time 3/4 r2.", "1 F clef, 0 common time, 0 digit 3")]
    [TestCase(
        @"\key d \major r1 \omit Staff.KeySignature \key es \major r",
        "2 sharp, 2 natural, 0 flat")]
    [TestCase(
        @"\key d \major r1 \hide Staff.KeyCancellation \key es \major r",
        "2 sharp, 0 natural, 3 flat")]
    public void SignaturesThatAreLeftOut(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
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
            Draw(new LeftReader.Builder()
                .Name("common time")
                .Other("whole")
                .Build(), CMajor, "4/4", "d1"),
            Is.EqualTo("farther left"));
    }

    // A pickup is in front of the four bars of the first line, so these take one line, and then
    // two; the music ends with a plain barline
    [TestCase("r4 r1 r1 r1 r1", "2 sharp, 5 barline")]
    [TestCase("r4 r1 r1 r1 r1 r1", "4 sharp, 6 barline")]
    public void PickupIsInFrontOfTheFourBarsOfTheFirstLine(string notes, string expected)
    {
        Assert.That(Count(expected, DMajor, @"4/4 \partial 4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void NoNaturalsFromFlatsToSharps()
    {
        Assert.That(
            Count("1 double flat, 1 sharp", CMajor, "4/4", "feses4 fis4 r2"),
            Is.EqualTo("1 double flat, 1 sharp"));
    }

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

    [TestCase(DMajor, @"r1 \key b \minor r1", "4 sharp, 0 natural")]
    [TestCase(CMajor, @"r1 \key a \minor r1", "0 sharp, 0 natural, 0 flat")]
    public void SameKeyIsDrawnAgain(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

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

    [TestCase(CMajor, @"r1 r1 r1 r1 \key g \major r1", "2 sharp")]
    [TestCase(DMajor, @"r1 r1 r1 r1 \key c \major r1", "2 sharp, 2 natural")]
    public void NewKeyAtALineBreakIsAtTheEndOfTheLineToo(string key, string notes, string expected)
    {
        Assert.That(Count(expected, key, "4/4", notes), Is.EqualTo(expected));
    }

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
            Draw(new LeftReader.Builder()
                .Name("sharp")
                .Other("double sharp")
                .Build(), @"gis \major", "4/4", "r1"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void KeysWithMoreThanSevenSharpsOrFlats_Count()
    {
        Assert.That(
            Count("14 double sharp, 0 sharp", @"cisis \major", "4/4", "r1 r1 r1 r1 r1"),
            Is.EqualTo("14 double sharp, 0 sharp"));
    }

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
}
