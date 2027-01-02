using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Words of one's own in place of hairpins, such as \set crescendoText = "molto"</summary>
[TestFixture]
public class LunaHairpinTextTest : LunaTranslatorTest
{
    private const string Louder = @"\set crescendoSpanner = #'text ";

    // Each \< and \> with its words; they are italic without commands of their own
    [TestCase(Louder + @"\set crescendoText = ""molto"" c'4\< d'\!", "molto.italic()")]
    [TestCase(
        Louder + @"\set crescendoText = \markup { \bold poco \upright a } c'4\< d'\!",
        "poco.bold().italic() a")]
    [TestCase(
        Louder + @"\set crescendoText = ""cres"" c'4\< d'\< \set crescendoText = ""cen"" e'\< f'\!",
        "cres.italic() | cres.italic() | cen.italic()")]
    [TestCase(
        @"\set decrescendoSpanner = #'text \set decrescendoText = ""calando"" c'4\> d'\< e'\!",
        "calando.italic() | <")]
    // A command with a word of its own ends them, and so does an \unset
    [TestCase(
        @"\set crescendoText = ""a"" \crescTextCresc c'4\< \set crescendoText = ""b"" d'\<"
            + @" \unset crescendoText e'\< f'\!",
        "Crescendo | b.italic() | Crescendo")]
    [TestCase(
        @"\dimTextDim \set decrescendoText = ""b"" c'4\> d'\dim e'\!", "b.italic() | Diminuendo")]
    // Without a word it is a wedge, whatever the words are
    [TestCase(@"\set crescendoText = ""a"" c'4\< d'\!", "<")]
    [TestCase(
        Louder + @"\set crescendoText = ""a"" c'4\< \set crescendoSpanner = #'hairpin d'\<"
            + Louder + @"e'\< \unset crescendoSpanner f'\< g'\!",
        "a.italic() | < | a.italic() | <")]
    [TestCase(
        @"\crescTextCresc \set Voice.crescendoText = ""a"" c'4\< \crescHairpin d'\< e'\!",
        "a.italic() | <")]
    // Also at small notes, while a note goes on, and where a repeat starts after them
    [TestCase(
        @"\crescTextCresc \set crescendoText = ""a"" \grace c'8\< d'4\! \after 8 \< e'4 f'\!",
        "a.italic() | a.italic()")]
    [TestCase(
        @"\set crescendoText = ""a"" \crescTextCresc \set crescendoText = ""b"" \repeat volta 2 {"
            + @" c'2\< d'\! }",
        "b.italic()")]
    public void WordsOfHairpins(string music, string expected)
    {
        string rust = TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { c'4 }")[0];
        string[] found = Regex
            .Matches(
                rust,
                @"hairpin_start\(|hairpin_word_start\(HairpinWord::(\w+)\)"
                    + @"(\.with_hairpin_text\(vec!\[(.*?)\]\))?")
            .Select(Words)
            .ToArray();
        Assert.That(string.Join(" | ", found), Is.EqualTo(expected), rust);
    }

    private static string Words(Match hairpin)
    {
        if (!hairpin.Groups[1].Success) return "<";
        if (!hairpin.Groups[2].Success) return hairpin.Groups[1].Value;
        string words = Regex.Replace(hairpin.Groups[3].Value, @"TextPart::new\(""(.*?)""\)", "$1");
        return words.Replace(", ", " ");
    }

    [TestCase(
        Louder + @"c'4\< d'\!",
        @"this needs the words that are written: write a \set crescendoText = ""..."" too, or only"
            + @" \crescTextCresc")]
    [TestCase(
        @"\crescTextCresc \set Staff.crescendoText = ""a"" c'4\< d'\!",
        @"the words of a \< or \> are only for one voice here: write this in each voice, without a"
            + @" name, as in \set crescendoText = ""molto""")]
    [TestCase(
        @"\set crescendoText = """" c'4",
        @"there are no words between these quotes, as in ""Allegro""")]
    public void Mistakes(string music, string expected)
    {
        string answer = TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { c'4 }")[0];
        Assert.That(answer, Does.EndWith(expected));
    }
}
