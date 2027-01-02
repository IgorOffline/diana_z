using NUnit.Framework;

/// <summary>Voices of a staff one after the other, which go on with an earlier one</summary>
[TestFixture]
public class LunaVoiceTurnTest : LunaTranslatorTest
{
    // What is in the braces of the staff, and the same voices written beside each other
    [TestCase(
        @"\new Voice = ""top"" { c''4 d'' } \new Voice = ""low"" { e'2 }"
            + @" \context Voice = ""top"" { f''2 }",
        "c''4 d'' s2 f''2", "s2 e'2")]
    // Slurs, ties and stems go on over the gap
    [TestCase(
        @"\new Voice = ""top"" { c''4( d'' } \new Voice = ""low"" { e'2 }"
            + @" \context Voice = ""top"" { f''2) }",
        "c''4( d'' s2 f''2)", "s2 e'2")]
    [TestCase(
        @"\new Voice = ""top"" { \stemUp c''2 } \new Voice = ""low"" { e'2 }"
            + @" \context Voice = ""top"" { f''2 \stemDown g'' }",
        @"\stemUp c''2 s2 f''2 \stemDown g''", "s2 e'2")]
    [TestCase(
        @"\new Voice = ""top"" { \tuplet 3/2 { c''4 d'' e'' } } \new Voice = ""low"" { e'2 }"
            + @" \context Voice = ""top"" { f''2 }",
        @"\tuplet 3/2 { c''4 d'' e'' } s2 f''2", "s2 e'2")]
    // Both may come again, also together
    [TestCase(
        @"\new Voice = ""top"" { c''2 } \new Voice = ""low"" { e'2 }"
            + @" \context Voice = ""top"" { f''2 } \context Voice = ""low"" { g'2 }",
        "c''2 s2 f''2", "s2 e'2 s2 g'2")]
    [TestCase(
        @"<< \new Voice = ""top"" { \voiceOne c''2 } \new Voice = ""low"" { \voiceTwo e'2 } >>"
            + @" << \context Voice = ""top"" { f''2 } \context Voice = ""low"" { g'2 } >>",
        @"\voiceOne c''2 f''2", @"\voiceTwo e'2 g'2")]
    [TestCase(
        @"<< \new Voice = ""top"" { \voiceOne c''2 } \new Voice = ""low"" { \voiceTwo e'2 } >>"
            + @" \context Voice = ""top"" { f''2 }",
        @"\voiceOne c''2 f''2", @"\voiceTwo e'2")]
    // The next one starts when the longest is over
    [TestCase(
        @"<< \new Voice = ""top"" { \voiceOne c''2 } \new Voice = ""low"" { \voiceTwo e'1 } >>"
            + @" \context Voice = ""top"" { f''1 }",
        @"\voiceOne c''2 s2 f''1", @"\voiceTwo e'1")]
    public void VoiceThatComesAgain(string turns, string top, string low)
    {
        CheckSame(@"\new Staff { " + turns + " }", Beside(top, low));
    }

    [Test]
    public void SettingsBetweenVoices()
    {
        CheckSame(
            @"\new Staff { \clef bass \new Voice = ""top"" { c'2 } \clef treble"
                + @" \new Voice = ""low"" { e'2 } \context Voice = ""top"" { f''1 } }",
            @"\new Staff << \clef bass \new Voice = ""top"" { c'2 s2 f''1 }"
                + @" \new Voice = ""low"" { s2 \clef treble e'2 } >>");
    }

    [Test]
    public void WordsGoOnWithTheVoice()
    {
        const string Words = @" \new Lyrics \lyricsto ""top"" { la li }";
        CheckSame(
            @"\new Staff { \new Voice = ""top"" { c''2 } \new Voice = ""low"" { e'2 }"
                + @" \context Voice = ""top"" { f''2 } }" + Words,
            Beside("c''2 s2 f''2", "s2 e'2") + Words);
    }

