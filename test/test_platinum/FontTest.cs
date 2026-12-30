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
public class FontTest : BatchedTest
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

    // An articulation is on the side of the head where the stem is not: under c, and over g
    [TestCase("-.", "articStaccato")]
    [TestCase("-!", "articStaccatissimo")]
    [TestCase("--", "articTenuto")]
    [TestCase("-_", "articTenutoStaccato")]
    [TestCase("->", "articAccent")]
    [TestCase("-^", "articMarcato")]
    public void ArticulationIsUnderALowNote(string mark, string glyph)
    {
        Assert.That(GlyphsOf("c4" + mark), Is.EqualTo(glyph + "Below noteQuarterUp"));
    }

    [TestCase("-.", "articStaccato")]
    [TestCase("-!", "articStaccatissimo")]
    [TestCase("--", "articTenuto")]
    [TestCase("-_", "articTenutoStaccato")]
    [TestCase("->", "articAccent")]
    [TestCase("-^", "articMarcato")]
    public void ArticulationIsOverAHighNote(string mark, string glyph)
    {
        Assert.That(GlyphsOf("g4" + mark), Is.EqualTo(glyph + "Above noteQuarterDown"));
    }

    [TestCase(@"c4\fermata", "noteQuarterUp fermataAbove")]
    [TestCase(@"c4\shortfermata", "noteQuarterUp fermataShortAbove")]
    [TestCase(@"c4\longfermata", "noteQuarterUp fermataLongAbove")]
    [TestCase(@"c4\verylongfermata", "noteQuarterUp fermataVeryLongAbove")]
    [TestCase(@"c4_\shortfermata", "noteQuarterUp fermataShortBelow")]
    [TestCase(@"c4_\longfermata", "noteQuarterUp fermataLongBelow")]
    [TestCase(@"c4_\verylongfermata", "noteQuarterUp fermataVeryLongBelow")]
    [TestCase(@"c4\unaCorda", "noteQuarterUp u n a c o r d")]
    [TestCase(@"c4\sostenutoOn", "noteQuarterUp S o s t period P e d")]
    [TestCase(@"c4\cresc d\!", "noteQuarterUp noteQuarterDown c r e s period")]
    [TestCase(@"c4\decresc d\!", "noteQuarterUp noteQuarterDown d e c r s period")]
    [TestCase(@"\dimTextDecr c4\> d\!", "noteQuarterUp noteQuarterDown d e c r period")]
    [TestCase(@"c4\dim d\!", "noteQuarterUp noteQuarterDown d i m period")]
    [TestCase(@"c4\sustainOn", "noteQuarterUp keyboardPedalPed")]
    [TestCase(
        @"c4\sustainOn d\sustainOff",
        "noteQuarterUp noteQuarterDown keyboardPedalPed keyboardPedalUp")]
    [TestCase(@"c4 \breathe", "noteQuarterUp breathMarkComma")]
    [TestCase(@"c4 \caesura", "noteQuarterUp caesura")]
    [TestCase(
        @"\ottava 1 c'4 \ottava 2 c''4 \ottava 3 c'''4",
        "noteQuarterUp ottava quindicesima ventiduesima")]
    [TestCase(
        "c4-0-1-2-3-4-5",
        "noteQuarterUp fingering0 fingering1 fingering2 fingering3 fingering4 fingering5")]
    public void ArticulationsAndOtherSigns_Glyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // A tremolo is up to four lines; its note is drawn in parts
    [TestCase("c4:8 r", "noteheadBlack tremolo1 restQuarter")]
    [TestCase("c4:16 r", "noteheadBlack tremolo2 restQuarter")]
    [TestCase("c4:32 r", "noteheadBlack tremolo3 restQuarter")]
    [TestCase("c4:64 r", "noteheadBlack tremolo4 restQuarter")]
    [TestCase(@"c4\downbow", "noteQuarterUp stringsDownBow")]
    // The dynamics in words are one glyph when there is such a one, and one for each letter if not
    [TestCase(@"c4^\markup \dynamic sfz", "noteQuarterUp dynamicSforzato")]
    [TestCase(@"c4^\markup \dynamic mnrs", "noteQuarterUp dynamicMezzo dynamicNiente"
        + " dynamicRinforzando dynamicSforzando")]
    [TestCase(@"c4\upbow", "noteQuarterUp stringsUpBow")]
    [TestCase(@"c4_\fermata_\downbow", "noteQuarterUp fermataBelow stringsDownBowTurned")]
    [TestCase(@"c4_\upbow", "noteQuarterUp stringsUpBowTurned")]
    [TestCase(
        "c4^.^-^>^!",
        "noteQuarterUp articStaccatoAbove articTenutoAbove articAccentAbove"
            + " articStaccatissimoAbove")]
    [TestCase(
        @"c4\prall\mordent\turn\reverseturn\trill",
        "noteQuarterUp ornamentShortTrill ornamentMordent ornamentTurn ornamentTurnInverted"
            + " ornamentTrill")]
    [TestCase(
        @"c4\prallprall\prallmordent\upprall\downprall\prallup\pralldown\lineprall",
        "noteQuarterUp ornamentTremblement ornamentPrecompTrillWithMordent"
            + " ornamentPrecompSlideTrillDAnglebert ornamentPrecompMordentUpperPrefix"
            + " ornamentPrecompTrillSuffixDandrieu ornamentPrecompTrillLowerSuffix"
            + " ornamentPrecompAppoggTrill")]
    [TestCase(
        @"c4\upmordent\downmordent\slashturn\haydnturn",
        "noteQuarterUp ornamentPrecompSlideTrillBach ornamentPrecompInvertedMordentUpperPrefix"
            + " ornamentTurnSlash ornamentHaydn")]
    [TestCase(@"c4\bachschleifer", "ornamentSchleifer noteQuarterUp")]
    [TestCase(@"c1\startTrillSpan c1\stopTrillSpan", "noteWhole ornamentTrill wiggleTrill")]
    [TestCase(
        @"c4\open\stopped\snappizzicato\flageolet",
        "noteQuarterUp brassMuteOpen brassMuteClosed pluckedSnapPizzicatoAbove stringsHarmonic")]
    public void TremoloIsUpToFourLines(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\acciaccatura cis8 d4",
        "accidentalSharp noteheadBlack flag8thUp graceNoteSlashStemUp noteQuarterDown")]
    [TestCase(
        @"<< { r4 } \\ { \slashedGrace d8 c4 } >>",
        "restQuarter noteheadBlack flag8thDown graceNoteSlashStemDown noteQuarterDown")]
    [TestCase(
        @"\afterGrace c4 { cis16. }",
        "noteQuarterUp accidentalSharp noteheadBlack augmentationDot flag16thUp")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { c1 } { c1 } }",
        "noteWhole repeatDot tuplet1 metAugmentationDot tuplet2")]
    public void GraceNotesAreTheSameGlyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // Titles are bold, and have accents too; the numbers of bars are plain
    [Test]
    public void TitlesAreBold()
    {
        Assert.That(
            Answer("titled(\"Żółć: Frédéric’s Вальс\", " + music.Part("c1") + ")"),
            Is.EqualTo("drawn"));
    }

    [Test]
    public void PickerOffersWholeNotesToSixteenthsAndTheirRests()
    {
        Assert.That(
            Answer("picked(&Symbol::NOTES)"),
            Is.EqualTo("noteWhole noteHalfUp noteQuarterUp note8thUp note16thUp"));
    }

    // The brace is the last to be drawn
    [Test]
    public void LelandHasTheBraceOfAPiano_LelandDrawsAPiano()
    {
        Assert.That(
            Answer("drawn_for_piano(" + music.Part("r1") + ")"),
            Is.EqualTo("fClef timeSigCommon restWhole brace"));
    }

    // The five is the number of the bar that the second line starts with
    [Test]
    public void LelandHasTheSignsOfPercentRepeats()
    {
        Assert.That(
            GlyphsOf(
                @"\repeat percent 2 { c1 } \repeat percent 2 { d1 e } \repeat percent 2 { r2 }"),
            Is.EqualTo("noteWhole repeat1Bar repeat2Bars restHalf repeatBarSlash five"));
    }

    [Test]
    public void LelandHasTheBracketOfAGroup()
    {
        string score = music.Score(
            @"\new ChoirStaff << \new Staff { \clef bass r1 } \new Staff { \clef bass r1 } >>");

        Assert.That(
            Answer("drawn_score(" + score + ")"),
            Is.EqualTo("fClef timeSigCommon restWhole bracketTop bracketBottom"));
    }

    [Test]
    public void LelandHasTheBraceOfAPiano_TheRestsOfThePicker()
    {
        Assert.That(
            Answer("picked(&Symbol::RESTS)"),
            Is.EqualTo("restWholeLegerLine restHalfLegerLine restQuarter rest8th rest16th"));
    }

    /// <summary>What is drawn after the clef and the time signature that every line starts with
    /// </summary>
    private string GlyphsOf(string notes)
    {
        const string Start = "fClef timeSigCommon ";
        string glyphs = AllGlyphsOf(notes);
        return glyphs.StartsWith(Start) ? glyphs.Substring(Start.Length) : glyphs;
    }

    private string AllGlyphsOf(string notes)
    {
        return Answer("drawn(" + music.Part(notes) + ")");
    }

    /// <summary>Whether Edwin has the words, first with its bold letters and then with the others
    /// </summary>
    private string IsDrawn(string words)
    {
        string notes = "\\tempo \"" + words + "\" c4^\"" + words + "\"";
        return Answer("is_drawn(" + music.Part(notes) + ")");
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates =
        {
            "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi",
            "body/diana_skrifa", SkrifaLine()
        };
        return music.Ask("font", crates, Rust, questions);
    }

    // The version of skrifa that Diana itself uses, as its Cargo.toml has it
    private static string SkrifaLine()
    {
        string manifest = Path.Combine(Project.Root, "body", "diana_skrifa", "Cargo.toml");
        foreach (string line in File.ReadAllLines(manifest))
        {
            if (line.StartsWith("skrifa = ")) return line;
        }
        throw new Exception("diana_skrifa does not use skrifa");
    }

    /// <summary>The functions in Rust that the questions call</summary>
    private const string Rust = """
        use diana_glyph_spi::{GlyphSource, Outline};
        use diana_music::*;
        use skrifa::MetadataProvider;

        /// A real font, but the path of a glyph is only its name, so the SVG says what was drawn
        struct NamedFont {
            shapes: Box<dyn GlyphSource>,
            font: skrifa::FontRef<'static>,
        }

        impl GlyphSource for NamedFont {
            fn outline(&self, character: char) -> Option<Outline> {
                let outline = self.shapes.outline(character)?;
                let glyph = self.font.charmap().map(character)?;
                let name = self.font.glyph_names().get(glyph)?;
                Some(Outline { svg_path: format!("<{name}>"), bounds: outline.bounds })
            }

            fn advance(&self, character: char) -> Option<f32> {
                self.shapes.advance(character)
            }

            fn units_per_em(&self) -> f32 {
                self.shapes.units_per_em()
            }
        }

        fn named(bytes: &'static [u8]) -> Box<dyn GlyphSource> {
            Box::new(NamedFont {
                shapes: diana_skrifa::SkrifaFont::load(bytes).expect("it is a font"),
                font: skrifa::FontRef::new(bytes).expect("it is a font"),
            })
        }

        fn engraver() -> diana_gfx::Engraver {
            let fonts = diana_gfx::FontGroup {
                music: named(diana_gfx::LELAND_OTF),
                text: named(diana_gfx::EDWIN_ROMAN_OTF),
                bold_text: named(diana_gfx::EDWIN_BOLD_OTF),
                italic_text: named(diana_gfx::EDWIN_ITALIC_OTF),
                bold_italic_text: named(diana_gfx::EDWIN_BOLD_ITALIC_OTF),
            };
            diana_gfx::Engraver::new(fonts, 96.0)
        }

        /// The names of the glyphs in the order they are drawn, each only the first time
        fn names(svg: &str) -> String {
            let mut names: Vec<&str> = Vec::new();
            for part in svg.split("\"<").skip(1) {
                let name = part.split('>').next().unwrap();
                if !names.contains(&name) {
                    names.push(name);
                }
            }
            names.join(" ")
        }

        fn drawn(events: &[Event]) -> String {
            drawn_with(events, 1, Vec::new())
        }

        /// The same music on two staves of a piano
        fn drawn_for_piano(events: &[Event]) -> String {
            let piano = PianoStaff { first: 0, last: 1, name: InstrumentName::default(), stays_together: true };
            drawn_with(events, 2, vec![piano])
        }

        fn drawn_score(score: &Score) -> String {
            match engraver().score(&rastral(), score) {
                Some(drawing) => names(&drawing.svg),
                None => "a glyph is missing".to_string(),
            }
        }

        fn drawn_with(events: &[Event], count: usize, pianos: Vec<PianoStaff>) -> String {
            match engraver().score(&rastral(), &score_of(events, count, pianos)) {
                Some(drawing) => names(&drawing.svg),
                None => "a glyph is missing".to_string(),
            }
        }

        fn score_of(events: &[Event], count: usize, pianos: Vec<PianoStaff>) -> Score {
            let staff = Staff {
                name: InstrumentName::default(),
                kind: StaffKind::Usual,
                when_empty: WhenEmpty::Kept,
                instrument: Instrument::AcousticGrand,
                clef: Clef::BASS,
                key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
                time: Time { beats: 4, beat: Duration::Quarter, groups: &[] },
                pickup: None,
                verses_over: 0,
                events: events.to_vec(),
            };
            Score {
                heading: Heading::default(),
                staves: vec![staff; count],
                pianos,
                groups: Vec::new(),
                chord_lines: Vec::new(),
            }
        }

        fn rastral() -> diana_rastral_spi::Rastral {
            diana_rastral_spi::Rastral {
                staff_height_mm: 7.0,
                line_count: 5,
                line_thickness_mm: 0.15,
            }
        }

        /// Whether the fonts have a title and composer with these letters
        fn titled(words: &str, events: &[Event]) -> String {
            let mut score = score_of(events, 1, Vec::new());
            score.heading.title = Some(words.to_string());
            score.heading.composer = Some(words.to_string());
            match engraver().score(&rastral(), &score) {
                Some(_) => "drawn".to_string(),
                None => "a glyph is missing".to_string(),
            }
        }

        /// Whether the fonts have all of it, when its glyphs are too many to name
        fn is_drawn(events: &[Event]) -> bool {
            drawn(events) != "a glyph is missing"
        }

        fn picked(symbols: &[Symbol]) -> String {
            let Some(svgs) = engraver().symbol_svgs(symbols) else {
                return "a glyph is missing".to_string();
            };
            let mut all = String::new();
            for symbol in symbols {
                all += &svgs[symbol];
            }
            names(&all)
        }
        """;
}
