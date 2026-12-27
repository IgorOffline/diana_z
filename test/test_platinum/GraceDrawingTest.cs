using NUnit.Framework;

/// <summary>Grace notes, and the small notes at the end of a note</summary>
[TestFixture]
public class GraceDrawingTest : DrawingTest
{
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

    // The reader counts upright lines after the head, and the note's own stem is one of the four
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
}
