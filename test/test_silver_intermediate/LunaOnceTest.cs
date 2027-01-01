using NUnit.Framework;

namespace Diana.Test;

/// A \once before a \stemUp, a \slurDashed, a \shiftOn and so on
[TestFixture]
public class LunaOnceTest : LunaTranslatorTest
{
    [TestCase(
        @"\once \stemUp c4 d \once \override Stem.direction = #DOWN e f",
        "C3 Quarter stem (above), D3 Quarter, E3 Quarter stem (below), F3 Quarter")]
    [TestCase(
        @"\stemUp c4 \once \stemDown d \once \stemNeutral e f",
        "C3 Quarter stem (above), D3 Quarter stem (below), E3 Quarter, F3 Quarter stem (above)")]
    [TestCase(
        @"\once \stemUp \stemDown c4 d2.",
        "C3 Quarter stem (below), D3 Half. stem (below)",
        Description = "one that stays ends the \\once before it")]
    [TestCase(
        @"\once \stemUp \clef bass r4 c2.", "- Quarter in Bass, C3 Half.")]
    [TestCase(
        @"\once \slurUp c4 d( e) f", "C3 Quarter, D3 Quarter(, E3 Quarter), F3 Quarter")]
    [TestCase(
        @"\once \shiftOn c4 d \shiftOnn e \once \shiftOff f",
        "C3 Quarter shift 1, D3 Quarter, E3 Quarter shift 2, F3 Quarter shift 0")]
    [TestCase(
        @"<< { \once \stemDown c'4 d' } \\ { e \once \stemUp f } >> r2",
        "C4 Quarter stem (below) with {E3 Quarter, F3 Quarter stem (above)}, D4 Quarter, - Half")]
    public void SideOfOneNote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // How many signs have a side or a style of their own
    [TestCase(@"\once \slurUp c'4( d') e'( f')", "Sign::Slur, Side::Above", 1)]
    [TestCase(@"\once \slurDashed c'4( d') e'( f')", "CurveStyle::Dashed", 1)]
    [TestCase(@"\slurDashed \once \slurSolid c'4( d') e'( f')", "CurveStyle::Dashed", 1)]
    [TestCase(@"\once \phrasingSlurDown c'4\( d'\) e'\( f'\)", "Sign::Phrase, Side::Below", 1)]
    [TestCase(@"\once \tieUp c'4 ~ c' ~ c'2", "Sign::Tie, Side::Above", 1)]
    [TestCase(@"\once \tieDotted c'4 ~ c' ~ c'2", "CurveStyle::Dotted", 1)]
    [TestCase(@"\once \dynamicUp c'4\f d'\p e'2", "Sign::Dynamic, Side::Above", 1)]
    [TestCase(@"\once \dotsDown b'4. b'8 b'4. b'8", "Sign::Dots, Side::Below", 1)]
    [TestCase(
        @"\once \tupletDown \tuplet 3/2 { c'4 d' e' } \tuplet 3/2 { c' d' e' }",
        "Sign::Tuplet, Side::Below", 1)]
    public void SideOfOneSign(string music, string sign, int count)
    {
        string staff = @"\new Staff { " + music + " }";
        string rust = TranslateTwo(staff, staff)[0];
        Assert.That(rust.Split(sign).Length - 1, Is.EqualTo(count), rust);
    }

    [TestCase(
        @"\once \stemUp \grace d8 c4",
        @"1:11: write this \once \stemUp after the grace notes: before them it is only for the"
            + " first of these, which is not supported yet")]
    [TestCase(
        @"\once \voiceOne c4",
        @"1:11: a \once is only for a size, a color, a side, an \omit or a \hide, as in"
            + @" \once \tiny c4, \once \stemUp c4 or \once \omit Stem c4")]
    public void OnceThatIsRefused(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
