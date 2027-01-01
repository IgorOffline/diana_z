using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Diana.Test;

/// A voice that ends before the others is silent from there on
[TestFixture]
public class LunaShorterVoiceTest : LunaTranslatorTest
{
    // Each pair looks the same: the second one has an s for the silence
    [TestCase(@"<< { c''2 } \\ { e'4 } >> c''1", @"<< { c''2 } \\ { e'4 s } >> c''1")]
    [TestCase(@"<< { c''4 } \\ { e'2 } >> c''1", @"<< { c''4 s } \\ { e'2 } >> c''1")]
    [TestCase(@"<< { c''2 } \\ { e'4 } \\ { g'8 } >>",
        @"<< { c''2 } \\ { e'4 s } \\ { g'8 s4 s8 } >>")]
    [TestCase(@"<< { c''4 } \\ { \tuplet 3/2 { e'8 f' g' } a'4 } >>",
        @"<< { c''4 s } \\ { \tuplet 3/2 { e'8 f' g' } a'4 } >>")]
    // The \clef comes where its voice ends
    [TestCase(@"<< { c''2 \clef bass } \\ { e'2 g } >>",
        @"<< { c''2 \clef bass s } \\ { e'2 g } >>")]
    [TestCase(@"\tuplet 3/2 { << { c''4 d'' e'' } \\ { e'4 f' } >> }",
        @"\tuplet 3/2 { << { c''4 d'' e'' } \\ { e'4 f' s } >> }")]
    // A side without notes, or without anything
    [TestCase(@"<< { c''2 } \\ { } >>", @"<< { c''2 } \\ { s } >>")]
    [TestCase(@"<< { c''2 } \\ >>", @"<< { c''2 } \\ { s } >>")]
    [TestCase(@"<< \\ { e'2 } >>", @"<< { s2 } \\ { e' } >>")]
    [TestCase(@"g'4 << { \voiceOne c''4 } \new Voice { \voiceTwo e'2 } >> \oneVoice g'4",
        @"g'4 << { \voiceOne c''4 s } \new Voice { \voiceTwo e'2 } >> \oneVoice g'4")]
    [TestCase(@"\repeat volta 2 { << { c''1 d'' } \\ { e'2 } >> }",
        @"\repeat volta 2 { << { c''1 d'' } \\ { e'2 s1 s2 } >> }")]
    public void ShorterVoices(string music, string same)
    {
        CheckSame(@"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
    }

    [TestCase(@"\new Staff << { c''2 } \\ >>", @"\new Staff << { c''2 } \\ { s } >>")]
    [TestCase(@"\new Staff << { c''2 } \\ { e'4 } >>",
        @"\new Staff { << { c''2 } \\ { e'4 s } >> }")]
    [TestCase(@"\new Staff << \key d \major { c''4 } \\ { e'2 } >>",
        @"\new Staff << \key d \major { c''4 s } \\ { e'2 } >>")]
    // What is set for the whole staff may be beside its voices
    [TestCase(@"\new Staff << { \set Staff.autoBeaming = ##f s2 } { c''8 d'' e'' f'' } >>",
        @"\new Staff { \set Staff.autoBeaming = ##f c''8 d'' e'' f'' }")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c''2 } \new Voice { \voiceTwo e'4 } >>",
        @"\new Staff << \new Voice { \voiceOne c''2 } \new Voice { \voiceTwo e'4 s } >>")]
    public void ShorterVoicesOfAStaff(string staff, string same)
    {
        CheckSame(staff, same);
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

    [TestCase(@"<< { } \\ { } >> c4",
        "1:11: nothing is played in these voices: write s1, for example")]
    [TestCase(@"<< \\ >> c4", "1:11: nothing is played in these voices: write s1, for example")]
    [TestCase(@"<< { c4 } \\ \\ \\ \\ { e4 } >>",
        @"1:11: a staff can have two, three or four voices here, like << { c'4 } \\ { e4 } >>,"
            + " no more and no fewer")]
    [TestCase(@"<< { c2 } \\ { e4~ } >>",
        "1:28: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase(@"<< { c2 } \\ { e4( } >>",
        "1:28: this slur never ends: a later note needs a ), like d4( e)")]
    public void VoicesThatCannotBe(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
