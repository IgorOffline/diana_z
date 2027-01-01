using NUnit.Framework;

namespace Diana.Test;

/// The voices of a staff can be written in any order, and each can have a \partial at its start
[TestFixture]
public class LunaVoiceOrderTest : LunaTranslatorTest
{
    [TestCase(
        @"\new Staff << \new Voice { \voiceTwo c'4 d' } \new Voice { \voiceOne e''4 f'' } >>",
        @"\new Staff << \new Voice { \voiceOne e''4 f'' } \new Voice { \voiceTwo c'4 d' } >>")]
    [TestCase(
        @"\new Staff { g'4 << \new Voice { \voiceTwo c'4 } \new Voice { \voiceOne e''4 } >> }",
        @"\new Staff { g'4 << \new Voice { \voiceOne e''4 } \new Voice { \voiceTwo c'4 } >> }")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceThree c''4 } \new Voice { \voiceTwo e'4 }"
            + @" \new Voice { \voiceOne g''4 } >>",
        @"\new Staff << \new Voice { \voiceOne g''4 } \new Voice { \voiceTwo e'4 }"
            + @" \new Voice { \voiceThree c''4 } >>")]
    [TestCase(
        @"\new Staff << \new Voice { \partial 4 \voiceOne c''4 d''1 }"
            + @" \new Voice { \partial 4 \voiceTwo e'4 f'1 } >>",
        @"\new Staff { \partial 4 << \new Voice { \voiceOne c''4 d''1 }"
            + @" \new Voice { \voiceTwo e'4 f'1 } >> }")]
    [TestCase(
        @"\new Staff { c'1 << { c''4 d''1 } \\ { \partial 4 e'4 f'1 } >> }",
        @"\new Staff { c'1 \partial 4 << { c''4 d''1 } \\ { e'4 f'1 } >> }")]
    public void VoicesInAnyOrder(string staff, string same)
    {
        string[] both = TranslateTwo(staff, same);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    // The accidental of the voice that is written first counts after these, so the order matters
    [Test]
    public void DifferentAccidentalsAtTheSameTime()
    {
        string staff = @"\new Staff << \new Voice { \voiceTwo c'4 } \new Voice { \voiceOne cis'4 } >>";
        Assert.That(TranslateScore(staff), Does.EndWith(
            "this voice and one before it have the same note with different accidentals at the same"
                + @" time, like c and cis: write the voices in order here, with the \voiceOne first"));
    }

    // A named voice can have lyrics, which go by where it is written, so both keep their places
    [Test]
    public void NamedVoiceInAnotherOrder()
    {
        string staff = @"\new Staff << \new Voice = ""a"" { \voiceTwo c'4 }"
            + @" \new Voice { \voiceOne e''4 } >>";
        Assert.That(TranslateScore(staff), Does.EndWith(
            "C4 Quarter voice (below) shift 0 with {E5 Quarter voice (above) shift 0}"));
    }
}
