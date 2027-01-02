using NUnit.Framework;

/// <summary>What stands beside or in a staff, but is not for that staff alone</summary>
[TestFixture]
public class LunaScoreTimeTest : LunaTranslatorTest
{
    // A part with only a \time or \partial is for all staves
    [TestCase(
        @"{ \time 3/4 \partial 4 } \new Staff { c'4 d'2. } \new Staff { e'4 f'2. }",
        @"\new Staff { \time 3/4 \partial 4 c'4 d'2. } \new Staff { e'4 f'2. }")]
    [TestCase(
        @"{ \partial 8*3 } \new ChoirStaff << \new Staff = ""a"" << \clef bass { c4. d1 } >> >>",
        @"\new ChoirStaff << \new Staff = ""a"" << \partial 8*3 \clef bass { c4. d1 } >> >>")]
    [TestCase(
        @"{ \time 3/4 } \new Staff \with { instrumentName = ""A"" } { c'2. }",
        @"\new Staff \with { instrumentName = ""A"" } { \time 3/4 c'2. }")]
    public void TimesWithoutAStaff(string score, string expected)
    {
        CheckSame(score, expected);
    }

    // A \key would be for a staff of its own
    [TestCase(@"{ \key d \major } \new Staff { c'1 }")]
    [TestCase(@"{ } \new Staff { c'1 }")]
    public void OtherPartsWithoutAStaff(string score)
    {
        Assert.That(TranslateScore(score), Does.Not.Contain("Event::"));
    }

    // A row of dynamics that is over the staff around it
    [TestCase(
        @"\new Staff = ""a"" << \new Dynamics \with { alignAboveContext = ""a"" } { s1\p } { c'1 } >>",
        @"\new Dynamics { s1\p } \new Staff = ""a"" << { c'1 } >>")]
    [TestCase(
        @"\new Staff = ""a"" << { c'1 } \new Dynamics = ""d"" \with { alignAboveContext = #""a"" }"
            + @" { { s1\p } } >> \new Staff { e'1 }",
        @"\new Dynamics = ""d"" { { s1\p } } \new Staff = ""a"" << { c'1 } >> \new Staff { e'1 }")]
    public void DynamicsOverTheStaffAround(string score, string expected)
    {
        CheckSame(score, expected);
    }

    [TestCase(@"\new Dynamics \with { alignAboveContext = ""b"" } { s1\p }")]
    [TestCase(@"\new Dynamics { s1\p }")]
    public void OtherDynamicsInAStaff(string row)
    {
        string score = @"\new Staff = ""a"" << " + row + " { c'1 } >>";
        Assert.That(TranslateScore(score), Does.Not.Contain("Event::"));
    }

    // Between the voices of a staff, a setting of the staff is for all of them
    [Test]
    public void BeamsOfAllVoices()
    {
        CheckSame(
            @"\new Staff << \clef bass \set Staff.autoBeaming = ##f \new Voice { \voiceOne c8 d c2. }"
                + @" \new Voice { \voiceTwo e,8 f, e,2. } >>",
            @"\new Staff << \clef bass \new Voice { \autoBeamOff \voiceOne c8 d c2. }"
                + @" \new Voice { \autoBeamOff \voiceTwo e,8 f, e,2. } >>");
    }

    [Test]
    public void VoiceNamedTwiceAfterARelative()
    {
        CheckSame(
            @"\new Staff << \new Voice = ""a"" \relative c'' \context Voice = ""a"" { \voiceOne c1 }"
                + @" \new Voice = ""b"" \relative c' \context Voice = ""b"" { \voiceTwo e1 } >>",
            @"\new Staff << \new Voice = ""a"" \relative c'' { \voiceOne c1 }"
                + @" \new Voice = ""b"" \relative c' { \voiceTwo e1 } >>");
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }
}
