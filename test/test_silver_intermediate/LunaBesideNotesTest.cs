using NUnit.Framework;

namespace Diana.Test;

/// <summary>What is for the whole staff or score, beside a voice or in a row of dynamics</summary>
[TestFixture]
public class LunaBesideNotesTest : LunaTranslatorTest
{
    [TestCase(@"\new Voice << \clef bass { c2 d } >>", @"\new Voice { \clef bass c2 d }")]
    [TestCase(@"\new Voice << \clef bass \relative c { \key d \major c2 d } >>",
        @"\new Voice { \clef bass \key d \major c2 d }")]
    [TestCase(@"\new Voice << { c2 d } \key d \major \time 2/4 >>",
        @"\new Voice { \key d \major \time 2/4 c2 d }")]
    [TestCase(@"{ c2 << \clef bass { d2 } >> }", @"{ c2 \clef bass d2 }")]
    [TestCase(@"{ c2 << \tempo 4 = 60 { d2 } >> }", @"{ c2 \tempo 4 = 60 d2 }")]
    // Of two clefs at the same time the last one counts
    [TestCase(@"\new Voice << { \clef alto c2 d } \clef bass >>", @"\new Voice { \clef bass c2 d }")]
    [TestCase(@"\new Voice << \clef bass { \clef alto c2 d } >>", @"\new Voice { \clef alto c2 d }")]
    [TestCase(@"<< { c2 \clef alto d } { s2 \clef bass s2 } >>", @"{ c2 \clef bass d }")]
    [TestCase(@"<< { s2 \clef bass s2 } { c2 \clef alto d } >>", @"{ c2 \clef alto d }")]
    public void SettingsBesideNotes(string music, string same)
    {
        string[] both = TranslateTwo(@"\new Staff " + music, @"\new Staff " + same);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    // Right in the << >> of a staff it is the clef that the staff starts with
    [TestCase(@"<< { \clef alto c2 d } \clef bass >>", @"<< { c2 d } \clef bass >>")]
    [TestCase(@"<< \new Voice { \clef alto c2 d } \new Voice { e2 f } \clef bass >>",
        @"<< \new Voice { c2 d } \new Voice { e2 f } \clef bass >>")]
    public void ClefAfterTheVoices(string music, string same)
    {
        string[] both = TranslateTwo(@"\new Staff " + music, @"\new Staff " + same);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Clef::BASS"));
    }

    [TestCase(@"\time 3/4 s2.\p", @"s2.\p", @"\time 3/4 c2.")]
    [TestCase(@"\time 6/8 \partial 8 s8\p s2.", @"s8\p s2.", @"\time 6/8 \partial 8 c8 c2.")]
    public void TimeInARowOfDynamics(string row, string plain, string notes)
    {
        string bare = notes.Substring(notes.IndexOf('c'));
        string[] both = TranslateTwo(
            @"\new Staff { " + bare + @" } \new Dynamics { " + row + " }",
            @"\new Staff { " + notes + @" } \new Dynamics { " + plain + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(@"\new Staff { \time 2/4 c2 } \new Dynamics { \time 3/4 s2 }",
        @"1:56: \time 3/4 after \time 2/4 in another staff: all staves of a score share one")]
    [TestCase(@"\new Staff { c2 << \clef bass d2 e2 >> }",
        @"1:45: these << >> have notes already: write \\ between two voices")]
    public void Mistakes(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Does.StartWith(expected));
    }
}
