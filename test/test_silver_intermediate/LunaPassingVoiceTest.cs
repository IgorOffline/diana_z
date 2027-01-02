using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Voices that start inside one of the voices of a \new Staff << >></summary>
[TestFixture]
public class LunaPassingVoiceTest : LunaTranslatorTest
{
    // What is in the second voice, and the same with the voices inside it written beside it
    [TestCase(@"e'2 \new Voice { \voiceFour f' } g'1", "e'2 s g'1", @"s2 \voiceFour f'2")]
    [TestCase(@"e'2 \context Voice = ""x"" { f' } g'1", "e'2 s g'1", "s2 f'2")]
    [TestCase(@"e'2 << { f'( } \new Voice { d' } >> g'1)", "e'2 f'( g'1)", "s2 d'")]
    // It may be written first, or beside a note without braces
    [TestCase(@"e'2 << \new Voice { d' } { f'( } >> g'1)", "e'2 f'( g'1)", "s2 d'")]
    [TestCase(@"e'2( << f'2) \new Voice { d' } >> g'1", "e'2( f') g'1", "s2 d'")]
    [TestCase(@"e'2 << <f' a'>2 \new Voice { d' } >> g'1", "e'2 <f' a'> g'1", "s2 d'2")]
    // The voice around it waits until it is over
    [TestCase(@"<< { f'2 } \new Voice { d'1 } >> g'1", "f'2 s g'1", "d'1")]
    // In << >> right after these a voice goes on with its stems and slurs
    [TestCase(
        @"<< \context Voice = ""o"" { \stemDown d'2( } { f' } >>"
            + @" << { g'1 } \context Voice = ""o"" { a2) b } >>",
        "f'2 g'1", @"\stemDown d'2( a) b")]
    [TestCase(
        @"\repeat unfold 2 { e'2 \new Voice { \voiceFour f' } }",
        @"\repeat unfold 2 { e'2 s }", @"s2 \voiceFour f' s f'")]
    [TestCase(
        @"\repeat volta 2 { e'2 \new Voice { f' } } g'1", @"\repeat volta 2 { e'2 s } g'1", "s2 f'")]
    public void VoiceInsideOneOfSeveral(string music, string around, string inside)
    {
        CheckSame(
            Staff(@"\voiceTwo " + music),
            Staff(@"\voiceTwo " + around, @"\new Voice { " + inside + " }"));
    }

    // Those that are not there at the same time have one place, each without the number of another
    [TestCase(
        @"\new Voice { \voiceFour e'2 } \new Voice { f' } \context Voice = ""x"" { g'4 a' }"
            + @" \new Voice { \voiceFour b2 } \context Voice = ""x"" { c'2 }",
        @"\voiceFour e'2 \oneVoice f'2 g'4 a' \voiceFour b2 \oneVoice c'2")]
    public void VoicesThatShareAPlace(string music, string expected)
    {
        CheckSame(Staff(music), Staff(expected));
    }

    [Test]
    public void VoiceInsideAPassingOne()
    {
        CheckSame(
            Staff(@"\voiceTwo e'2 \new Voice { f'4 << { g'4 } \new Voice { a' } >> }"),
            Staff(@"\voiceTwo e'2 s", @"\new Voice { s2 f'4 g' } \new Voice { s2 s4 a'4 }"));
    }

    // The voice of the lyrics keeps its syllables when one before it has only others in it
    [Test]
    public void LyricsNextToPassingVoices()
    {
        string rust = TranslateScore(
            @"\new Staff << \new Voice { c''1 } \new Voice { \new Voice { g'1 } } \new Voice = ""b"""
                + @" { c'2 d' } >> \new Lyrics \lyricsto ""b"" { la lo }");
        Assert.That(rust, Does.Match("C4 Half[^,]*'la'").And.Match("D4 Half[^,]*'lo'"));
    }

    [Test]
    public void LyricsOfAPassingVoice()
    {
        string rust = TranslateScore(
            Staff(@"e'2 << { f' } \new Voice = ""z"" { d' } >>")
                + @" \new Lyrics \lyricsto ""z"" { la }");
        Assert.That(rust, Does.Match("D4 Half[^,]*'la'"));
    }

    [TestCase(@"\tuplet 3/2 { f'4 \new Voice { d' } e' }",
        @"a voice that starts inside another one cannot be inside of a \tuplet or the like: write"
            + @" the \tuplet in its braces")]
    [TestCase(@"e'2 \new Voice { \clef bass d' }",
        "a voice that starts inside another one can only have notes, rests, their signs and a"
            + @" \stemUp or the like: write all else in the voice around it")]
    [TestCase(@"<< { f'2 } \new Voice { d'( } >> << { g'1 } \new Voice { c') } >>",
        "this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(@"<< { f'2 } \new Voice { a } \new Voice { b } \new Voice { c' } >>",
        "a staff can have only four voices at the same time")]
    [TestCase(@"<< { f'2 } \new Voice = ""one"" { d' } >>",
        @"the voice on line 1 is ""one"" already: write these notes there, or give this one a"
            + " name of its own")]
    public void VoicesThatCannotBeInside(string music, string expected)
    {
        Assert.That(TranslateScore(Staff(music)), Does.EndWith(expected));
    }

    [Test]
    public void LyricsOfAVoiceWithoutNotes()
    {
        Assert.That(
            TranslateScore(
                @"\new Staff << \new Voice { c''1 } \new Voice = ""m"" { \new Voice { g'1 } } >>"
                    + @" \new Lyrics \lyricsto ""m"" { la }"),
            Does.EndWith(
                "the voice of these lyrics has no notes of its own, only other voices inside it"));
    }

    private static string Staff(string second, string more = "")
    {
        return @"\new Staff << \new Voice = ""one"" { \voiceOne c''1 d''1 } \new Voice { " + second
            + " } " + more + " >>";
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        // Where each voice ends is not the same: a beam does not go on into the next one
        for (int i = 0; i < both.Length; i++)
        {
            both[i] = Regex.Replace(both[i], @"\s*\.with_voice_end\(\)|,? end of the voice", "");
        }
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }
}
