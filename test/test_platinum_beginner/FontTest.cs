using System;
using System.IO;
using NUnit.Framework;

/// <summary>
/// Whether Leland, the real music font, has every glyph that Luna's music and the picker need, and
/// Edwin, the real text font, every letter that Luna's words may have.
///
/// It also checks that each one is the right glyph, as the font has a name for each, such as
/// accidentalSharp. The other drawing tests use a font of their own, where every glyph is the same
/// box.
/// </summary>
[TestFixture]
public partial class FontTest : BatchedTest
{
    private readonly LunaMusic music = new LunaMusic();

    private const string Missing = "a glyph is missing";

    // Notes with their stems up and down; a whole one has none
    [TestCase("c1 r", "noteWhole restWhole")]
    [TestCase("g1 r", "noteWhole restWhole")]
    [TestCase("c2 r", "noteHalfUp restHalf")]
    [TestCase("g2 r", "noteHalfDown restHalf")]
    [TestCase("c4 r", "noteQuarterUp restQuarter")]
    [TestCase("g4 r", "noteQuarterDown restQuarter")]
    [TestCase("c8 r", "note8thUp rest8th")]
    [TestCase("g8 r", "note8thDown rest8th")]
    [TestCase("c16 r", "note16thUp rest16th")]
    [TestCase("g16 r", "note16thDown rest16th")]
    [TestCase("c32 r", "note32ndUp rest32nd")]
    [TestCase("g32 r", "note32ndDown rest32nd")]
    [TestCase("c64 r", "note64thUp rest64th")]
    [TestCase("g64 r", "note64thDown rest64th")]
    [TestCase("c128 r", "note128thUp rest128th")]
    [TestCase("g128 r", "note128thDown rest128th")]
    public void NotesWithTheirStemsUpAndDown(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // The stem of a chord is a line, so only its heads and flag are glyphs
    [TestCase("<b, d>1 r", "noteheadWhole restWhole")]
    [TestCase("<g b>1 r", "noteheadWhole restWhole")]
    [TestCase("<b, d>2 r", "noteheadHalf restHalf")]
    [TestCase("<g b>2 r", "noteheadHalf restHalf")]
    [TestCase("<b, d>4 r", "noteheadBlack restQuarter")]
    [TestCase("<g b>4 r", "noteheadBlack restQuarter")]
    [TestCase("<b, d>8 r", "noteheadBlack flag8thUp rest8th")]
    [TestCase("<g b>8 r", "noteheadBlack flag8thDown rest8th")]
    [TestCase("<b, d>16 r", "noteheadBlack flag16thUp rest16th")]
    [TestCase("<g b>16 r", "noteheadBlack flag16thDown rest16th")]
    [TestCase("<b, d>32 r", "noteheadBlack flag32ndUp rest32nd")]
    [TestCase("<g b>32 r", "noteheadBlack flag32ndDown rest32nd")]
    [TestCase("<b, d>64 r", "noteheadBlack flag64thUp rest64th")]
    [TestCase("<g b>64 r", "noteheadBlack flag64thDown rest64th")]
    [TestCase("<b, d>128 r", "noteheadBlack flag128thUp rest128th")]
    [TestCase("<g b>128 r", "noteheadBlack flag128thDown rest128th")]
    public void StemOfAChordIsALine(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\tempo 1 = 123 c4", "noteQuarterUp metNoteWhole tuplet1 tuplet2 tuplet3")]
    [TestCase(@"\tempo 2 = 123 c4", "noteQuarterUp metNoteHalfUp tuplet1 tuplet2 tuplet3")]
    [TestCase(@"\tempo 4 = 123 c4", "noteQuarterUp metNoteQuarterUp tuplet1 tuplet2 tuplet3")]
    [TestCase(@"\tempo 8 = 123 c4", "noteQuarterUp metNote8thUp tuplet1 tuplet2 tuplet3")]
    [TestCase(@"\tempo 16 = 123 c4", "noteQuarterUp metNote16thUp tuplet1 tuplet2 tuplet3")]
    [TestCase(@"\tempo 32 = 123 c4", "noteQuarterUp metNote32ndUp tuplet1 tuplet2 tuplet3")]
    public void EveryBeatOfATempoMarkThatLunaAccepts(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\time 4/2 c\breve r", "fClef timeSig4 timeSig2 noteDoubleWhole restDoubleWhole")]
    [TestCase(@"\time 4/2 <b, d>\breve", "fClef timeSig4 timeSig2 noteheadDoubleWhole")]
    public void DoubleWholeOneNeedsALongerBar_GlyphsOfTheLine(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tempo \breve = 123 c4", "noteQuarterUp metNoteDoubleWhole tuplet1 tuplet2 tuplet3")]
    [TestCase("c4. r8", "noteQuarterUp augmentationDot rest8th")]
    [TestCase(@"\tuplet 3/2 { c4 d e }", "noteQuarterUp noteQuarterDown tuplet3")]
    [TestCase(@"\tuplet 5/4 { c4 d e c d }", "noteQuarterUp noteQuarterDown tuplet5")]
    public void DoubleWholeOneNeedsALongerBar_Glyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tempo 4. = 456 c4",
        "noteQuarterUp metNoteQuarterUp metAugmentationDot tuplet4 tuplet5 tuplet6")]
    [TestCase(
        @"\tempo 4 = 789 c4 \tempo 4 = 100 c",
        "noteQuarterUp metNoteQuarterUp tuplet7 tuplet8 tuplet9 tuplet1 tuplet0")]
    public void OtherDigitsOfTempoMarks(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // Luna refuses these two only because their glyphs are missing: once the font has them, Luna
    // can accept them
    [Test]
    public void TempoMarksWithoutAGlyphAreRefused_ATempoMarkWithA64th()
    {
        Assert.That(
            Answer(
                "drawn(&[Event::rest(Length::new(Duration::Quarter,"
                    + " 0)).with_tempo(Tempo::new(Length::new(Duration::SixtyFourth, 0), 90))])"),
            Is.EqualTo(Missing));
    }

    [Test]
    public void TempoMarksWithoutAGlyphAreRefused_ATempoMarkWithA128th()
    {
        Assert.That(
            Answer(
                "drawn(&[Event::rest(Length::new(Duration::Quarter,"
                    + " 0)).with_tempo(Tempo::new(Length::new(Duration::HundredTwentyEighth, 0),"
                    + " 90))])"),
            Is.EqualTo(Missing));
    }

    // The words of a tempo mark, and the parentheses around what is after them
    [TestCase(
        @"\tempo ""Più 2"" 4 = 100 c4",
        "noteQuarterUp P i ugrave two parenleft metNoteQuarterUp tuplet1 tuplet0 parenright")]
    [TestCase(@"\mark 5 c4", "noteQuarterUp E")]
    [TestCase(@"\mark ""Più"" c4", "noteQuarterUp P i ugrave")]
    [TestCase(@"c4^""Più""", "noteQuarterUp P i ugrave")]
    public void WordsOfATempoMark_Glyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(@"c1 \segnoMark 1", "fClef timeSigCommon noteWhole segno")]
    [TestCase(@"c1 \codaMark 1", "fClef timeSigCommon noteWhole coda")]
    [TestCase(@"c1 \segnoMark 3", "fClef timeSigCommon noteWhole segno three")]
    [TestCase(@"\textMark ""Più"" c1", "fClef timeSigCommon noteWhole P i ugrave")]
    [TestCase(@"c1 \textEndMark ""Più""", "fClef timeSigCommon noteWhole P i ugrave")]
    public void WordsOfATempoMark_GlyphsOfTheLine(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    // Leland has the signs of chord names, and its accidentals stand in them too
    [Test]
    public void ChordNamesHaveTheirGlyphs()
    {
        string score = music.Score(
            @"\chords { fis1:m7.5- ees:dim bes:maj7 } \new Staff { \clef bass c1 c c }");

        Assert.That(
            Answer("drawn_score(" + score + ")"),
            Is.EqualTo(
                "fClef timeSigCommon noteWhole F accidentalSharp csymHalfDiminished E"
                    + " accidentalFlat csymDiminished B csymMajorSeventh"));
    }

    // Every character that Luna accepts in words, see isDrawable in SymbolReader.java
    [TestCase(' ', '~')]
    [TestCase('\u00A1', '\u017F')]
    [TestCase('\u0400', '\u045F')]
    public void EdwinHasEveryLetter(char first, char last)
    {
        // Not what Luna refuses: a quote, a backslash and a hyphen that is not seen
        string words = "";
        for (char letter = first; letter <= last; letter++)
        {
            if (letter != '"' && letter != '\\' && letter != '\u00AD') words += letter;
        }

        Assert.That(IsDrawn(words), Is.EqualTo("true"));
    }

    [Test]
    public void EdwinHasThePunctuation()
    {
        string words = "\u2013\u2014\u2018\u2019\u201A\u201C\u201D\u201E\u2026";

        Assert.That(IsDrawn(words), Is.EqualTo("true"));
    }

    // A letter that Edwin does not have is noticed
    [Test]
    public void WordsWithoutAGlyphAreNoticed_WordsAtANoteThatEdwinDoesNotHave()
    {
        Assert.That(
            Answer(
                "drawn(&[Event::rest(Length::new(Duration::Quarter,"
                    + " 0)).with_text_over(\"\u65E5\")])"),
            Is.EqualTo(Missing));
    }

    [Test]
    public void WordsWithoutAGlyphAreNoticed_WordsThatEdwinDoesNotHave()
    {
        Assert.That(
            Answer(
                "drawn(&[Event::rest(Length::new(Duration::Quarter,"
                    + " 0)).with_tempo_words(\"\u65E5\")])"),
            Is.EqualTo(Missing));
    }

    [TestCase(@"\xNotesOn c4", "noteheadXBlack")]
    [TestCase(@"\harmonicsOn c4 r2. d1", "noteheadDiamondHalf restQuarter restHalf"
        + " noteheadDiamondWhole")]
    [TestCase(@"\time 4/2 \harmonicsOn e\breve", "fClef timeSig4 timeSig2"
        + " noteheadDiamondDoubleWhole")]
    [TestCase(
        @"\drummode { hh4 cb cb2 }",
        "noteheadXBlack noteheadTriangleUpBlack noteheadTriangleUpWhite")]
    [TestCase(
        @"\drummode { cymc4 vibs hhc hho }",
        "noteheadCircleX noteheadDiamondBlack noteheadXBlack brassMuteClosed"
            + " brassMuteOpen")]
    public void HeadsOfOtherShapes(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // An s is no glyph at all
    [Test]
    public void SpacerHasNoGlyph()
    {
        Assert.That(AllGlyphsOf("s4 c4"), Is.EqualTo("fClef timeSigCommon noteQuarterUp"));
    }

    // Time signatures: the two with a sign of their own, and every digit in the others
    [TestCase(@"\time 4/4 c4", "fClef timeSigCommon noteQuarterUp")]
    [TestCase(@"\time 2/2 c4", "fClef timeSigCutCommon noteQuarterUp")]
    [TestCase(@"\time 3/4 c4", "fClef timeSig3 timeSig4 noteQuarterUp")]
    [TestCase(@"\time 5/8 c4", "fClef timeSig5 timeSig8 noteQuarterUp")]
    [TestCase(@"\time 6/16 c4", "fClef timeSig6 timeSig1 noteQuarterUp")]
    [TestCase(@"\time 7/32 c8", "fClef timeSig7 timeSig3 timeSig2 note8thUp")]
    [TestCase(@"\time 9/64 c8", "fClef timeSig9 timeSig6 timeSig4 note8thUp")]
    [TestCase(@"\time 10/1 c4", "fClef timeSig1 timeSig0 noteQuarterUp")]
    public void TimeSignatures(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\numericTimeSignature \time 4/4 c4", "fClef timeSig4 noteQuarterUp")]
    [TestCase(@"\numericTimeSignature \time 2/2 c4", "fClef timeSig2 noteQuarterUp")]
    public void TimeSignaturesInNumbers(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    // Clefs are small where they change, and in full size on the next line, which bar 5 starts with
    // its number
    [TestCase(@"c1 \clef treble c c c c", "noteWhole gClefChange gClef five")]
    [TestCase(
        @"c1 \clef treble c \clef alto c c c", "noteWhole gClefChange cClefChange cClef five")]
    [TestCase(
        @"c1 \clef treble c \clef tenor c c c", "noteWhole gClefChange cClefChange cClef five")]
    [TestCase(@"c1 \clef treble c \clef bass c c c", "noteWhole gClefChange fClefChange five")]
    public void ClefsAreSmallWhereTheyChange(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\clef ""bass_8"" c1", "fClef clef8 timeSigCommon noteWhole")]
    [TestCase(@"\clef ""bass^15"" c1", "fClef clef15 timeSigCommon noteWhole")]
    public void NumberAtAClef(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    // Every accidental, also after a double one, and those of the keys
    [TestCase("cis4 c ces", "accidentalSharp noteQuarterUp accidentalNatural accidentalFlat")]
    [TestCase("cisis4 cis", "accidentalDoubleSharp noteQuarterUp accidentalNaturalSharp")]
    [TestCase("ceses4 ces", "accidentalDoubleFlat noteQuarterUp accidentalNaturalFlat")]
    [TestCase("c?4", "accidentalParensLeft accidentalNatural accidentalParensRight noteQuarterUp")]
    public void EveryAccidental(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [Test]
    public void RestForAWholeBarIsAWholeOne_Glyphs()
    {
        Assert.That(GlyphsOf("R1"), Is.EqualTo("restWhole"));
    }

    [TestCase(@"\time 6/1 R1*6", "fClef timeSig6 timeSig1 restLonga")]
    [TestCase(@"\time 9/1 R1*9", "fClef timeSig9 timeSig1 restMaxima")]
    [TestCase(@"\time 9/4 R1*9/4", "fClef timeSig9 timeSig4 restDoubleWhole")]
    [TestCase(@"\time 7/4 R1*7/4", "fClef timeSig7 timeSig4 restWhole")]
    [TestCase(@"\time 1/8 R8", "fClef timeSig1 timeSig8 restWhole")]
    [TestCase(@"\key cis \major cis1", "fClef accidentalSharp timeSigCommon noteWhole")]
    [TestCase(
        @"\key gis \major cis1",
        "fClef accidentalSharp accidentalDoubleSharp timeSigCommon noteWhole")]
    [TestCase(
        @"\key fes \major ces1",
        "fClef accidentalFlat accidentalDoubleFlat timeSigCommon noteWhole")]
    public void RestForAWholeBarIsAWholeOne_GlyphsOfTheLine(string notes, string expected)
    {
        Assert.That(AllGlyphsOf(notes), Is.EqualTo(expected));
    }

    [Test]
    public void ThereIsNoSignForATripleSharp_AKeyWithTripleSharps()
    {
        Assert.That(
            Answer("drawn(" + music.Part(@"\key disis \major r1") + ")"),
            Is.EqualTo(Missing));
    }

    [Test]
    public void ThereIsNoSignForATripleSharp_GlyphsOfTheLine()
    {
        Assert.That(
            AllGlyphsOf(@"\key ces \major ces1 \key c \major c"),
            Is.EqualTo("fClef accidentalFlat timeSigCommon noteWhole accidentalNatural"));
    }

    // Each dynamic is one glyph; p and f have longer names than the others
    [TestCase(@"c4\ppp", "noteQuarterUp dynamicPPP")]
    [TestCase(@"c4\pp", "noteQuarterUp dynamicPP")]
    [TestCase(@"c4\p", "noteQuarterUp dynamicPiano")]
    [TestCase(@"c4\mp", "noteQuarterUp dynamicMP")]
    [TestCase(@"c4\mf", "noteQuarterUp dynamicMF")]
    [TestCase(@"c4\f", "noteQuarterUp dynamicForte")]
    [TestCase(@"c4\ff", "noteQuarterUp dynamicFF")]
    [TestCase(@"c4\fff", "noteQuarterUp dynamicFFF")]
    [TestCase(@"c4\ppppp", "noteQuarterUp dynamicPPPPP")]
    [TestCase(@"c4\pppp", "noteQuarterUp dynamicPPPP")]
    [TestCase(@"c4\ffff", "noteQuarterUp dynamicFFFF")]
    [TestCase(@"c4\fffff", "noteQuarterUp dynamicFFFFF")]
    [TestCase(@"c4\sf", "noteQuarterUp dynamicSforzando1")]
    [TestCase(@"c4\sfz", "noteQuarterUp dynamicSforzato")]
    [TestCase(@"c4\fz", "noteQuarterUp dynamicForzando")]
    [TestCase(@"c4\rfz", "noteQuarterUp dynamicRinforzando2")]
    [TestCase(@"c4\fp", "noteQuarterUp dynamicFortePiano")]
    [TestCase(@"c4\sfp", "noteQuarterUp dynamicSforzandoPiano")]
    [TestCase(@"c4\n", "noteQuarterUp dynamicNiente")]
    public void EachDynamicIsOneGlyph(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // The font has no glyph for all of these
    [TestCase(@"c4\sp", "noteQuarterUp dynamicSforzando dynamicPiano")]
    [TestCase(@"c4\spp", "noteQuarterUp dynamicSforzando dynamicPP")]
    [TestCase(@"c4\sff", "noteQuarterUp dynamicSforzando dynamicFF")]
    public void DynamicOfTwoGlyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }
}
