using NUnit.Framework;

/// <summary>Words, tempos and rehearsal marks</summary>
[TestFixture]
public partial class WordDrawingTest : DrawingTest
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
                new HeightReader.Builder().Name("letter r").Other("trill").Build(),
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
                new HeightReader.Builder().Name("letter a").Other("letter r").Build(),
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
                new HeightReader.Builder().Name("letter r").Other("p").Build(),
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
                new HeightReader.Builder().Name("letter r").Other("quarter stem up").Build(),
                CMajor,
                "4/4",
                "<< { d'4 e f g } \\\\ { d,4" + Rit + @" d d d\stopTextSpan } >> r1"),
            Is.EqualTo("over"));
    }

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
            Draw(new LeftReader.Builder()
                .Name("letter A")
                .Other("head")
                .Build(), CMajor, "4/4", @"r2. <c e>4^""A"""),
            Is.EqualTo("same place"));
    }

    [TestCase(@"\halign #-1 A", "same place")]
    [TestCase(@"\halign #1 A", "farther left")]
    [TestCase(@"\translate #'(2 . 0) A", "farther right")]
    [TestCase(@"\translate #'(-2 . 0) A", "farther left")]
    public void MovedWords_Side(string markup, string expected)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("letter A")
                .Other("quarter stem up")
                .Build(), CMajor, "4/4", @"e,4^\markup " + markup + " r r2"),
            Is.EqualTo(expected));
    }

    [TestCase(@"{ \raise #1 A b }", "over")]
    [TestCase(@"{ \lower #1 A b }", "under")]
    [TestCase(@"{ A \hspace #4 b }", "same height")]
    public void MovedWords_Height(string markup, string expected)
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("letter A")
                .Other("letter b")
                .Build(), CMajor, "4/4", @"c4^\markup " + markup + " r r2"),
            Is.EqualTo(expected));
    }

    // The first ones are the nearest, and those that would touch are at different heights
    [TestCase(@"c4^""A""^""b"" r r2", "under", Description = "two words over a note")]
    [TestCase(@"c4_""A""_""b"" r r2", "over", Description = "two words under a note")]
    [TestCase(@"c4^""A long one"" c^""b"" r2", "under", Description = "long words")]
    [TestCase(@"c4^""A"" c^""b"" r2", "same height", Description = "short words")]
    public void FirstWordsAreTheNearest(string notes, string expected)
    {
        Assert.That(
            Draw(new HeightReader.Builder()
                .Name("letter A")
                .Other("letter b")
                .Build(), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    [Test]
    public void ThereIsRoomUnderLongWordsThatStartOverAHighNote_WordsUnderLongOnes()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("letter A").Other("letter b").Build(),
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
                new HeightReader.Builder().Name("letter A").Other("tempo quarter").Build(),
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
                @"\tempo ""aaa"" 16.. = 999 c16 \tempo 1 = 20 d e f \tempo 1 = 30 g4 r2"),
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
                new LeftReader.Builder().Name("letter A").Other("quarter stem down").Build(),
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
                new LeftReader.Builder().Name("letter A").Other("eighth rest").Build(),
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
                new LeftReader.Builder().Name("letter A").Other("common time").Build(),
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
            Draw(new HeightReader.Builder()
                .Name("letter A")
                .Other("letter B")
                .Build(), CMajor, "4/4", notes),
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
}
