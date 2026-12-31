using NUnit.Framework;

/// <summary>Notes and keys named in other languages are drawn as those of the same pitch</summary>
[TestFixture]
public class LanguageDrawingTest : DrawingTest
{
    // The key has its sharps or flats, and a note outside of it its own sign
    [TestCase(@"\language ""deutsch"" \key h \major h4 b", "5 sharp, 1 flat")]
    [TestCase(@"\language ""english"" \key bf \major bf4 b", "2 flat, 1 natural")]
    [TestCase(@"\language ""italiano"" \key re \major fad4 fa", "2 sharp, 1 natural")]
    public void KeysInOtherLanguages(string notes, string expected)
    {
        Assert.That(Draw(new CountReader(expected), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
