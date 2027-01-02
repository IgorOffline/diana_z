using NUnit.Framework;

namespace Diana.Test;

/// <summary>What is set for a voice beside its notes, as in << \autoBeamOff { c'8 d' } >></summary>
[TestFixture]
public class LunaPartSettingTest : LunaTranslatorTest
{
    [TestCase(
        @"\new Voice { \voiceOne << \autoBeamOff \dynamicUp { \key f \major } { c''8\p d'' } >> }",
        @"\new Voice { \voiceOne \autoBeamOff \dynamicUp \key f \major c''8\p d'' }")]
    [TestCase(@"c''4 << \stemUp { d''8 e'' } >> f''4", @"c''4 \stemUp d''8 e'' f''4")]
    [TestCase(@"c''4 << \stemUp e'' >> f''4", @"c''4 \stemUp e'' f''4")]
    [TestCase(@"c''4 << { \tieDown s4 } { \stemUp d''8 e'' } >>",
        @"c''4 \tieDown \stemUp d''8 e''")]
    // The later one counts, also when it is after the notes
    [TestCase(@"c''4 << \stemUp \stemDown { d'8 e' } >>", @"c''4 \stemDown d'8 e'")]
    [TestCase(@"c''4 << \stemUp { \stemDown d'8 e' } >>", @"c''4 \stemDown d'8 e'")]
    [TestCase(@"c''4 << { \stemDown d'8 e' } \stemUp >>", @"c''4 \stemUp d'8 e'")]
    [TestCase(@"c''4 << \stemUp \tieDown >> d''4", @"c''4 \stemUp \tieDown d''")]
    [TestCase(@"c''4 << \stemUp { s4 } >> d''4", @"c''4 \stemUp s d''")]
    public void SettingsOfAVoice(string music, string same)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    // Without a voice before them they are in another one, so they would do nothing
    [TestCase(@"\new Staff << { c'4 } \stemUp >>", @"this \stemUp would have a voice of its own")]
    [TestCase(@"\new Staff { << \stemUp { c'4 } >> }", @"this \stemUp would have a voice of its own")]
    [TestCase(@"\new Staff { c'4 << \stemUp { \grace d'8 c'4 } >> }",
        @"these << >> start with small notes, which come before this \stemUp")]
    [TestCase(@"\new Staff { c'4 << { s8 \stemUp s8 } { c'4 } >> }",
        @"\stemUp is not for a part with only skips")]
    public void SettingsWithoutAPlace(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Does.Contain(": " + expected));
    }
}
