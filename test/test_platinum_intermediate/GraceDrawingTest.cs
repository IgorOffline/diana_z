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

    // In a lower voice the stems of the small notes go down too, but not after a \stemUp
    [TestCase(@"<< { s1 } \\ { \grace d8 e1 } >>", "0 eighth flag up, 1 eighth flag down")]
    [TestCase(@"<< { s1 } \\ { \stemUp \grace d8 e1 } >>", "1 eighth flag up, 0 eighth flag down")]
    [TestCase(
        @"<< { s1 } \\ { \stemUp e2 \grace d8 e2 } >>", "1 eighth flag up, 0 eighth flag down")]
    public void StemsInALowerVoice(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace { d8 e d4 d8 e } e1", "5 head, 2 beam")]
    [TestCase(@"\grace { d8 e d\noBeam } e1", "3 head, 1 beam, 1 eighth flag up")]
    [TestCase(@"\grace { d8[ e] d[ e] } e1", "4 head, 2 beam")]
    [TestCase(@"\grace { d8. e16 f8 } e1", "3 head, 1 dot")]
    public void GraceNotesThatAreShortEnoughShareABeam(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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
            Is.EqualTo("barlines after it: 3"));
    }

    [Test]
    public void AfterGraceNotesAreInFrontOfABarline_SmallNotesAndABreathMark()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("head")
                .Other("breath")
                .Build(), CMajor, "4/4", @"\afterGrace d2 e8 \breathe r2"),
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
            Draw(new LeftReader.Builder()
                .Name("head")
                .Other("quarter stem down")
                .Build(), CMajor, "4/4", upper, lower),
            Is.EqualTo(expected));
    }

    [Test]
    public void AfterGraceNotesAreInFrontOfABarline_SmallNotesWhereNothingStarts()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("head").Other("half stem down").Build(),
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

    [TestCase(@"d8 \afterGrace d { e8 } d d r2", "1 beam, 5 head")]
    [TestCase(@"\afterGrace d2 fis8 fis2", "1 sharp, 0 natural")]
    [TestCase(@"r2. \afterGrace d2 e8 r2.", "0 tie, 1 head")]
    public void BeamGoesOnOverGraceNotes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [TestCase(@"<< { \grace a8 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4 8, 5")]
    [TestCase(@"<< { \grace a16 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4, 5 8")]
    [TestCase(@"<< { \grace d8 a4 } \\ { \grace d8 d4 } >> r2.", "4 4")]
    [TestCase(@"<< { \grace d8 a4 } \\ { \grace e8 d4 } >> r2.", "5, 4")]
    [TestCase(@"<< { \grace e8 a4 } \\ { \grace d8 d4 } >> r2.", "5, 4")]
    public void GraceNotesInColumns(string notes, string expected)
    {
        Assert.That(Draw(new GraceColumnReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { \grace cis'8 a4 } \\ { \grace cis'8 d4 } >> cis' r2", "1 sharp, 0 natural")]
    [TestCase(@"<< { a4 } \\ { \grace cis8 d4 } >> c4 r2", "1 sharp, 1 natural")]
    public void GraceNotesOfTwoVoicesShareAnAccidental(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Dynamics are as large as at other notes, and under the middle of the small head
    [TestCase(@"\grace d8\p e4 r r2", "p", "under all")]
    [TestCase(@"\appoggiatura d8\p e4 r r2", "p", "under all")]
    [TestCase(@"\afterGrace e4 { d16\p e } r4 r2", "p", "under all")]
    [TestCase(@"\grace d8_""a"" e4 r r2", "letter a", "under all")]
    public void SignsUnderSmallNotes(string notes, string name, string expected)
    {
        Assert.That(Draw(new UnderReader(name), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace d8^\p e4 r r2", "p", "over all")]
    [TestCase(@"\dynamicUp \grace d8\p e4 r r2", "p", "over all")]
    [TestCase(@"\grace d8^""a""\fermata e4 r r2", "letter a", "over all")]
    [TestCase(@"\afterGrace e4 { d16 e^""a"" } r4 r2", "letter a", "over all")]
    public void SignsOverSmallNotes(string notes, string name, string expected)
    {
        Assert.That(Draw(new OverReader(name), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // From left to right, as the notes they belong to are
    [TestCase(@"r4 \grace d8\p e4\f r2", "p", "f")]
    [TestCase(@"r4 \afterGrace e4\p { d16 e\f } r2", "p", "f")]
    [TestCase(@"r4 \grace { d16\p e\f } e4 r2", "p", "f")]
    public void DynamicsOfSmallNotesAreAtTheirPlace(string notes, string first, string second)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name(first)
                .Other(second)
                .Build(), CMajor, "4/4", notes), Is.EqualTo("farther left"));
    }

    [TestCase(@"d4\< \grace e8\f d4 r2")]
    [TestCase(@"\afterGrace d2\< { e16\f } r2")]
    public void HairpinEndsAtTheDynamicOfASmallNote(string notes)
    {
        Assert.That(
            Draw(new HairpinBeforeReader("f"), CMajor, "4/4", notes),
            Is.EqualTo("1 hairpin, before f"));
    }

    // Every wedge has room, also between two notes that are close together
    [TestCase(@"\grace d8\< e4\f r r2", "1 hairpin, before f")]
    [TestCase(@"\grace { d16\p\< e } d4\f r r2", "1 hairpin, before f")]
    [TestCase(@"\afterGrace d2 { e16\< } d4\f r", "1 hairpin, before f")]
    [TestCase(@"\grace { d16\< e\> d\! } d4 r r\f r", "2 hairpin, before f")]
    public void HairpinsStartAtSmallNotes(string notes, string expected)
    {
        Assert.That(
            Draw(new HairpinBeforeReader("f"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They go less far past the small heads, and each has its own room
    [TestCase(@"\grace <c e g>8\arpeggio c'4 r r2", "2.7 high")]
    [TestCase(@"<c e g>4\arpeggio r r2", "3 high")]
    [TestCase(@"\grace d8\arpeggio c'4 r r2", "1.4 high")]
    [TestCase(@"\grace { <c e>16\arpeggio <d fis>\arpeggio } c'4 r r2", "1.7 high, 1.7 high")]
    [TestCase(@"\afterGrace c'2 { <c e>16\arpeggio } r2", "1.7 high")]
    [TestCase(
        @"<< { \grace <d f>8\arpeggio c'2 } \\ { \grace <c e>8\arpeggio c2 } >> r2",
        "1.7 high, 1.7 high")]
    public void ArpeggiosOfSmallNotes(string notes, string expected)
    {
        Assert.That(
            Draw(new SmallArpeggioReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace d8\bachschleifer c'4 r r2", "eighth flag up")]
    [TestCase(@"\grace dis8\bachschleifer c'4 r r2", "sharp")]
    public void ASlideIsInFrontOfItsSmallNote(string notes, string next)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("schleifer")
                .Other(next)
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo("farther left"));
    }

    [TestCase(@"\grace e'8^( c'4) r r2", "above all 1")]
    [TestCase(@"\grace e'8_( e'4) r r2", "below all 1")]
    [TestCase(@"\grace { c16^( d } e4) r r2", "above all 2")]
    [TestCase(@"\grace c8^( c'4) r r2", "above all 1")]
    [TestCase(@"\afterGrace e'4 { d'16^( e') } r r2", "above all 1")]
    [TestCase(@"<< { \grace f8_( e4) } \\ { s4 } >> s2.", "below all 1")]
    [TestCase(@"<< { s4 } \\ { \grace f8^( e4) } >> s2.", "above all 1")]
    public void SlursOfGraceNotesOnTheSideThatTheMusicSays(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader("head"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // It curves out far enough to go around the small heads, which are over its start
    [TestCase(@"\appoggiatura <c e g>8 c'4 r r2")]
    [TestCase(@"\appoggiatura c8 g'4 r r2")]
    [TestCase(@"\appoggiatura { c16 g } g'4 r r2")]
    [TestCase(@"\appoggiatura g'8 c4 r r2")]
    public void SteepSlursGoAroundTheHeads(string notes)
    {
        Assert.That(
            Draw(new SlurAroundHeadsReader(), CMajor, "4/4", notes), Is.EqualTo("around all"));
    }

    [TestCase(@"\grace { c'16( d') } c'4 r r2", "1 slur, over 2 small and 0 others")]
    [TestCase(@"\grace { c'16 d'( } c'4) r r2", "1 slur, over 1 small and 1 others")]
    [TestCase(@"c'4( \grace { c'16 d') } c'4 r2", "1 slur, over 2 small and 1 others")]
    [TestCase(@"\grace { c'16( d' } c'4 d') r2", "1 slur, over 2 small and 2 others")]
    [TestCase(@"c'4( \grace { c'16 d' } c'4) r2", "1 slur, over 2 small and 2 others")]
    [TestCase(@"\grace { c'16( d' } c'4) r r2", "1 slur, over 2 small and 1 others")]
    public void SlursFromAndToAnyGraceNote(string notes, string expected)
    {
        Assert.That(Draw(new SlurredHeadsReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace { e'16( e') } e'4 r r2", "below all 1")]
    [TestCase(@"\grace { e'16^( e') } e'4 r r2", "above all 1")]
    [TestCase(@"\slurUp \grace { e'16( e') } e'4 r r2", "above all 1")]
    [TestCase(@"\grace { \slurUp e'16( e') } e'4 r r2", "above all 1")]
    [TestCase(@"<< { \grace { e'16( e') } e'4 } \\ { s4 } >> s2.", "above all 1")]
    [TestCase(@"<< { s4 } \\ { \grace { e16( e) } e4 } >> s2.", "below all 1")]
    public void SidesOfSlursWithinGraceNotes(string notes, string expected)
    {
        Assert.That(Draw(new SlurReader("head"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Below when all stems go up, and above otherwise
    [TestCase(@"\grace { c'16\( d'\) } c'4 r r2", "1 slur, over 2 small and 0 others, below")]
    [TestCase(@"\grace { c'16\( d' } c4\) r r2", "1 slur, over 2 small and 1 others, below")]
    [TestCase(@"\grace { c'16\( d' } c'4 d'\) r2", "1 slur, over 2 small and 2 others, above")]
    [TestCase(@"\grace { c'16_\( d' } c'4 d'\) r2", "1 slur, over 2 small and 2 others, below")]
    [TestCase(@"c'4\( \grace { c'16 d'\) } c'4 r2", "1 slur, over 2 small and 1 others, above")]
    public void PhrasesFromAndToAnyGraceNote(string notes, string expected)
    {
        Assert.That(
            Draw(new SlurredHeadsReader(true), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The longer one is farther away from the notes
    [TestCase(@"\grace { c'16^\(^( d') } c'4\) r r2", "over 1")]
    [TestCase(@"\grace { c'16^\( d'^( e')\) } c'4 r r2", "over 1")]
    public void PhrasesGoAroundSlursOfGraceNotes(string notes, string expected)
    {
        Assert.That(Draw(new SlurAroundReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Away from the stems, or on the side that the music says
    [TestCase(@"\grace c8~ c4 r r2", "down")]
    [TestCase(@"\grace d'8~ d'4 r r2", "up")]
    [TestCase(@"\grace { d'16~ d' } d'4 r r2", "down")]
    [TestCase(@"\tieDown \grace d'8~ d'4 r r2", "down")]
    [TestCase(@"\tieUp \grace c8~ c4 r r2", "up")]
    [TestCase(@"\grace <d f>8~ <d f>4 r r2", "down, up")]
    [TestCase(@"\grace <c~ e>8 <c g>4 r r2", "down")]
    [TestCase(@"\grace <c'~ e'>8 <c' a>4 r r2", "up")]
    // When the stems go different ways, a tie curves down on the middle line and below it
    [TestCase(@"\grace d8~ d4 r r2", "down")]
    [TestCase(@"\grace e8~ e4 r r2", "up")]
    [TestCase(@"\afterGrace d4 { c16~ } c4 r2", "down")]
    [TestCase(@"d'4~ \grace e'8 d'4 r2", "up")]
    [TestCase(@"<< { \grace d8~ d4 } \\ { s4 } >> s2.", "up")]
    [TestCase(@"<< { s4 } \\ { \grace d'8~ d'4 } >> s2.", "down")]
    public void TiesOfSmallNotes(string notes, string expected)
    {
        Assert.That(Draw(new TieReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace d8~ d4 r r2")]
    [TestCase(@"\grace d'8~ d'4 r r2")]
    [TestCase(@"\grace <d f>8~ <d f>4 r r2")]
    public void TiesOfSmallNotesGoToTheNextNote(string notes)
    {
        Assert.That(Draw(new SmallTieReader(), CMajor, "4/4", notes), Is.EqualTo("between"));
    }

    // A tie carries the accidental on
    [TestCase(@"\grace cis8~ cis4 r r2", "1 sharp")]
    [TestCase(@"\grace { cis16~ cis } d4 r r2", "1 sharp")]
    [TestCase(@"d2. \afterGrace d4 { cis16~ } cis1", "1 sharp")]
    [TestCase(@"\grace c8:32 d4 r r2", "1 tremolo 2")]
    [TestCase(@"\grace c4:32 d4 r r2", "1 tremolo 3")]
    [TestCase(@"\grace { c16:32 d:32 } e4 r r2", "2 tremolo 1")]
    public void SignsOfTiedAndTremoloSmallNotes_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\grace d8\glissando f4 r r2", "2 steps up, clear")]
    [TestCase(@"\grace d8\glissando fis4 r r2", "2 steps up, clear")]
    [TestCase(@"\grace d8.\glissando c4 r r2", "1 steps down, clear")]
    [TestCase(@"\grace { d16\glissando g } c4 r r2", "3 steps up, clear")]
    [TestCase(@"d4\glissando \grace g8 c4 r2", "3 steps up, clear")]
    [TestCase(@"d4\glissando \grace gis8 c4 r2", "3 steps up, clear")]
    [TestCase(@"\afterGrace d4\glissando { g16 } c4 r2", "3 steps up, clear")]
    [TestCase(@"\afterGrace d4 { g16\glissando } c4 r2", "4 steps down, clear")]
    public void GlissandosFromAndToSmallNotes(string notes, string expected)
    {
        Assert.That(Draw(new SlideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // One for each note that both chords have, and one after another
    [TestCase(@"\grace <c e>8\glissando <g b>4 r r2", "2 slide")]
    [TestCase(@"c4\glissando \grace { d16\glissando e\glissando } g4 r2", "3 slide")]
    public void GlissandosFromAndToSmallNotes_Count(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
