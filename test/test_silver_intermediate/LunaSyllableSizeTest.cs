using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>The size of syllables, as in \override LyricText.font-size = #2</summary>
[TestFixture]
public class LunaSyllableSizeTest : LunaTranslatorTest
{
    private const string Size = @"\override LyricText.font-size = ";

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
