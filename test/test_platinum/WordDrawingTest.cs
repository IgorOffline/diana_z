using NUnit.Framework;

/// <summary>Words, tempos and rehearsal marks</summary>
[TestFixture]
public class WordDrawingTest : DrawingTest
{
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

    [TestCase(@"\tempo 4 = 72 c1", "=72")]
    [TestCase(@"\tempo 4 = 72 - 108 c1", "=72-108")]
    [TestCase(@"\tempo ""A"" 4 = 72 - 108 c1", "=72-108")]
    public void RangeOfTemposHasALineBetweenItsNumbers(string notes, string expected)
    {
        Assert.That(Draw(new TempoReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // With a \textLengthOn the next note waits for the end of the words
    [TestCase(@"d4^""aaaaaa"" d r2", "2.7 spaces")]
    [TestCase(@"\textLengthOn d4^""aaaaaa"" d r2", "6.28 spaces")]
    [TestCase(@"\textLengthOn d4 d^""aaaaaa"" r2", "2.7 spaces")]
    [TestCase(@"\textLengthOn \textLengthOff d4^""aaaaaa"" d r2", "2.7 spaces")]
    public void NotesWaitForLongWords(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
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

    // Also between two notes that are far apart, where the slur is higher than at either of them;
    // the short notes of the second staff make that room
    [TestCase(@"f2^""dolce""( c4) r")]
    [TestCase(@"f2^""espress.""\( c4\) r")]
    [TestCase(@"c'2_""espress.""_( d4) r")]
    [TestCase(@"f1^""espress.""( c4) r")]
    public void WordsAreClearOfSlurs(string notes)
    {
        string runs = "c16 c c c c c c c c c c c c c c c";
        Assert.That(
            Draw(new WordsAtSlurReader(), CMajor, "4/4", notes, runs), Is.EqualTo("clear"));
    }
}
