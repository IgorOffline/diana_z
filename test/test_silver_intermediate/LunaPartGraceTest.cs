using NUnit.Framework;

namespace Diana.Test;

/// Small notes in a part with only skips, and trills that end at small notes
[TestFixture]
public class LunaPartGraceTest : LunaTranslatorTest
{
    [TestCase(@"c''4 << { d''2 } { s4. \grace { c''16 d'' } s8 } >> e''4",
        @"c''4 \afterGrace d''2 { c''16 d'' } e''4")]
    [TestCase(@"c''4 << { d''2 } { s4. \grace { c''16 d'' } } >> e''4",
        @"c''4 \afterGrace 3/4 d''2 { c''16 d'' } e''4")]
    [TestCase(@"c''4 << { d''4 e'' } { s4 \grace c''8 s4 } >> e''4",
        @"c''4 d'' \grace c''8 e''4 e''")]
    [TestCase(@"c''4 << { d''2\startTrillSpan } { s4. \grace { c''16 d''\stopTrillSpan } } >> e''4",
        @"c''4 \afterGrace 15/16 d''2\startTrillSpan { c''16 d''\stopTrillSpan } e''4")]
    public void SmallNotesInAPartWithSkips(string music, string same)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(@"c4 << { d2 } { s8 \grace c8 s4. } >>", "a note goes on here: only the small notes")]
    [TestCase(@"c4 << { d2 } { s4. \acciaccatura c8 s8 } >>",
        "a note goes on here: only the small notes")]
    [TestCase(@"c4 << { d2 } { s4. \grace c8 s16 \grace c8 s16 } >>",
        "a note goes on here: only the small notes")]
    [TestCase(@"c4 << { r2 } { s4. \grace c8 s8 } >>", @"a note or chord must be right after this")]
    [TestCase(@"c4 << { d2 } { s2 \grace c8 } >> e4", @"a note or chord must be right after this")]
    // Without a voice before them, these are two voices
    [TestCase(@"<< { d2 } { s4. \grace c8 s8 } >>", "nothing in this staff is before these << >>")]
    [TestCase(@"d2 \grace c8\stopTrillSpan e2", @"this \stopTrillSpan ends nothing")]
    [TestCase(@"d2 \grace c8\startTrillSpan e2\stopTrillSpan",
        @"a grace note cannot have a \startTrillSpan")]
    public void SmallNotesWithoutAPlace(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.Contain(": " + expected));
    }

    [Test]
    public void SmallNotesInASilentVoice()
    {
        Assert.That(TranslateMusic(@"<< { c'2 } \\ { s4 \grace d8 s4 } >>"), Does.Contain("D3"));
    }
}
