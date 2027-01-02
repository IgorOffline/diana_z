using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How syllables look, as in \override LyricText.font-size = #2</summary>
[TestFixture]
public class LunaSyllableSizeTest : LunaTranslatorTest
{
    private const string Size = @"\override LyricText.font-size = ";

    private const string Series = @"\override LyricText.font-series = ";

    private const string Shape = @"\override LyricText.font-shape = ";

    private const string Sung = @"\new Staff { c'4 d' e' } \addlyrics { ";

    // 1 is the usual size of lyrics
    [TestCase(Size + "#+1 a4 b c", "a, b, c")]
    [TestCase(Size + "#3 a4 b c", "a 2, b 2, c 2")]
    [TestCase(Size + @"#-1 a4 \revert LyricText.font-size b c", "a -2, b, c")]
    [TestCase(@"a4 \once \override Lyrics.LyricText.font-size = #2 b c", "a, b 1, c")]
    [TestCase(Size + @"#2 a4 \once " + Size + "#1 b c", "a 1, b, c 1")]
    [TestCase(Size + @"#2 ""a""4 \markup \italic b c", "a 1, b 1, c 1")]
    public void SizeInLyricMode(string lyrics, string expected)
    {
        Assert.That(
            Sizes(@"\new Staff { c'4 d' e' } \new Lyrics \lyricmode { " + lyrics),
            Is.EqualTo(expected));
    }

    [TestCase(Size + "#3 a b c", "a 2, b 2, c 2")]
    [TestCase(@"a \once " + Size + "#2 b c", "a, b 1, c")]
    public void SizeOfSungSyllables(string lyrics, string expected)
    {
        Assert.That(Sizes(Sung + lyrics), Is.EqualTo(expected));
    }

    private string Sizes(string score)
    {
        string rust = TranslateTwo(score + " }", @"\new Staff { c'4 }")[0];
        string[] found = Regex
            .Matches(
                rust,
                @"with_syllable\(0, ""(?<word>\w+)"""
                    + @"|TextPart::new\(""(?<word>\w+)""\)(\.italic\(\))?"
                    + @"(\.with_size\((?<size>-?\d+)\))?")
            .Select(part => (part.Groups["word"].Value + " " + part.Groups["size"].Value).Trim())
            .ToArray();
        return string.Join(", ", found);
    }

    // Other changes of how syllables look do not end each other
    [TestCase(Series + "#'bold a4 b c", "a bold, b bold, c bold")]
    [TestCase(Series + "#'bold a4 " + Series + "#'medium b c", "a bold, b, c")]
    [TestCase(Shape + @"#'italic a4 \once " + Shape + "#'upright b c", "a italic, b, c italic")]
    [TestCase(
        Series + "#'bold " + Size + @"#2 a4 \revert LyricText.font-size b \revert"
            + " LyricText.font-series c",
        "a bold 1, b bold, c")]
    [TestCase(Series + "#'bold " + Shape + "#'italic a4 b c",
        "a bold italic, b bold italic, c bold italic")]
    public void BoldAndItalicSyllables(string lyrics, string expected)
    {
        string rust = TranslateTwo(
            @"\new Staff { c'4 d' e' } \new Lyrics \lyricmode { " + lyrics + " }",
            @"\new Staff { c'4 }")[0];
        string[] found = Regex
            .Matches(
                rust,
                @"with_syllable\(0, ""(?<word>\w+)"""
                    + @"|TextPart::new\(""(?<word>\w+)""\)(?<looks>(\.\w+\(-?\d*\))*)")
            .Select(part => part.Groups["word"].Value
                + Regex.Replace(part.Groups["looks"].Value, @"\.(with_size)?|[()]+", " "))
            .Select(words => Regex.Replace(words, " +", " ").Trim())
            .ToArray();
        Assert.That(string.Join(", ", found), Is.EqualTo(expected));
    }

    [TestCase(Series + "#'light a", "the font-series of syllables is #'bold or #'medium")]
    [TestCase(Shape + "#2 a", "the font-shape of syllables is #'italic or #'upright")]
    public void OtherLooks(string lyrics, string expected)
    {
        Assert.That(
            TranslateTwo(Sung + lyrics + " }", @"\new Staff { c'4 }")[0],
            Does.Contain(expected));
    }

    [TestCase(Size + "#big a")]
    [TestCase(Size + "#1.5 a")]
    [TestCase(@"\override LyricText.font-size a")]
    public void SizeThatIsNoNumber(string lyrics)
    {
        Assert.That(
            TranslateTwo(Sung + lyrics + " }", @"\new Staff { c'4 }")[0],
            Does.EndWith(
                @"the size of syllables is a whole number, where 1 is as usual, as in \override"
                    + @" LyricText.font-size = #2, and \revert LyricText.font-size ends that"));
    }

    [Test]
    public void SizeThatIsTooLarge()
    {
        Assert.That(
            TranslateTwo(Sung + Size + "#20 a }", @"\new Staff { c'4 }")[0],
            Does.Contain("19 steps larger than usual"));
    }
}