    [Test]
    public void NoMoreThanFourVoices()
    {
        Assert.That(
            TranslateScore(
                @"\new Staff { \new Voice { c'4 } \new Voice { d'4 } \new Voice { e'4 }"
                    + @" \new Voice { f'4 } \new Voice { g'4 } }"),
            Is.EqualTo(
                "1:101: a staff can have only four voices, also when they come one after the other:"
                    + @" write \context Voice with the name of an earlier one to go on with it"));
    }

    // Both parts of the staff start with the score
    [TestCase(
        @"\new Staff = ""a"" { c''1 } \new Staff { c1 } \context Staff = ""a"" { e'1 }",
        @"\new Staff = ""a"" << { c''1 } { e'1 } >> \new Staff { c1 }")]
    [TestCase(
        @"\new Staff = ""a"" << \new Voice { c''1 } >> \context Staff = ""a"" { e'1 }",
        @"\new Staff = ""a"" << \new Voice { c''1 } { e'1 } >>")]
    public void StaffThatComesAgain(string staves, string expected)
    {
        CheckSame(staves, expected);
    }

    [Test]
    public void StaffWithNumberedVoicesCannotComeAgain()
    {
        Assert.That(
            TranslateScore(
                @"\new Staff = ""a"" << { c''1 } \\ { c'1 } >> \context Staff = ""a"" { e'1 }"),
            Is.EqualTo(
                @"1:64: a \context Staff = ""a"" goes on with what started on line 1: write all of"
                    + " its music there, or give this one a name of its own"));
    }

    // One \relative for all of the voices goes from each note to the next one that is written
    [TestCase(
        @"\new Staff \relative c'' { \new Voice = ""top"" { c2 } \new Voice = ""low"" { e,2 }"
            + @" \context Voice = ""top"" { f2 } }",
        "")]
    [TestCase(
        @"\new Staff { \clef bass \key d \major \relative c'' { \new Voice = ""top"" { c2 }"
            + @" \new Voice = ""low"" { e,2 } \context Voice = ""top"" { f2 } } }",
        @"\clef bass \key d \major")]
    public void VoicesInARelative(string staff, string settings)
    {
        CheckSame(
            staff,
            @"\new Staff << " + settings + @" \new Voice = ""top"" { c''2 s2 f'2 }"
                + @" \new Voice = ""low"" { s2 e'2 } >>");
    }

    [TestCase(
        @"{ \new Staff = ""a"" { c'1 } \context Staff = ""a"" { e'1 } }",
        @"\new Staff = ""a"" { c'1 e'1 }")]
    [TestCase(
        @"{ << \new Staff = ""a"" { c''1 } \new Staff = ""b"" { \clef bass c1 } >>"
            + @" << \context Staff = ""a"" { d''1 } \context Staff = ""b"" { d2 e } >>"
            + @" << \context Staff = ""b"" { g1 } \context Staff = ""a"" { f''1 } >> }",
        @"\new Staff = ""a"" { c''1 d'' f'' } \new Staff = ""b"" { \clef bass c1 d2 e g1 }")]
    [TestCase(
        @"\new PianoStaff { << \new Staff = ""a"" { c''1 } \new Staff = ""b"" { c1 } >>"
            + @" << \context Staff = ""a"" << \new Voice { \voiceOne d''1 }"
            + @" \new Voice { \voiceTwo f'1 } >> \context Staff = ""b"" { d1 } >> }",
        @"\new PianoStaff << \new Staff = ""a"" { c''1 << \new Voice { \voiceOne d''1 }"
            + @" \new Voice { \voiceTwo f'1 } >> } \new Staff = ""b"" { c1 d1 } >>")]
    public void StavesOneAfterTheOther(string staves, string expected)
    {
        CheckSame(staves, expected);
    }

