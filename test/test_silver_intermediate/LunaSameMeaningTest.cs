using NUnit.Framework;

/// <summary>Two ways to write the same music</summary>
[TestFixture]
public class LunaSameMeaningTest : LunaTranslatorTest
{
    // A \once or an \undo needs no space after it
    [TestCase(@"\once\tiny c'4 d'", @"\once \tiny c'4 d'")]
    [TestCase(@"\once\omit Stem c'4 d'", @"\once \omit Stem c'4 d'")]
    [TestCase(@"\omit Stem c'4 \undo\omit Stem d'", @"\omit Stem c'4 \undo \omit Stem d'")]
    [TestCase(
        @"\once\override NoteHead.color = ""red"" c'4 d'",
        @"\once \override NoteHead.color = ""red"" c'4 d'")]
    [TestCase(
        @"\once\set fingeringOrientations = #'(left) <c' e'-1>4 d'",
        @"\once \set fingeringOrientations = #'(left) <c' e'-1>4 d'")]
    [TestCase(
        @"c'1 \once\hide Staff.Clef \clef bass d",
        @"c'1 \once \hide Staff.Clef \clef bass d")]
    public void SpacesAfterOnce(string one, string other)
    {
        CheckSame(@"\new Staff { " + one + " }", @"\new Staff { " + other + " }");
    }

    // An \unfoldRepeats may be around all music of a staff or a voice
    [TestCase(@"\new Staff \unfoldRepeats { \repeat volta 2 { c'2 } d'1 }")]
    [TestCase(@"\new Staff \unfoldRepeats \relative c' { \repeat volta 2 { c2 } d1 }")]
    [TestCase(@"\new Staff \relative c' \unfoldRepeats { \repeat volta 2 { c2 } d1 }")]
    [TestCase(@"\new Staff \new Voice \unfoldRepeats { \repeat volta 2 { c'2 } d'1 }")]
    public void UnfoldedRepeats(string staff)
    {
        CheckSame(staff, @"\new Staff { c'2 c' d'1 }");
    }

    // The \repeatTie is for the music with its repeat signs, but is not an error here
    [TestCase(@"c'2 ~ } \alternative { { c'2 } { c'2\repeatTie } }")]
    [TestCase(@"<c' e'>2 ~ } \alternative { { <c' e'>2 } { <c'\repeatTie e'>2 } }")]
    public void RepeatTiesInUnfoldedRepeats(string rest)
    {
        string translated = TranslateFile(
            @"score s << \new Staff \unfoldRepeats { \repeat volta 2 { " + rest + " } >>");
        Assert.That(translated, Does.Contain("Duration::"));
    }

    void CheckSame(string one, string other)
    {
        string[] scores = TranslateTwo(one, other);
        Assert.That(scores[1], Does.Contain("Duration::"));
        Assert.That(scores[0], Is.EqualTo(scores[1]));
    }
}
