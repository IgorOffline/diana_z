using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Diana.Test;

/// Voices inside one of the two voices of a staff, and staves with \voiceThree and \voiceFour
[TestFixture]
public class LunaInnerVoiceTest : LunaTranslatorTest
{
    // Alone on its side of the staff, a \voiceThree looks like a \voiceOne
    [TestCase("Three", "Four")]
    [TestCase("One", "Four")]
    [TestCase("Three", "Two")]
    public void HigherNumbers(string first, string second)
    {
        string higher = Voices(first, "c''4 d'' r2", second, "e'4 f' g'2");
        string usual = Voices("One", "c''4 d'' r2", "Two", "e'4 f' g'2");
        CheckSame(higher, usual);
    }

    // Each pair looks the same: the second one has all four voices next to each other
    [TestCase(@"c''2 << { d''4 } \\ { b'4 } >> f''4", "e'1",
        @"s2 d''4 s4 } \\ { s2 b'4 s4 } \\ { c''2 s4 f''4 } \\ { e'1")]
    [TestCase(@"<< { d''4 } \\ { b' } >> c''2.", "e'2 f'",
        @"d''4 s2 s4 } \\ { b'4 s2 s4 } \\ { s4 c''2. } \\ { e'2 f'")]
    // A slur goes over the voices inside
    [TestCase(@"c''2( << { d''4 } \\ { b' } >> f''4)", "e'1",
        @"s2 d''4 s4 } \\ { s2 b'4 s4 } \\ { c''2( s4 f''4) } \\ { e'1")]
    [TestCase(
        @"<< { d''4 } \\ { b' } >> c''4 << { e'' } \\ { a' } >> f''", "e'1",
        @"d''4 s4 e'' s } \\ { b'4 s a' s } \\ { s4 c'' s f'' } \\ { e'1")]
    [TestCase("c''1", @"e'2 << { a'4 } \\ { c' } >> r4",
        @"s2 a'4 s4 } \\ { s2 c'4 s4 } \\ { c''1 } \\ { e'2 s4 r4")]
    public void VoicesInside(string first, string second, string spread)
    {
        CheckSame(
            Voices("Three", first, "Four", second),
            @"\new Staff { << { " + spread + " } >> }");
    }

    // The other voice keeps its place where one of those inside has the same number
    [TestCase("One", @"c''4 << { d'' } \\ { b' } >>", "Two", "e'2",
        @"s4 d'' } \\ { s4 b' } \\ { c''4 s } \\ { \shiftOff e'2")]
    [TestCase("One", "f''4 e''", "Two", @"e'4 << { d'' } \\ { b' } >>",
        @"s4 d'' } \\ { s4 b' } \\ { f''4 \shiftOff e'' } \\ { e'4 s")]
    [TestCase("One", @"<< { d''4 } \\ { b' } >> c''", "Two", @"\shiftOn e'4 \shiftOff e'",
        @"d''4 s } \\ { b' s } \\ { s c'' } \\ { \shiftOn e'4 \shiftOff e'")]
    public void VoiceNextToThoseInside(
        string first, string one, string second, string two, string spread)
    {
        CheckSame(
            Voices(first, one, second, two), @"\new Staff { << { " + spread + " } >> }");
    }

    // Between \\ the first one inside the first one is that one itself, and goes on in it
    [Test]
    public void VoicesInsideWithoutNumbers()
    {
        CheckSame(
            @"\new Staff { << { c''2 << { d'' } \\ { a' } >> } \\ { e'2 s } >> }",
            @"\new Staff { << { s1 } \\ { s2 a' } \\ { c''2 \shiftOff d'' } \\ { e'2 s } >> }");
    }

    [Test]
    public void RepeatsAroundVoicesInside()
    {
        CheckSame(
            Voices("One", @"\repeat volta 2 { << { d''1 } \\ { b' } >> } c''", "Four", "e'1 f'"),
            @"\new Staff { \repeat volta 2 { << { d''1 } \\ { b' } \\ { s } \\ { e' } >> }"
                + @" << { s1 } \\ { s } \\ { c'' } \\ { f' } >> }");
    }

    [Test]
    public void LyricsOfTheVoicesAround()
    {
        string voices = @"\new Staff << \new Voice = ""a"" { \voiceOne c''4"
            + @" << { d'' } \\ { b' } >> f''2 } \new Voice = ""b"" { \voiceFour e'4 f' g'2 } >>";
        string rust = TranslateScore(
            voices + @" \new Lyrics \lyricsto ""a"" { la lo }"
                + @" \new Lyrics \lyricsto ""b"" { x y z }");
        Assert.That(rust, Does.Match("C5 Quarter[^,]*'la'").And.Match("F5 Half[^,]*'lo'"));
        Assert.That(rust, Does.Match("E4 Quarter[^,]*'x'").And.Match("G4 Half[^,]*'z'"));
    }

    [TestCase("One", @"c''4 << { d'' } \\ { b' } \\ { g'' } >>", "Four", "e'2",
        "1:54: only two voices can be inside another one, not 3")]
    [TestCase("One", @"c''4 << { d''( } \\ { b' } >> c''4)", "Four", "e'2.",
        "1:62: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase("One", @"<< { << { d''4 } \\ { b' } >> } \\ { g'4 } >>", "Four", "e'4",
        "1:54: voices inside voices that are inside another one are not supported")]
    [TestCase("One", @"<< { d''8 } \\ { b' } >> << { d''8 } \\ { b' } >>", "Four", "e'4",
        @"1:74: these voices come right after others: write them all in one << { } \\ { } >>")]
    [TestCase("Three", @"<< { d''4 } \\ { b' } >>", "Four", @"<< { g'4 } \\ { e' } >>",
        "1:102: the other voice has voices inside it here already")]
    [TestCase("One", @"<< { d''4 } \new Voice { \voiceTwo b' } >>", "Four", "e'4",
        @"1:49: inside one of several voices only << { } \\ { } >> can have more voices")]
    [TestCase("One", @"d''4 \voiceThree d''", "Two", "e'2",
        "1:54: the voices of a staff keep their order, so each has only one number: write a \\new"
            + @" Voice for this \voiceThree")]
    public void VoicesInsideThatCannotBe(
        string first, string one, string second, string two, string expected)
    {
        Assert.That(TranslateScore(Voices(first, one, second, two)), Is.EqualTo(expected));
    }

    [TestCase(@"\new Staff << \new Voice { \voiceThree d''4 } \new Voice { \voiceTwo b' }"
            + @" \new Voice { \voiceThree g' } >>",
        @"1:39: of three or four voices the first one has \voiceOne and the second one \voiceTwo")]
    [TestCase(@"\new Staff { << { c''4 << { d'' } \\ { b' } >> } \\ { s2 } \\ { s2 } >> }",
        "1:35: voices inside another one are only supported where the staff has two voices, not 3")]
    [TestCase(@"\new Staff { c''4 << { \voiceOne << { d'' } \\ { b' } >> } \new Voice { \voiceFour"
            + @" e' } >> \oneVoice c'' }",
        @"1:45: these voices can only be inside one of several \new Voice")]
    public void OtherVoicesThatCannotBe(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(expected));
    }

    private static string Voices(string first, string one, string second, string two)
    {
        return @"\new Staff << \new Voice { \voice" + first + " " + one
            + @" } \new Voice { \voice" + second + " " + two + " } >>";
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        // Where each voice ends is not the same: a beam does not go on into the silence after it
        for (int i = 0; i < both.Length; i++)
        {
            both[i] = Regex.Replace(both[i], @"\s*\.with_voice_end\(\)", "");
        }
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }
}