    [TestCase(
        @"{ << \new Staff = ""a"" { c''1 } \new Staff = ""b"" { c2 } >>"
            + @" << \context Staff = ""a"" { d''1 } \context Staff = ""b"" { d1 } >> }",
        "1:103: the staves go on here at the same time, but the music before this is not equally"
            + " long in all of them: add rests or skips, as in s1, where it is shorter")]
    // The second staff would start in the middle
    [TestCase(
        @"{ \new Staff = ""a"" { c'1 } \new Staff = ""b"" { d'1 } \context Staff = ""a"" { e'1 } }",
        @"1:73: a \context Staff = ""a"" goes on with what started on line 1: write all of its"
            + " music there, or give this one a name of its own")]
    public void StavesThatCannotGoOn(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string OfA = @"\lyricsto ""a"" { la }";
    private const string OfC = @"\lyricsto ""c"" { lo }";

    // Lyrics stay under their staff, and those of a later place are under all staves
    [TestCase(
        @"{ << \new Staff = ""u"" \new Voice = ""a"" { c''1 } \new Lyrics " + OfA
            + @" \new Staff = ""l"" { e'1 } >> << \context Staff = ""u"" \new Voice = ""c"" { d''1 }"
            + @" \new Lyrics " + OfC + @" \context Staff = ""l"" { f'1 } >> }",
        @"\new Staff = ""u"" { \new Voice = ""a"" { c''1 } \new Voice = ""c"" { d''1 } } \new Lyrics "
            + OfA + @" \new Staff = ""l"" { e'1 f'1 } \new Lyrics " + OfC)]
    public void LyricsBetweenStavesThatComeAgain(string staves, string expected)
    {
        CheckSame(staves, expected);
    }

    [Test]
    public void LyricsThatWouldGoOnWithAnotherVoice()
    {
        string line = @" \context Lyrics = ""x"" ";
        Assert.That(
            TranslateScore(
                @"{ << \new Staff = ""u"" \new Voice = ""a"" { c''1 }" + line + OfA + @" >> <<"
                    + @" \context Staff = ""u"" \new Voice = ""c"" { d''1 }" + line + OfC + " >> }"),
            Does.Contain("goes on with what started on line 1"));
    }

    // In the staff itself its name says nothing new
    [TestCase(
        @"\new Staff = ""u"" << \context Staff = ""u"" { \clef bass } { c'1 } >>",
        @"\new Staff = ""u"" << { \clef bass } { c'1 } >>")]
    [TestCase(
        @"\new Staff = ""u"" { c'1 \context Staff = ""u"" { d'1 } }",
        @"\new Staff = ""u"" { c'1 { d'1 } }")]
    public void StaffInsideItself(string staff, string expected)
    {
        CheckSame(staff, expected);
    }

    // The voice around the << >> waits until the other one is over
    [TestCase(
        @"c'2 << { \voiceOne d''2 } \new Voice = ""x"" { \voiceTwo e'2( } >>"
            + @" \context Voice = ""x"" { f'2) } \oneVoice g'2",
        @"c'2 << { \voiceOne d''2 } \new Voice = ""x"" { \voiceTwo e'2( f'2) } >> \oneVoice g'2")]
    // So does the other one, where it is the shorter one
    [TestCase(
        @"c'2 << { \voiceOne d''1 } \new Voice = ""x"" { \voiceTwo e'2 } >>"
            + @" \context Voice = ""x"" { f'2 } \context Voice = ""x"" { a' } \oneVoice g'2",
        @"c'2 << { \voiceOne d''1 } \new Voice = ""x"" { \voiceTwo e'2 s2 f'2 a' } >>"
            + @" \oneVoice g'2")]
    public void VoiceInsideAnotherOne(string music, string expected)
    {
        const string Words = @" } \new Lyrics \lyricsto ""x"" { la }";
        CheckSame(
            @"\new Staff \new Voice { " + music + Words,
            @"\new Staff \new Voice { " + expected + Words);
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("Event::"));
    }

    private static string Beside(string top, string low)
    {
        return @"\new Staff << \new Voice = ""top"" { " + top + @" } \new Voice = ""low"" { " + low
            + " } >>";
    }
}
