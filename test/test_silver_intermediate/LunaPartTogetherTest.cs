using NUnit.Framework;

namespace Diana.Test;

/// Several parts in the << >> of a staff without a \new Voice, each of which is a voice
[TestFixture]
public class LunaPartTogetherTest : LunaTranslatorTest
{
    private const string Joins =
        "this starts with something for the voice that is there already, and not with a note, so it"
        + @" would go on in that voice: write a \new Voice here, as in \new Staff <<"
        + @" { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>";

    [TestCase(@"\new Staff << { c''1 } { e'1 } >>", InC + "C5 Whole with {E4 Whole}")]
    [TestCase(
        @"\new Staff << \relative c'' { c2 d } \relative c' { e1 } >>",
        InC + "C5 Half with {E4 Whole}, D5 Half")]
    [TestCase(
        @"\new Staff << { \key d \major s1 } { c''1 } { e'1 } >>",
        InC + "C5 Whole in D major with {E4 Whole}")]
    [TestCase(@"\new Staff { << { c''1 } { e'1 } >> }", InC + "C5 Whole with {E4 Whole}")]
    [TestCase(
        @"\new Staff << { s1 \key d \major s1 } << { c''1 c'' } \\ { e'1 e' } >> >>",
        InC + "C5 Whole with {E4 Whole, E4 Whole}, C5 Whole in D major")]
    [TestCase(
        @"\new Staff { << \stemDown { c''1 } \\ \stemUp { e'1 } >> }",
        InC + "C5 Whole stem (below) with {E4 Whole stem (above)}")]
    public void EachPartIsAVoice(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(expected));
    }

    // All of these look as in the only voice, and those with a \voiceOne do not
    [TestCase(@"{ c''2 d'' } { e'1 }", 3)]
    [TestCase(@"{ \voiceOne c''2 d'' } { e'1 }", 1)]
    [TestCase(@"{ c''2 d'' } { \key c \major \voiceTwo e'1 }", 2)]
    public void WithoutANumber(string parts, int alone)
    {
        string staff = @"\new Staff << " + parts + " >>";
        string rust = TranslateTwo(staff, staff)[0];
        Assert.That(rust.Split(".alone()").Length - 1, Is.EqualTo(alone), rust);
    }

    // The \key or skip before the notes makes an empty voice, which the next part goes on in
    [TestCase(@"{ \key c \major \time 4/4 } { c''1 } { \voiceTwo e'1 }")]
    [TestCase(@"\key c \major { c''1 } \relative c' { \voiceTwo e1 }")]
    [TestCase(@"{ s1 } { c''1 } { \stemDown e'1 }")]
    [TestCase(@"{ \key c \major } \new Voice { \voiceOne c''1 } { \voiceTwo e'1 }")]
    public void PartInAnEmptyVoice(string parts)
    {
        string rust = TranslateScore(@"\new Staff << " + parts + " >>");
        Assert.That(rust, Does.Contain("C5 Whole").And.Contain("with {E4 Whole"));
    }

    // Two parts go on in that voice, or it is not empty, or there is none
    [TestCase(@"{ \key c \major } { \voiceOne c''1 } { \voiceTwo e'1 }", "1:63: ")]
    [TestCase(@"{ \key c \major } { c''1 } { \voiceTwo e'1 } { \voiceThree g'1 }", "1:71: ")]
    [TestCase(@"{ c''1 } { \key c \major } { \voiceTwo e'1 }", "1:53: ")]
    [TestCase(@"{ \time 4/4 \key c \major } { c''1 } { \voiceTwo e'1 }", "1:63: ")]
    public void PartThatGoesOnInAVoice(string parts, string place)
    {
        Assert.That(TranslateScore(@"\new Staff << " + parts + " >>"), Is.EqualTo(place + Joins));
    }

    [TestCase(@"\new Staff << { c''1 } { \voiceTwo e'1 } >>", "1:35: " + Joins)]
    [TestCase(@"\new Staff << { c''1 } { \time 4/4 \stemUp e'1 } >>", "1:35: " + Joins)]
    [TestCase(@"\new Staff << { c''1 } { \afterGrace e'1 f'8 } >>", "1:35: " + Joins)]
    [TestCase(@"\new Staff << { c''1 } \context Voice { e'1 } >>", "1:35: " + Joins)]
    [TestCase(
        @"\new Staff << { a'1 } { b'1 } { c''1 } { d''1 } { e''1 } >>",
        "1:60: a staff can have only four voices at the same time")]
    public void PartThatIsNoVoice(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(expected));
    }

    [Test]
    public void NumberFromBeforeTheVoices()
    {
        string staff = @"\new Staff { \voiceTwo c'2 << { c''2 } \new Voice { \voiceOne e'2 } >> }";
        Assert.That(TranslateScore(staff), Does.EndWith("C4 Half voice (below),"
            + " C5 Half voice (below) shift 0 with {E4 Half voice (above) shift 0}"));
    }
}
