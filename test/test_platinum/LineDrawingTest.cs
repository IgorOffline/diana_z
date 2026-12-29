using NUnit.Framework;

/// <summary>Lines from one note to another: ties, slides, slurs and trills</summary>
[TestFixture]
public class LineDrawingTest : DrawingTest
{
    // A slide is a line from one head to the next, one for each note that both chords have
    [TestCase(@"d4\glissando e r2", "1 slide")]
    [TestCase(@"<d f>4\glissando <e g b> r2", "2 slide")]
    [TestCase(@"<d f>4\glissando e r2", "1 slide")]
    public void SlideIsALineFromOneHeadToTheNext(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void SlidesOfChordsGoTogetherAsTheyAreWritten()
    {
        Assert.That(
            Draw(new SlideReader(), CMajor, "4/4", @"<d g>4\glissando <f e> r2"),
            Is.EqualTo("2 steps up, clear"));
    }

    [Test]
    public void SlideAtTheEndOfASystemOnlyStarts()
    {
        Assert.That(
            Draw(new SlideReader(), CMajor, "4/4", @"d1 d d d\glissando d'"),
            Is.EqualTo("1.5 steps up, clear"));
    }

    // A slur is one curve, however many notes it is over, and it is not a tie
    [TestCase("d4( e f g)", "1 slur, 0 tie")]
    [TestCase("d4( e)( f~ f)", "2 slur, 1 tie")]
    public void SlurIsOneCurve(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void HighestPlaceOfASlantingSlurIsNotInItsMiddle()
    {
        Assert.That(
            Draw(new SlurInPictureReader(), CMajor, "4/4", "f,4( e' d' c')"),
            Is.EqualTo("inside"));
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

    [Test]
    public void SlurStartsAtTheFirstPieceOfANoteThatIsCut()
    {
        Assert.That(
            Draw(new SlurReader(), CMajor, "4/4", "b,2. b,2^( b,2.)"),
            Is.EqualTo("above all 3"));
    }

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

    [TestCase("b,2~ b,2", "down", Description = "tie under stems up")]
    [TestCase("f2~ f2", "up", Description = "tie over stems down")]
    public void TiesCurveAwayFromTheStems(string notes, string expected)
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void NoteThatIsCutHasOpenTiesAtItsEnds()
    {
        Assert.That(
            Count("3 tie", CMajor, "4/4", @"r2. d2\repeatTie\laissezVibrer r2."),
            Is.EqualTo("3 tie"));
    }

    // A curve after each head, with half a space for each step, and room before what comes next
    [TestCase(@"d4\bendAfter -4 r r2", "quarter stem down", "quarter rest", "0.4 by -2 clear")]
    [TestCase(@"d4\bendAfter 3 r r2", "quarter stem down", "quarter rest", "0.4 by 1.5 clear")]
    [TestCase(@"d8\bendAfter 3 r r4 r2", "eighth stem down", "eighth rest", "0.4 by 1.5 clear")]
    [TestCase(@"d4.\bendAfter -4 r8 r2", "dot", "eighth rest", "0.4 by -2 clear")]
    [TestCase(
        @"<d a>2\bendAfter -4 r", "half head", "half rest", "0.4 by -2 clear, 0.4 by -2 clear")]
    // A curve up starts after the flag, and one down next to the head
    [TestCase(@"c8\bendAfter 4 r r4 r2", "eighth stem up", "eighth rest", "0.4 by 2 clear")]
    // Only at the end of a note that a barline cuts
    [TestCase(@"r2. d2\bendAfter -4 r8 r r2", "quarter stem down", "eighth rest", "3.78 by -2 clear")]
    public void FallsAndRisesHaveRoomOfTheirOwn(
        string notes, string name, string next, string expected)
    {
        Assert.That(Draw(new BendReader(name, next), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
