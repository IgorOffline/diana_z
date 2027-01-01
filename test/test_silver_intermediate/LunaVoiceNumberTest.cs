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
    [TestCase(@"{ c''2 \voiceOne d'' }", @"{ \voiceTwo e'1 }", 1)]
    [TestCase(@"{ \voiceOne c''2 \oneVoice r }", @"{ \voiceTwo e'1 }", 1)]
    [TestCase(@"{ c''1 }", @"{ \voiceTwo e'1 }", 1)]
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

    // One for the other side turns the voice to it, up to the next one; a third or fourth voice
    // stands aside from the others
    [TestCase(@"{ \voiceTwo c''1 }", @"{ \voiceTwo e'1 }",
        "C5 Whole voice (below) shift 0 with {E4 Whole}")]
    [TestCase(@"{ \voiceOne c''2 \voiceTwo c''4 \voiceOne c''4 }", @"{ \voiceTwo e'1 }",
        "C5 Half with {E4 Whole}, C5 Quarter voice (below) shift 0, C5 Quarter")]
    [TestCase(@"{ \voiceOne c''2 \voiceFour c''4 \oneVoice c''4 }", @"{ \voiceTwo e'1 }",
        "C5 Half with {E4 Whole}, C5 Quarter voice (below) shift 1, C5 Quarter")]
    [TestCase(@"{ \voiceOne c''1 }", @"{ \voiceFour e'2 \voiceTwo e' }",
        "C5 Whole with {E4 Half, E4 Half}")]
    [TestCase(@"{ \voiceOne c''1 }", @"{ \voiceTwo e'2 \voiceOne \shiftOn e' }",
        "C5 Whole with {E4 Half, E4 Half voice (above) shift 1}")]
    public void NumberOfAnotherVoice(string one, string other, string expected)
    {
        Assert.That(TranslateScore(Staff(one, other)), Does.EndWith(expected));
    }

    // Between \\ each voice has the number of its place from its start
    [TestCase(@"<< { c''2 \voiceTwo c'' } \\ { e'2 \oneVoice e' } >>",
        "C5 Half with {E4 Half, E4 Half}, C5 Half voice (below) shift 0")]
    [TestCase(@"<< { \voiceOne c''1 } \\ { \voiceTwo e'1 } >>", "C5 Whole with {E4 Whole}")]
    [TestCase(@"c'2 << { \oneVoice c''4 \voiceOne c'' } \\ { s4 e' } >>",
        "C4 Half, C5 Quarter with {s Quarter, E4 Quarter}, C5 Quarter")]
    public void NumberBetweenVoices(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Does.EndWith(expected));
    }

    // After a \oneVoice a voice looks as if it were the only one
    [TestCase(@"<< { c''2 \voiceTwo c'' } \\ { e'2 e' } >>", 0)]
    [TestCase(@"<< { c''2 \voiceTwo c'' } \\ { e'2 \oneVoice e' } >>", 1)]
    [TestCase(@"<< { \oneVoice c''4 c'' \voiceOne c''2 } \\ { e'1 } >>", 2)]
    public void OneVoiceBetweenVoices(string music, int alone)
    {
        string staff = @"\new Staff { " + music + " }";
        string rust = TranslateTwo(staff, staff)[0];
        Assert.That(rust.Split(".alone()").Length - 1, Is.EqualTo(alone), rust);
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
