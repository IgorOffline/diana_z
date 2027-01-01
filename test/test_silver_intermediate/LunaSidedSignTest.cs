using NUnit.Framework;

namespace Diana.Test;

/// A ^, _ or - before a sign: with a space after it, before a tie or a beam, or where it does
/// nothing
[TestFixture]
public class LunaSidedSignTest : LunaTranslatorTest
{
    [TestCase("c''4^ 1 d''_ 2 e''- 3", "c''4^1 d''_2 e''-3")]
    [TestCase("c''4 - . d''^ > e''_ ^ f''- -", "c''4-. d''^> e''_^ f''--")]
    [TestCase("c''4- _ d''- !", "c''4-_ d''-!")]
    [TestCase("<c''- 1 e''^ 3>4", "<c''-1 e''^3>4")]
    // What ends something has no side
    [TestCase(@"c''8[( d'')] e''\( f''\)", @"c''8-[-( d''^)_] e''\( f''_\)")]
    [TestCase(@"c''4\< d''\! e''\> f''\!", @"c''4\< d''_\! e''\> f''^\!")]
    [TestCase(@"c''4\=1( d''\=1)\startTrillSpan e''\stopTrillSpan",
        @"c''4\=1( d''^\=1)\startTrillSpan e''_\stopTrillSpan")]
    [TestCase(@"c''4~ c''\glissando d''\arpeggio", @"c''4-~ c''-\glissando d''-\arpeggio")]
    // A side of a tie or a beam is stronger than one for all notes
    [TestCase("c''4^~ c''", @"\tieUp c''4~ \tieNeutral c''")]
    [TestCase(@"\tieDown c''4^~ \tieNeutral c''", @"\tieUp c''4~ \tieNeutral c''")]
    [TestCase("<c''^~ e''^~>4 <c'' e''>", "\\tieUp <c''~ e''~>4 \\tieNeutral <c'' e''>")]
    [TestCase("c''8^[ d''] e''", @"\stemUp c''8[ d''] \stemNeutral e''")]
    [TestCase(@"\stemDown c''8^[ d''] e''", @"\stemUp c''8[ d''] \stemDown e''")]
    [TestCase(@"\tempo 4 = 72 - 80 c''4", @"\tempo 4 = 72-80 c''4")]
    public void SignsWithASide(string music, string same)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase("<c''^~ e''_~>4 <c'' e''>", "the ties of a chord are on one side")]
    [TestCase("<c''^~ e''~>4 <c'' e''>", "the ties of a chord are on one side")]
    // In this one the - - is a sign already, and the 4 another note
    [TestCase("c''4- -4", "a - must be right in front of words or a sign")]
    [TestCase(@"\grace { c''16^[ d''] } c''4", "a grace note cannot have a ^[")]
    [TestCase(@"c''4_\sustainOn", "a _ must be right in front of words or a sign")]
    [TestCase(@"\retrograde { c''4^~ c'' }", "a ^~ cannot be turned around")]
    [TestCase(@"\retrograde { c''8_[ d''] }", "a _[ cannot be turned around")]
    public void SignsWithoutThatSide(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.Contain(": " + expected));
    }
}
