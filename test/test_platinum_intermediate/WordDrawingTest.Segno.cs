using NUnit.Framework;

/// <summary>
/// Segno and coda signs, the order of what is over the staff, and where words start and end
/// </summary>
public partial class WordDrawingTest
{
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
            Is.EqualTo("barlines after it: 2"));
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
            Draw(new LeftReader.Builder()
                .Name("segno")
                .Other("F clef")
                .Build(), CMajor, "4/4", @"d1 d \segnoMark 1 \break d"),
            Is.EqualTo("farther right"));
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
                new HeightReader.Builder().Name("letter A").Other("segno").Build(),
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
                new HeightReader.Builder().Name("segno").Other("tempo quarter").Build(),
                CMajor,
                "4/4",
                @"d1 \segnoMark 3 \tempo 4 = 90 d4 d d d"),
            Is.EqualTo("over"));
    }

    [Test]
    public void OrderOfWhatIsOverTheStaff_SegnoOverWords()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("segno").Other("letter e").Build(),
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
            Is.EqualTo("barlines after it: 1"));
    }

    [Test]
    public void WordsStartWhereTheirBarlineOrNoteDoes_WordsInsideABar()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("letter A").Other("quarter stem down").Build(),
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
                new LeftReader.Builder().Name("letter A").Other("F clef").Build(),
                CMajor,
                "4/4",
                @"\textMark ""A"" d1",
                @"d1 \break \textMark ""A"" d"),
            Is.EqualTo("farther right"));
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
                new LeftReader.Builder().Name("letter A").Other("letter B").Build(),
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
                new HeightReader.Builder().Name("letter A").Other("letter B").Build(),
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
                new LeftReader.Builder().Name("letter F").Other("quarter stem down").Build(),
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
            Is.EqualTo("barlines after it: 2"));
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
                new LeftReader.Builder().Name("letter A").Other("common time").Build(),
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
                new LeftReader.Builder().Name("letter A").Other("quarter stem down").Build(),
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
                new LeftReader.Builder().Name("tempo quarter").Other("common time").Build(),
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
                new LeftReader.Builder().Name("tempo quarter").Other("quarter stem down").Build(),
                CMajor,
                "4/4",
                @"r2. \tempo 4 = 90 d4"),
            Is.EqualTo("same place"));
    }

    // With a \textLengthOn the next note waits for the end of the words
    [TestCase(@"d4^""aaaaaa"" d r2", "2.9 spaces")]
    [TestCase(@"\textLengthOn d4^""aaaaaa"" d r2", "6.28 spaces")]
    [TestCase(@"\textLengthOn d4 d^""aaaaaa"" r2", "2.9 spaces")]
    [TestCase(@"\textLengthOn \textLengthOff d4^""aaaaaa"" d r2", "2.9 spaces")]
    public void NotesWaitForLongWords(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void FirstTempoIsOverTheTimeSignature_TempoOfTheLowerStaff()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("tempo quarter").Other("quarter stem down").Build(),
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
