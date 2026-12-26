using NUnit.Framework;

/// <summary>Which page of the music a window shows after a key turns it, counted from 0</summary>
[TestFixture]
public class PageTurnTests : BatchedTests
{
    [Test]
    public void NextGoesToTheFollowingPage()
    {
        Assert.That(Turn("Next", page: 0, pageCount: 3), Is.EqualTo("1"));
    }

    [Test]
    public void NextStaysOnTheLastPage()
    {
        Assert.That(Turn("Next", page: 2, pageCount: 3), Is.EqualTo("2"));
    }

    [Test]
    public void PreviousGoesToThePageBefore()
    {
        Assert.That(Turn("Previous", page: 2, pageCount: 3), Is.EqualTo("1"));
    }

    [Test]
    public void PreviousStaysOnTheFirstPage()
    {
        Assert.That(Turn("Previous", page: 0, pageCount: 3), Is.EqualTo("0"));
    }

    [TestCase(2)]
    [TestCase(0)]
    public void FirstGoesToTheFirstPage(int page)
    {
        Assert.That(Turn("First", page, pageCount: 3), Is.EqualTo("0"));
    }

    [TestCase(0)]
    [TestCase(2)]
    public void LastGoesToTheLastPage(int page)
    {
        Assert.That(Turn("Last", page, pageCount: 3), Is.EqualTo("2"));
    }

    [TestCase("Next")]
    [TestCase("Previous")]
    [TestCase("Last")]
    public void OnlyPageIsNeverTurned(string turn)
    {
        Assert.That(Turn(turn, page: 0, pageCount: 1), Is.EqualTo("0"));
    }

    private string Turn(string turn, int page, int pageCount)
    {
        return Answer("PageTurn::" + turn + ".from(" + page + ", " + pageCount + ")");
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string source = "use diana_ui_spi::PageTurn;\nfn main() {\n";
        foreach (string question in questions)
        {
            source += "    println!(\"{}\", " + question + ");\n";
        }
        source += "}\n";
        string[] crates = { "body/diana_ui_spi" };
        return RustProgram.Run("page", crates, source);
    }
}
