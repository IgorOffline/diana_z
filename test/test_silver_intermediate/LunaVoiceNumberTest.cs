using NUnit.Framework;

namespace Diana.Test;

/// Where in one of several voices its \voiceOne, \voiceTwo and so on can be
[TestFixture]
public class LunaVoiceNumberTest : LunaTranslatorTest
{
    private const string Alone = ".alone()";

    // How many notes, rests and silences look as in the only voice of a staff
    [TestCase(@"{ c''2 \voiceOne d'' }", @"{ s2 \voiceTwo e' }", 2)]
    [TestCase(@"{ s2 \voiceOne d'' }", @"{ g'4 a' \voiceTwo e'2 }", 3)]
    [TestCase(@"{ c''2 \voiceOne d'' }", @"{ \voiceTwo r2 e' }", 1)]
    [TestCase(@"{ R1 \voiceOne d''1 }", @"{ s1 \voiceTwo e' }", 2)]
    [TestCase(@"{ R1*2 \voiceOne d''1 }", @"{ s1*2 \voiceTwo e'1 }", 4)]
    [TestCase(@"{ \voiceOne c''2 \oneVoice d'' }", @"{ \voiceTwo e'2 s }", 1)]
    [TestCase(@"{ \voiceOne c''2 \oneVoice d'' \voiceOne c'' }", @"{ \voiceTwo e'2 s e' }", 1)]
    [TestCase(@"{ \voiceOne c''2 \voiceOne d'' }", @"{ \voiceTwo e'2 f' }", 0)]
    [TestCase(@"{ c''2 d'' }", @"{ s2 s }", 4)]
    public void NumberAfterTheStart(string one, string other, int alone)
    {
        string rust = Translate(one, other);
        Assert.That(rust.Split(Alone).Length - 1, Is.EqualTo(alone), rust);
    }

    // The \voiceOne ends the \stemUp, and a slur goes on over it
    [TestCase(@"{ \stemUp c''2 \voiceOne d'' }", @"{ s2 \voiceTwo e' }", 1)]
    [TestCase(@"{ c''2( \voiceOne d'') }", @"{ s2 \voiceTwo e' }", 0)]
    public void SidesBeforeTheNumber(string one, string other, int sides)
    {
        string rust = Translate(one, other);
        Assert.That(rust.Split("Sign::Stem").Length - 1, Is.EqualTo(sides), rust);
    }

    [TestCase(@"{ c''2 \voiceOne d'' }", @"{ \voiceTwo e'1 }",
        @"1:39: another voice has something here too, so this one needs its \voiceOne before this")]
    [TestCase(@"{ c''2 \voiceOne d'' }", @"{ s4 e' \voiceTwo e'2 }",
        @"1:39: another voice has something here too, so this one needs its \voiceOne before this")]
    [TestCase(@"{ \voiceOne c''2 \oneVoice r }", @"{ \voiceTwo e'1 }",
        @"1:64: another voice has something here too, so this one needs its \voiceOne before this")]
    [TestCase(@"{ c''1 }", @"{ \voiceTwo e'1 }",
        @"1:26: this is voice 1 of its staff: start it with \voiceOne, as in \new Voice {"
            + @" \voiceOne c'4 }")]
    [TestCase(@"{ \voiceTwo c''1 }", @"{ \voiceTwo e'1 }",
        @"1:26: this is voice 1 of its staff: start it with \voiceOne, as in \new Voice {"
            + @" \voiceOne c'4 }")]
    public void NumberThatIsMissing(string one, string other, string expected)
    {
        Assert.That(TranslateScore(Staff(one, other)), Is.EqualTo(expected));
    }

    private string Translate(string one, string other)
    {
        string staff = Staff(one, other);
        return TranslateTwo(staff, staff)[0];
    }

    private static string Staff(string one, string other)
    {
        return @"\new Staff << \new Voice " + one + @" \new Voice " + other + " >>";
    }
}
