using NUnit.Framework;

/// <summary>\set doubleSlurs, which draws each slur over and under the notes</summary>
[TestFixture]
public class LunaDoubleSlurTest : LunaTranslatorTest
{
    private const string On = @"\set doubleSlurs = ##t ";

    private const string Off = @"\set doubleSlurs = ##f ";

    // It counts where a slur starts
    [TestCase(On + "c'4( d') c'2", "C4 Quarter( doubled, D4 Quarter), C4 Half")]
    [TestCase(On + "c'4( " + Off + "d') c'( d')",
        "C4 Quarter( doubled, D4 Quarter), C4 Quarter(, D4 Quarter)")]
    [TestCase("c'4( " + On + "d') c'2", "C4 Quarter(, D4 Quarter), C4 Half")]
    [TestCase(On + @"c'4( d') \unset doubleSlurs c'( d')",
        "C4 Quarter( doubled, D4 Quarter), C4 Quarter(, D4 Quarter)")]
    [TestCase(@"\once " + On + "c'4( d') c'( d')",
        "C4 Quarter( doubled, D4 Quarter), C4 Quarter(, D4 Quarter)")]
    [TestCase(@"\once " + On + "c'4 c'( d') c'",
        "C4 Quarter, C4 Quarter(, D4 Quarter), C4 Quarter")]
    [TestCase(On + @"\once " + Off + "c'4( d') c'( d')",
        "C4 Quarter(, D4 Quarter), C4 Quarter( doubled, D4 Quarter)")]
    // The voice goes before the staff
    [TestCase(@"\set Staff.doubleSlurs = ##t " + Off + "c'2( d')", "C4 Half(, D4 Half)")]
    [TestCase(@"\set Staff.doubleSlurs = ##t " + Off + @"\unset doubleSlurs c'2( d')",
        "C4 Half( doubled, D4 Half)")]
    // A phrasing slur has only one curve
    [TestCase(On + @"c'2\( d'\)", @"C4 Half\(, D4 Half\)")]
    public void SlursThatAreDoubled(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string Second = @" \new Voice { \voiceTwo c'2( d') } >> }";

    [TestCase(
        @"\new Staff \with { doubleSlurs = ##t } { c'2( d') }",
        @"\new Staff { \set Staff.doubleSlurs = ##t c'2( d') }")]
    [TestCase(
        @"\new Staff { \set Voice.doubleSlurs = ##t c'2( d') }",
        @"\new Staff { \set doubleSlurs = ##t c'2( d') }")]
    [TestCase(
        @"\new Staff { \set Staff.doubleSlurs = ##t << \new Voice { \voiceOne e''2( f'') }"
            + Second,
        @"\new Staff { << \new Voice { \voiceOne \set doubleSlurs = ##t e''2( f'') } \new Voice"
            + @" { \voiceTwo \set doubleSlurs = ##t c'2( d') } >> }")]
    // Another voice does not have what is only for the first one
    [TestCase(
        @"\new Staff { \set doubleSlurs = ##t << \new Voice { \voiceOne e''2( f'') }" + Second,
        @"\new Staff { << \new Voice { \voiceOne e''2( f'') }" + Second)]
    public void TwoWaysToWriteTheSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("slur_start"));
    }

    [TestCase(
        @"{ \set Score.doubleSlurs = ##t c'1 }",
        @"1:25: this is only supported for a voice or a staff: write \set doubleSlurs = ##t")]
    [TestCase(
        @"{ \once \set Staff.doubleSlurs = ##t c'1 }",
        @"1:25: a \once is only supported for a voice: write \once \set doubleSlurs = ##t")]
    [TestCase(
        @"<< \new Voice { \voiceOne c''1 } \new Voice { \voiceTwo"
            + @" \set Staff.doubleSlurs = ##t c'1 } >>",
        "1:79: this is for all voices of the staff: write it before they start, or"
            + @" \set doubleSlurs = ##t in each of them")]
    [TestCase(
        @"{ \once \set doubleSlurs = ##t \grace d'8 c'1 }",
        @"1:25: write this \once \set doubleSlurs = ##t after the grace notes: before them it is"
            + " only for the first of these, which is not supported yet")]
    [TestCase(
        @"\with { doubleSlurs = ""yes"" } { c'1 }",
        "1:31: doubleSlurs needs ##t or ##f, as in doubleSlurs = ##t")]
    public void SettingsThatAreNotSupported(string staff, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff " + staff), Is.EqualTo(expected));
    }
}
