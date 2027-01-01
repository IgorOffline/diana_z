using NUnit.Framework;

namespace Diana.Test;

/// Syllables that start or end at their note, and are not in the middle under it
[TestFixture]
public class LunaSyllablePlaceTest : LunaTranslatorTest
{
    private const string Place = "LyricText.self-alignment-X";

    private static string Lyrics(string words)
    {
        return @"\new Staff { c''4 d'' e'' f'' } \addlyrics { " + words.Replace("PLACE", Place)
            + " }";
    }

    [TestCase(@"\once \override PLACE = #LEFT a b", "-100 0")]
    [TestCase(@"\override PLACE = #RIGHT a b", "100 100")]
    [TestCase(@"\override PLACE = #-1 a \revert PLACE b", "-100 0")]
    [TestCase(@"\override Lyrics.PLACE = #RIGHT a \once \override PLACE = #CENTER b c",
        "100 0 100")]
    [TestCase(@"a -- \once \override PLACE = #LEFT b c", "0 -100 0")]
    [TestCase(@"\once \override PLACE = #LEFT \skip 1 a", "0")]
    public void Places(string words, string expected)
    {
        string staff = Lyrics(words);
        string rust = TranslateTwo(staff, staff)[0];
        string places = "";
        foreach (string part in rust.Split(".with_syllable(")[1..])
        {
            string[] at = part.Split(".with_syllable_at(");
            places += " " + (at.Length == 1 ? "0" : at[1].Split(')')[0]);
        }
        Assert.That(places.Trim(), Is.EqualTo(expected));
    }

    [Test]
    public void PlacesInTimedLyrics()
    {
        string[] both = TranslateTwo(
            Lyrics(@"\once \override PLACE = #LEFT a b c d"),
            @"\new Staff { c''4 d'' e'' f'' } \new Lyrics \lyricmode { \once \override " + Place
                + " = #LEFT a4 b c d }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain(".with_syllable_at(-100)"));
    }

    private const string WrongPlace =
        "a syllable starts at its note with #LEFT, ends there with #RIGHT, or has it in the middle"
        + @" with #CENTER, as in \once \override LyricText.self-alignment-X = #LEFT, and \revert"
        + " LyricText.self-alignment-X ends that";

    private const string BesideUnderscore =
        "a syllable must be right before and after this change of its place, not a _: write"
        + " \\skip 1 for the _";

    [TestCase(@"\override PLACE = #2 a", WrongPlace)]
    [TestCase(@"\override PLACE a", WrongPlace)]
    [TestCase(@"\once \revert PLACE a", WrongPlace)]
    [TestCase(@"a \once \override PLACE = #LEFT _ b", BesideUnderscore)]
    [TestCase(@"a _ \once \override PLACE = #LEFT b", BesideUnderscore)]
    public void PlaceThatIsNotRight(string words, string expected)
    {
        Assert.That(TranslateScore(Lyrics(words)), Does.EndWith(": " + expected));
    }
}
