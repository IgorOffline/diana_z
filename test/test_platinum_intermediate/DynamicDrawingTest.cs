using NUnit.Framework;

/// <summary>Dynamics, hairpins and pedals, under the staff unless the music says not</summary>
[TestFixture]
public class DynamicDrawingTest : DrawingTest
{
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
            Draw(new HeightReader.Builder()
                .Name("pedal")
                .Other("p")
                .Build(), CMajor, "4/4", @"c4\p\sustainOn r r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalUnderWords()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("pedal")
                .Other("letter a")
                .Build(), CMajor, "4/4", @"c4_""a""\sustainOn r r2"),
            Is.EqualTo("under"));
    }

    [Test]
    public void PedalIsUnderEverythingElse_PedalAndStar()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("pedal").Other("star").Build(),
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
                new LeftReader.Builder().Name("star").Other("pedal").Build(),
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
                new HeightReader.Builder().Name("letter u").Other("pedal").Build(),
                CMajor,
                "4/4",
                @"c4\sustainOn\unaCorda r r2"),
            Is.EqualTo("under"));
    }

    [TestCase("SustainPedal.self-alignment-X = #LEFT", "0")]
    [TestCase("SustainPedal.self-alignment-X = #CENTER", "-150")]
    [TestCase("SustainPedal.self-alignment-X = #RIGHT", "-300")]
    public void PedalAtItsNote(string place, string expected)
    {
        string staves = @"\new Staff { c'1 } \new Dynamics { \override " + place
            + @" s1\sustainOn }";
        Assert.That(DrawScore(new PedalPlaceReader(), staves), Is.EqualTo(expected));
    }

    [TestCase(@"c4\unaCorda c\treCorde r2", "under", Description = "una corda and tre corde")]
    [TestCase(
        @"c1\unaCorda c c\treCorde",
        "same height",
        Description = "una corda and a later tre corde")]
    public void WordsForTheLeftPedal_HeightLetterTAndLetterU(string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("letter t")
                .Other("letter u")
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void PedalSignsDoNotMoveTheNotes_NotesOverUnaCorda()
    {
        Assert.That(
            Draw(new DistanceReader(), CMajor, "4/4", @"d4\unaCorda d\treCorde r2"),
            Is.EqualTo("2.9 spaces"));
    }

    [Test]
    public void PedalSignsDoNotMoveTheNotes_TreCordeAtTheEnd()
    {
        Assert.That(
            Draw(new BarlineReader("letter e"), CMajor, "4/4", @"c4\unaCorda r r d\treCorde"),
            Is.EqualTo("barlines after it: 1"));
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
                new HeightReader.Builder().Name("letter S").Other("pedal").Build(),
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
                new HeightReader.Builder().Name("letter S").Other("letter u").Build(),
                CMajor,
                "4/4",
                @"c4\unaCorda\sostenutoOn r r2"),
            Is.EqualTo("under"));
    }

    [TestCase(@"c1\sostenutoOn \break c\sostenutoOff c", "1 letter S, 2 pedal line, 1 octave hook")]
    [TestCase(
        @"c1\sostenutoOn \break c \break c\sostenutoOff",
        "1 letter S, 3 pedal line, 1 octave hook")]
    public void PedalBracketGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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

    [TestCase(@"d4\< d d\! r", "opens", Description = "louder")]
    [TestCase(@"d4\> d d\! r", "closes", Description = "softer")]
    [TestCase(@"d4\p\< d d\> d\pp", "opens, closes", Description = "both")]
    [TestCase(@"\retrograde { d4\< d d\! } r", "closes", Description = "louder, but backwards")]
    public void HairpinOpensOneWayAndClosesTheOther(string notes, string expected)
    {
        Assert.That(Draw(new HairpinReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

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
    [TestCase(
        @"\crescTextCresc c4\< d d d\!",
        "2 words, dashes after them",
        Description = "cresc. for a hairpin")]
    [TestCase(
        @"\crescTextCresc \set crescendoText = ""poco cresc."" c4\< d d d d d d d\!",
        "3 words, dashes after them",
        Description = "each c of poco cresc.")]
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

    [TestCase("d4 d d d", "2.9 spaces")]
    [TestCase(@"d4\decresc d d d\!", "2.9 spaces")]
    [TestCase(@"d4\p\< d d\f d", "2.9 spaces")]
    [TestCase(@"d4\p\< d\f d d", "3.8 spaces")]
    public void OnlyWhatEndsItIsMovedAwayFromIt_DistanceIn(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_PAfterDim()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("p")
                .Other("letter .")
                .Build(), CMajor, "4/4", @"d16\dim d\p d8 d4 r2"),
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
            Draw(new HeightReader.Builder()
                .Name("p")
                .Other("letter m")
                .Build(), CMajor, "4/4", @"d4\p\dim d a,, d\!"),
            Is.EqualTo("same height"));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_PBeforeCresc()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("p")
                .Other("letter d")
                .Build(), CMajor, "4/4", @"d4\p\dim d d d\!"),
            Is.EqualTo("farther left"));
    }

    [Test]
    public void OnlyWhatEndsItIsMovedAwayFromIt_CrescUnderALowNote()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("letter m")
                .Other("pedal")
                .Build(), CMajor, "4/4", @"d4\dim\sustainOn d d d\!"),
            Is.EqualTo("over"));
    }

    [TestCase(@"d4\< d r8\! d d4", "a hairpin ends at it", Description = "up to a rest")]
    [TestCase(@"r8\p d d4 d2", "p is under it", Description = "p under a rest")]
    [TestCase(@"r8.\p d16 d4 d2", "p is under it", Description = "p under a dotted rest")]
    [TestCase(@"d4\< d r8\p d d4", "p is under it", Description = "up to a p under a rest")]
    public void HairpinWordsEndWhereARestBegins(string notes, string expected)
    {
        Assert.That(Draw(new RestReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\dynamicUp c4\p r r2", "over all")]
    [TestCase(@"c4^\p r r2", "over all")]
    [TestCase(@"\dynamicUp e'4\p r r2", "over all", Description = "over a high note")]
    [TestCase(@"\dynamicUp c4\p\fermata r r2", "over all", Description = "over a fermata")]
    [TestCase(@"\dynamicUp c4\p\downbow r r2", "over all", Description = "over a bow stroke")]
    public void DynamicOverItsNote(string notes, string expected)
    {
        Assert.That(Draw(new OverReader("p"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void WordsAreOverADynamicThatIsOverTheStaff()
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("letter a")
                .Other("p")
                .Build(), CMajor, "4/4", @"c4^\p^""a"" r r2"),
            Is.EqualTo("over"));
    }

    // One that says nothing about its side is where the hairpin before it was
    [TestCase(@"\dynamicUp d4\p\< d d\mf d", "p over, hairpin over, mf over")]
    [TestCase(@"d4^\p d_\mf d\fff d", "p over, mf under, fff under")]
    [TestCase(@"d4^\< d d\mf\> d\p", "hairpin over, mf over, hairpin over, p over")]
    [TestCase(@"d4\< d d^\mf d\p", "hairpin under, mf over, p under")]
    [TestCase(@"d4^\p_\< d d\mf d", "p over, hairpin under, mf under")]
    [TestCase(
        @"\dynamicUp d4\p \dynamicDown d\mf \dynamicNeutral d\fff d",
        "p over, mf under, fff under")]
    [TestCase(@"r2 d4^\p r", "p over")]
    public void SidesOfDynamics(string notes, string expected)
    {
        Assert.That(Draw(new DynamicSideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void HairpinOverTheStaffIsAlsoOverTheNextLine()
    {
        Assert.That(
            Draw(new DynamicSideReader(), CMajor, "4/4", @"d1^\< d \break d d\!"),
            Does.Match("^hairpin over, hairpin over$"));
    }

    // Each has a place of its own between the notes, or that of a note of another voice then
    [TestCase(@"\after 4 \f d2 d", "note, f +2.05, note")]
    [TestCase(
        @"\after 4 \f \after 4 \> d2\p d\!",
        "note, p +0, f +2.05, hairpin +4.2 to +1.2, note")]
    [TestCase(@"\after 2 \! d1\<", "note, hairpin +0 to +2.65")]
    [TestCase(@"\after 4 \< \after 2. \! d1", "note, hairpin +1.8 to +4")]
    [TestCase(@"\after 8 \f d4 r r2", "note, f +1.8, note")]
    [TestCase(@"<< { \after 4 \f d'2 d' } \\ { d4 d d d } >>", "note, note, f +0, note, note")]
    [TestCase(
        @"<< { \after 4 \! d'2\< d' } \\ { d4 d d d } >>",
        "note, hairpin +0 to +1.2, note, note, note")]
    [TestCase(@"<< { \after 4 \! d'2\< d' } \\ { d2 d } >>", "note, hairpin +0 to +2.2, note")]
    [TestCase(@"d4 \after 4 \f d2.", "note, note, f +3.3")]
    [TestCase(@"d2. \after 8 \f d4 d1\p", "note, note, f +1.8, note, p +0")]
    [TestCase(@"\tiny \after 4 \f d2 d", "note, f +1.93, note")]
    public void DynamicWhileANoteGoesOn(string notes, string expected)
    {
        Assert.That(Draw(new LaterReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\after 4 \p d2 r", "alone")]
    [TestCase(@"\after 4 \p c2( c,)", "under a slur")]
    [TestCase(@"\after 2 \p d1( d1)", "under a slur")]
    [TestCase(@"\tuplet 3/2 { \after 8 \p d'4 d'8 } r4 r2", "under a triplet")]
    [TestCase(@"\dynamicUp \after 2 \p d'1( d'1)", "over a slur")]
    public void DynamicWhileANoteGoesOnStaysAwayFromOtherSigns(string notes, string expected)
    {
        Assert.That(Draw(new LaterHeightReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\dynamicUp \after 2 \p d1", "p over")]
    [TestCase(@"\after 2 \mf d1^\p", "p over, mf under")]
    [TestCase(@"\after 4 \mf \after 4 \> \after 2 \! d1^\<", "hairpin over, mf over, hairpin over")]
    public void SideOfADynamicWhileANoteGoesOn(string notes, string expected)
    {
        Assert.That(Draw(new DynamicSideReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Words in place of a dynamic have their middle under the note, and may be under its neighbors
    [TestCase(@"d4 d? d d", "2.9 spaces", Description = "words")]
    [TestCase(@"d4 d d d", "2.9 spaces", Description = "none")]
    public void WordsInPlaceOfADynamicDoNotMoveTheNotes(string notes, string expected)
    {
        Assert.That(
            Draw(new DistanceReader(), CMajor, "4/4", notes.Replace("?", Words("poco allarg."))),
            Is.EqualTo(expected));
    }

    [TestCase(@"d4? r r2", "under all")]
    [TestCase(@"c,4? r r2", "under all", Description = "under a low note")]
    [TestCase(@"d4_""b""? r r2", "over", Description = "over other words")]
    public void WordsInPlaceOfADynamicAreUnderTheirNote(string notes, string expected)
    {
        string drawn = notes.Replace("?", Words("a"));
        string found = expected == "over"
            ? Draw(
                new HeightReader.Builder().Name("letter a").Other("letter b").Build(),
                CMajor,
                "4/4",
                drawn)
            : Draw(new UnderReader("letter a"), CMajor, "4/4", drawn);
        Assert.That(found, Is.EqualTo(expected));
    }

    // Those that do not fit next to each other are under each other, but not after a hairpin
    [TestCase(@"d4#a d#b d d", "under")]
    [TestCase(@"d4#a d d d#b", "same height")]
    [TestCase(@"d4#a\< d#b d d", "same height")]
    public void WordsInPlaceOfDynamicsNextToEachOther(string notes, string expected)
    {
        string drawn = notes.Replace("#a", Words("annnnn")).Replace("#b", Words("bnnnnn"));
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("letter b").Other("letter a").Build(),
                CMajor,
                "4/4",
                drawn),
            Is.EqualTo(expected));
    }

    private static string Words(string words) =>
        "#(make-dynamic-script (markup #:normal-text \"" + words + "\"))";
}
