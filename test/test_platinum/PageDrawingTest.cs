using NUnit.Framework;

/// <summary>Titles, names and numbers, and the pages of a longer score</summary>
[TestFixture]
public class PageDrawingTest : DrawingTest
{
    private const string BothWords = @"\header { title = ""Waltz"" composer = ""Anna"" }";

    // The title is over the middle of the music and the composer over its right end, over all else
    [TestCase(
        @"\new Staff { c'1 d' }",
        BothWords,
        "Waltz over the middle, Anna up to the right end",
        Description = "title and composer")]
    [TestCase(
        @"\new Staff { c'1^""a"" d' }",
        BothWords,
        "Waltz over the middle, Anna up to the right end, a somewhere",
        Description = "title and composer over words")]
    [TestCase(
        @"\new Staff { c'1 d' }",
        @"\header { title = ""Waltz"" }",
        "Waltz over the middle",
        Description = "title")]
    [TestCase(
        @"\new Staff { c'1 d' }",
        @"\header { composer = ""Anna"" }",
        "Anna up to the right end",
        Description = "composer")]
    [TestCase(
        @"\new Staff { c'1 }",
        @"\header { composer = ""Annabellavonunduzubeispielhausen"" }",
        "Annabellavonunduzubeispielhausen from the left end",
        Description = "composer wider than the music")]
    public void TitleAndComposer(string staves, string header, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves, header), Is.EqualTo(expected));
    }

    private const string Violin = @"\with { instrumentName = ""Violin"" shortInstrumentName ="
        + @" ""Vln"" } ";

    private const string Piano = @"\with { instrumentName = ""Piano"" shortInstrumentName ="
        + @" ""Pno"" } ";

    [TestCase(
        @"\new Staff " + Violin + @"{ c'1 \break d' }",
        "Violin at 2, 2 at -5.78, Vln at -9",
        Description = "name")]
    [TestCase(
        @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff { c'1 } >>",
        "Piano at -2.5",
        Description = "name of a piano")]
    [TestCase(
        @"\new PianoStaff " + Piano + @"<< \new Staff " + Violin + @"{ c'1 } \new Staff { c'1 }"
            + @" >>",
        "Violin at 2, Piano at -2.5",
        Description = "names of all")]
    public void NamesOfStaves(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    [Test]
    public void WithThreeStavesItsNameWouldBeOnThatOfTheMiddleOne()
    {
        Assert.That(
            DrawScore(
                new WordsReader(),
                @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff " + Violin
                    + @"{ c'1 } \new Staff { c'1 } >>"),
            Is.EqualTo("Piano at -7, Violin at -7"));
    }

    // Every line but the first has the number of its first bar: a pickup does not count, and
    // neither does a bar that the next ending cuts off
    [TestCase(
        @"\new Staff { \repeat unfold 9 { c'1 } }",
        "5 at -5.78, 9 at -16.78",
        Description = "bar numbers")]
    [TestCase(
        @"\new Staff { \partial 4 c'4 \repeat unfold 5 { c'1 } }",
        "5 at -5.78",
        Description = "bar numbers after a pickup")]
    [TestCase(
        @"\new Staff { \partial 4 c'4 \break c'1 }",
        "",
        Description = "no bar number for the first bar")]
    [TestCase(
        @"\new Staff { \repeat volta 2 { c'1 } \alternative { { c'2 } { c'1 \break } } c'1 }",
        "3 at -5.78",
        Description = "bar numbers after endings")]
    public void EveryLineButTheFirstHasTheNumberOfItsFirstBar(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    // Unlike a pickup, a partial bar later on has a number
    [TestCase(
        @"\new Staff { c'1 \partial 4 c'4 \break c'1 }",
        "3 at -5.78",
        Description = "bar numbers after a partial bar")]
    [TestCase(
        @"\new Staff { c'2 \partial 4 c'4 \break c'1 }",
        "2 at -5.78",
        Description = "bar numbers after a \\partial in a bar")]
    [TestCase(
        @"\new Staff { c'1 \cadenzaOn c' \cadenzaOff c' \break c' }",
        "3 at -5.78",
        Description = "bar numbers after a cadenza")]
    [TestCase(
        @"\new Staff { c'1 \cadenzaOn c' \break c' \cadenzaOff c' }",
        "",
        Description = "no bar number where a bar goes on")]
    [TestCase(
        @"\new Staff { \repeat unfold 9 { c'1 } \break c'1 }",
        "5 at -5.78, 9 at -16.78, 10 at -27.78",
        Description = "bar numbers of two digits")]
    [TestCase(
        @"\new Staff { c'1 \break c' } \new Staff { c'1 c' }",
        "2 at -14.78",
        Description = "one bar number for all staves")]
    public void PartialBarLaterOnHasANumber(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    private const string TwelveBars = @"\new Staff { \clef bass \repeat unfold 12 { d4 d d d }"
        + @" }";

    // On pages every line but the last one goes from margin to margin, with as many bars as fit;
    // the paper of these tests has room for two systems of one staff
    [TestCase(0, TwelveBars, "2 lines, 0 from the margin", Description = "the first page")]
    [TestCase(1, TwelveBars, "1 lines, -8 from the margin", Description = "the last page")]
    [TestCase(9, TwelveBars, "no page", Description = "no more pages")]
    [TestCase(
        0,
        @"\new Staff { d1 d \pageBreak d d }",
        "1 lines, 0 from the margin",
        Description = "a \\pageBreak")]
    public void Pages_Page(int page, string staves, string expected)
    {
        Assert.That(DrawPage(new PageReader(), page, staves), Is.EqualTo(expected));
    }

    [Test]
    public void Pages_AfterAPageBreak()
    {
        Assert.That(
            DrawPage(new CountReader("2 whole"), 1, @"\new Staff { d1 d \pageBreak d d }"),
            Is.EqualTo("2 whole"));
    }

    // Without pages it is only a new line
    [Test]
    public void WithoutPagesAPageBreakIsOnlyANewLine()
    {
        Assert.That(
            DrawScore(
                new CountReader("2 F clef"), @"\new Staff { \clef bass d1 d \pageBreak d d }"),
            Is.EqualTo("2 F clef"));
    }

    // Lines are as long with a name in front of them, and one that a \break ends after one bar is
    // spread out too
    [Test]
    public void LinesAreAsLongWithANameInFrontOfThem()
    {
        Assert.That(
            DrawPage(
                new PageReader(),
                0,
                @"\new Staff " + Violin + @"{ d1 \break \repeat unfold 30 { d1 } }"),
            Is.EqualTo("2 lines, 0 from the margin"));
    }

    // A bar that is too wide is squeezed
    [Test]
    public void BarThatIsTooWideIsSqueezed()
    {
        Assert.That(
            DrawPage(new PageReader(), 0, @"\new Staff { \repeat unfold 32 { d32 } d1 }"),
            Is.EqualTo("2 lines, -49 and 0 from the margin"));
    }

    private const string Header = @"\header { title = ""Sonata"" composer = ""Nobody"" }";

    // The title is on the first page, and the others have a number, on the outer side of a book
    [Test]
    public void WordsAndNumbersOnPages_WordsOnTheFirstPage()
    {
        Assert.That(
            DrawPage(new WordsReader(), 0, TwelveBars, Header),
            Is.EqualTo("Sonata over the middle, Nobody up to the right end, 5 at -5.78"));
    }

    [Test]
    public void WordsAndNumbersOnPages_TheNumberOfTheSecondPage()
    {
        Assert.That(
            DrawPage(new PageNumberReader(), 1, TwelveBars, Header),
            Is.EqualTo("2 at the left"));
    }

    [Test]
    public void WordsAndNumbersOnPages_TheNumberOfTheThirdPage()
    {
        Assert.That(
            DrawPage(new PageNumberReader(), 2, @"\new Staff { d1 \pageBreak d1 \pageBreak d1 }"),
            Is.EqualTo("3 at the right"));
    }

    // A system that is taller than the page still gets a page of its own
    [Test]
    public void SystemThatIsTallerThanThePageStillGetsAPageOfItsOwn()
    {
        Assert.That(
            DrawPage(
                new PageReader(),
                1,
                @"\new Staff { d1 \break d1 } \new Staff { d1 d1 } \new Staff { d1 d1 } \new"
                    + @" Staff { d1 d1 }"),
            Is.EqualTo("4 lines, -49 from the margin"));
    }

    // In a window, music that fits is one drawing of its own size, and any other has pages that are
    // as large as the window; this one is 600 by 300 pixels
    [TestCase(@"\new Staff { d1 d d d d }", "1, smaller", Description = "short music")]
    [TestCase(
        @"\new Staff { \repeat unfold 80 { d4 d d d } }",
        "5, as large",
        Description = "long music")]
    [TestCase(
        @"\new Staff { d1 \pageBreak d }",
        "2, as large",
        Description = "a \\pageBreak in short music")]
    [TestCase(
        @"\new Staff { << { d1 } \\ { b,1 \pageBreak } >> d1 }",
        "2, as large",
        Description = "a \\pageBreak in a second voice")]
    public void PagesInAWindow(string staves, string expected)
    {
        Assert.That(PagesInWindow(staves), Is.EqualTo(expected));
    }

    // Where each page starts, in quarters after the first note, also when that is in a pickup
    [TestCase(@"\new Staff { d1 d \pageBreak d \pageBreak d }", "0, 8, 12")]
    [TestCase(@"\new Staff { \partial 4 d4 d1 \pageBreak d }", "0, 5")]
    [TestCase(@"\new Staff { d1 \pageBreak d } \new Staff { R1*2 }", "0, 4")]
    [TestCase(@"\new Staff { \partial 4 d4 d1 }", "0")]
    public void WhereEachPageStarts(string staves, string expected)
    {
        Assert.That(PageStarts(staves), Is.EqualTo(expected));
    }
}
