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

    // All words of a heading, from the top down, and those under the music
    [TestCase(
        @"\header { dedication = ""Ada"" title = ""Bo"" subtitle = ""Cy"" subsubtitle = ""Di"" }",
        "Ada over the middle, Bo over the middle, Cy over the middle, Di over the middle")]
    [TestCase(
        @"\header { poet = ""Ed"" instrument = ""Fa"" composer = ""Gu"" meter = ""Hy"" arranger ="
            + @" ""Ib"" piece = ""Jo"" opus = ""Ka"" }",
        "Ed from the left end, Fa over the middle, Gu up to the right end, Hy from the left end,"
            + " Ib up to the right end, Jo from the left end, Ka up to the right end")]
    [TestCase(
        @"\header { tagline = ""Lu"" title = ""Bo"" copyright = ""My"" }",
        "Bo over the middle, My over the middle, Lu over the middle")]
    // Without room for both, the one at the right goes on after the end of the music
    [TestCase(
        @"\header { poet = ""Annabellavonunduzu"" composer = ""Carolinabella"" }",
        "Annabellavonunduzu from the left end, Carolinabella somewhere")]
    public void WordsAroundTheMusic(string header, string expected)
    {
        string staff = @"\new Staff { c'1 d' }";
        Assert.That(DrawScore(new WordsReader(), staff, header), Is.EqualTo(expected));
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
    [TestCase(
        @"\new ChoirStaff " + Piano + @"<< \new Staff { c'1 } \new Staff { c'1 } >>",
        "Piano at -2.5",
        Description = "name of a group")]
    // As high as each other, so one is in front of the other
    [TestCase(
        @"\new StaffGroup " + Violin + @"<< \new PianoStaff " + Piano + @"<< \new Staff { c'1 }"
            + @" \new Staff { c'1 } >> >>",
        "Violin at -2.5, Piano at -2.5",
        Description = "name of a group and its piano")]
    // The number is over the end of the bracket, not at -5.78
    [TestCase(
        @"\new StaffGroup << \new Staff { c'1 \break d' } \new Staff { c'1 d' } >>",
        "2 at -14.18",
        Description = "bar number over a bracket")]
    // A line has the name that is set at its start or before it
    [TestCase(
        @"\new Staff " + Violin + @"{ c'1 \break \set Staff.shortInstrumentName = ""Vla"" d' }",
        "Violin at 2, 2 at -5.78, Vla at -9",
        Description = "another name from a line on")]
    [TestCase(
        @"\new Staff " + Violin + @"{ c'1 \break d'2 \set Staff.shortInstrumentName = ""Vla"" d' }",
        "Violin at 2, 2 at -5.78, Vln at -9",
        Description = "another name too late for the line")]
    [TestCase(
        @"\new Staff " + Violin + @"{ \partial 4 c'4 c'1 \break"
            + @" \set Staff.shortInstrumentName = ""Vla"" d' }",
        "Violin at 2, 2 at -5.78, Vla at -9",
        Description = "another name after a pickup")]
    [TestCase(
        @"\new Staff " + Violin + @"{ c'1 \break \set Staff.shortInstrumentName = """" d' }",
        "Violin at 2, 2 at -5.78",
        Description = "no name any more")]
    [TestCase(
        @"\new Staff \with { instrumentName = \markup \column { ""One"" ""Two"" } } { c'1 }",
        "One at 3.5, Two at 0.5",
        Description = "name on two lines")]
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
        @"\new Staff { \once \omit Score.BarNumber \repeat unfold 4 { c'1 } \once \hide"
            + @" Score.BarNumber \repeat unfold 5 { c'1 } }",
        "9 at -16.78",
        Description = "a bar number that is hidden")]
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
        "1. somewhere, 2. somewhere, 3 at -5.78",
        Description = "bar numbers after endings")]
    public void EveryLineButTheFirstHasTheNumberOfItsFirstBar(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff { c'1 \partial 4 c'4 \break c'1 }",
        "3 at -5.78",
        Description = "bar numbers after a partial bar")]
    [TestCase(
        @"\new Staff { c'2 \partial 4 c'4 \break c'1 }",
        "2 at -5.78",
        Description = "bar numbers after a \\partial in a bar")]
    [TestCase(
        @"\new Staff { \time 3/4 \partial 4*7 c'1 c'2. \break c'2. \break c'2. }",
        "2 at -16.78",
        Description = "bar numbers after a pickup of more than two bars")]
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
    [TestCase(
        @"\new Staff { c'1 \compressMMRests R1*3 \break c'1 }",
        "5 at -5.78",
        Description = "bar numbers after many bars in one")]
    public void PartialBarLaterOnHasANumber(string staves, string expected)
    {
        Assert.That(DrawScore(new WordsReader(), staves), Is.EqualTo(expected));
    }

    private const string TwelveBars = @"\new Staff { \clef bass \repeat unfold 12 { d4 d d d }"
        + @" }";

    // On pages every line goes from margin to margin, unless the music has only one; the paper of
    // these tests has room for two systems of one staff
    [TestCase(0, TwelveBars, "2 lines, 0 from the margin", Description = "the first page")]
    [TestCase(1, TwelveBars, "1 lines, 0 from the margin", Description = "the last page")]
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

    private const string NoPageBreak =
        @"\new Staff { d1 \break d1 \noPageBreak \break d1 \break d1 }";

    // After a \noPageBreak the page goes on, so it ends a line earlier; where it cannot, as on a
    // page whose lines all ask for that, it ends where it would without them
    [TestCase(
        0, NoPageBreak, "1 lines, 0 from the margin", Description = "a page that ends earlier")]
    [TestCase(
        1,
        NoPageBreak,
        "2 lines, 0 from the margin",
        Description = "the lines on both sides on one page")]
    [TestCase(
        0,
        @"\new Staff { d1 \noPageBreak \break d1 \noPageBreak \break d1 }",
        "2 lines, 0 from the margin",
        Description = "a page that cannot end earlier")]
    public void Pages_NoPageBreak(int page, string staves, string expected)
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

    [Test]
    public void BarThatIsTooWideIsSqueezed()
    {
        Assert.That(
            DrawPage(new PageReader(), 0, @"\new Staff { \repeat unfold 32 { d32 } d1 }"),
            Is.EqualTo("2 lines, 0 from the margin"));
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

    private const string Foot = @"\header { instrument = ""Viola"" copyright = ""Me"" tagline ="
        + @" ""End"" }";

    // The copyright is on the first page, the tagline on the last one, whose music ends before the
    // page does, and the instrument on all
    [TestCase(0, "Viola over the middle, Me over the middle")]
    [TestCase(1, "2 from the left end, Viola over the middle, 2 at 5.22")]
    [TestCase(2, "Viola over the middle, 3 up to the right end, 3 at 5.22, End over the middle")]
    public void WordsAtTheFootOfPages(int page, string expected)
    {
        string staff = @"\new Staff { d1 \pageBreak d1 \pageBreak d1 }";
        Assert.That(DrawPage(new WordsReader(), page, staff, Foot), Is.EqualTo(expected));
    }

    [TestCase(0, "3.36")]
    [TestCase(2, "3.36")]
    public void WordsAtTheFootStandAtTheMargin(int page, string expected)
    {
        string staff = @"\new Staff { d1 \pageBreak d1 \pageBreak d1 }";
        Assert.That(DrawPage(new FootReader(), page, staff, Foot), Is.EqualTo(expected));
    }

    // Up to a \break or the end the lines are about as full as each other, and no bar is alone
    [TestCase(@"\repeat unfold 8 { d1 } \break d1", "4 4")]
    [TestCase(@"\repeat unfold 10 { d1 } \pageBreak d1", "5 5")]
    [TestCase(@"\repeat unfold 14 { d1 } \break d1", "7 7")]
    [TestCase(@"\repeat unfold 16 { d1 } \break d1", "6 5", Description = "5 on the next page")]
    [TestCase(@"\repeat unfold 7 { d1 \noBreak } d1 d1 \break d1", "8 1")]
    [TestCase(@"\repeat unfold 8 { d1 } d1", "5 4")]
    [TestCase(@"d1 \break \repeat unfold 8 { d1 }", "1 4", Description = "4 on the next page")]
    [TestCase(@"\repeat unfold 5 { d1 }", "5")]
    public void BarsOnEachLine(string notes, string expected)
    {
        string staff = @"\new Staff { " + notes + " }";
        Assert.That(DrawPage(new PerLineReader("whole"), 0, staff), Is.EqualTo(expected));
    }

    // Music with one line keeps its own width; the last of several goes to the margin
    [TestCase("d1", false)]
    [TestCase(@"d1 \break d1", true)]
    public void LastLineGoesToTheMargin(string notes, bool expected)
    {
        string lines = DrawPage(new PageReader(), 0, @"\new Staff { " + notes + " }");
        Assert.That(lines.EndsWith("lines, 0 from the margin"), Is.EqualTo(expected), lines);
    }

    private const string TwoLines = @"\new Staff { \clef bass d1 \break d1 }";

    // Under four lines of words, there is only room for both lines of music without them
    [TestCase(0, "", "2 lines, 0 from the margin")]
    [TestCase(0, @"tagline = ""End""", "1 lines, 0 from the margin")]
    [TestCase(1, @"tagline = ""End""", "1 lines, 0 from the margin")]
    [TestCase(0, @"copyright = ""Me""", "1 lines, 0 from the margin")]
    public void WordsAtTheFootNeedRoom(int page, string foot, string expected)
    {
        string header = Header.Replace(
            "}", @"subtitle = ""Old"" dedication = ""Ada"" " + foot + " }");
        Assert.That(DrawPage(new PageReader(), page, TwoLines, header), Is.EqualTo(expected));
    }

    [Test]
    public void SystemThatIsTallerThanThePageStillGetsAPageOfItsOwn()
    {
        Assert.That(
            DrawPage(
                new PageReader(),
                1,
                @"\new Staff { d1 \break d1 } \new Staff { d1 d1 } \new Staff { d1 d1 } \new"
                    + @" Staff { d1 d1 }"),
            Is.EqualTo("4 lines, 0 from the margin"));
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
