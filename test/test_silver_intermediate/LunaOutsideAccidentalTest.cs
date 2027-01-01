using NUnit.Framework;

/// <summary>\set suggestAccidentals, which has accidentals over the staff</summary>
[TestFixture]
public class LunaOutsideAccidentalTest : LunaTranslatorTest
{
    private const string On = @"\set suggestAccidentals = ##t ";

    private const string Off = @"\set suggestAccidentals = ##f ";

    private const string Outside = "C4 Quarter accidentals outside";

    [TestCase(On + "c'4 r " + Off + "c'2", Outside + ", - Quarter, C4 Half")]
    [TestCase(On + @"c'4 \unset suggestAccidentals c' c'2",
        Outside + ", C4 Quarter, C4 Half")]
    [TestCase(@"\once " + On + "c'4 c' c'2", Outside + ", C4 Quarter, C4 Half")]
    [TestCase(@"\set Staff.suggestAccidentals = ##t c'4 " + Off + "c' c'2",
        Outside + ", C4 Quarter, C4 Half")]
    [TestCase(@"\set Voice.suggestAccidentals = ##t \set doubleSlurs = ##t c'4( c') c'2",
        "C4 Quarter( doubled accidentals outside, C4 Quarter) accidentals outside,"
            + " C4 Half accidentals outside")]
    public void AccidentalsThatAreOutside(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff \with { suggestAccidentals = ##t } { cis'1 }",
        @"\new Staff { \set Staff.suggestAccidentals = ##t cis'1 }")]
    [TestCase(
        @"\new Staff { \set Staff.suggestAccidentals = ##t << { gis'1 } \\ { cis' } >> }",
        @"\new Staff { << { \set suggestAccidentals = ##t gis'1 }"
            + @" \\ { \set suggestAccidentals = ##t cis' } >> }")]
    public void TwoWaysToWriteTheSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("with_accidentals_outside"));
    }

    [TestCase(
        @"\set Score.suggestAccidentals = ##t c'1",
        @"1:11: this is only supported for a voice or a staff: write \set suggestAccidentals ="
            + " ##t")]
    [TestCase(
        @"\once \set suggestAccidentals = ##t \grace d'8 c'1",
        @"1:11: write this \once \set suggestAccidentals = ##t after the grace notes: before them"
            + " it is only for the first of these, which is not supported yet")]
    public void SwitchesThatAreNotSupported(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
