using NUnit.Framework;

namespace Diana.Test;

/// Music without a \new Staff in a score, and an \addlyrics inside a staff
[TestFixture]
public class LunaBarePartTest : LunaTranslatorTest
{
    private const string NeedsStaff =
        @"write the \new Staff that this is in, as in << \new Staff { \time 3/4 c''2. } \new Staff"
        + " { e'2. } >>: without it, its staff would not always be where it is written";

    [TestCase(@"{ c'1 }", InC + "C4 Whole")]
    [TestCase(@"\relative c' { c1 } \new Staff { e'1 }", InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(@"\new Staff { c'1 } { \time 4/4 e'1 }", InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(
        @"{ \time 4/4 c'1 } \addlyrics { la } \new Staff { e'1 }",
        InC + "C4 Whole sings 'la'\n" + InC + "E4 Whole")]
    [TestCase(@"{ c'1 } { e'1 }", InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(
        @"\new PianoStaff << { c'1 } { c1 } >>",
        InC + "C4 Whole\n" + InC + "C3 Whole\npiano from 0 to 1")]
    public void PartWithoutAStaff(string parts, string expected)
    {
        Assert.That(TranslateScore(parts), Is.EqualTo(expected));
    }

    // The second { } is for the \partCombine, and is no part of the score
    [Test]
    public void PartsOfAPartCombine()
    {
        Assert.That(
            TranslateScore(@"\new Staff \partCombine { c''1 } { a'1 } { e'1 }"),
            Is.EqualTo(InC + "<A4 C5> Whole\n" + InC + "E4 Whole"));
    }

    // In each of these its staff would be somewhere else, or there would be two of them
    [TestCase(@"{ \time 4/4 c'1 } \new Staff { e'1 }")]
    [TestCase(@"{ << { c'1 } { e'1 } >> } \new Staff { e'1 }")]
    public void PartThatNeedsAStaff(string parts)
    {
        Assert.That(TranslateScore(parts), Is.EqualTo("1:12: " + NeedsStaff));
    }

    [TestCase(
        @"{ c''2 d'' } \addlyrics { la li } { e'1 }",
        "C5 Half sings 'la' with {E4 Whole}, D5 Half sings 'li'")]
    [TestCase(
        @"{ e'1 } { c''2 d'' } \addlyrics { la li }",
        "E4 Whole with {C5 Half sings 'la', D5 Half sings 'li'}")]
    [TestCase(
        @"\new Voice = ""top"" { c''2 d'' } \addlyrics { la li }",
        "C5 Half sings 'la', D5 Half sings 'li'")]
    [TestCase(@"\new Voice { c''1 } \addlyrics { la } \addlyrics { lo }",
        "C5 Whole sings 'la' sings 2 'lo'")]
    public void LyricsInAStaff(string parts, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff << " + parts + " >>"), Is.EqualTo(InC + expected));
    }

    // The words are for the voice of the outer braces, which has no notes
    [Test]
    public void LyricsOfNoVoice()
    {
        Assert.That(
            TranslateScore(@"\new Staff << { \new Voice { c''1 } } \addlyrics { la } >>"),
            Does.Contain(@"\addlyrics comes right after the } of a staff"));
    }
}
