using NUnit.Framework;

namespace Diana.Test;

/// Braces, << >> and \relative around whole staves
[TestFixture]
public class LunaPartsTogetherTest : LunaTranslatorTest
{
    // In a \relative around staves each one starts near the last note of the one before it
    [TestCase(@"\relative c' << \new Staff { c4 g' c e } \new Staff { c,4 g c, g } >>",
        @"\new Staff { c'4 g' c'' e'' } \new Staff { c'4 g c G }")]
    [TestCase(@"\relative c' { \new PianoStaff << \new Staff { c1 g' } \new Staff { g'1 } >> }",
        @"\new PianoStaff << \new Staff { c'1 g' } \new Staff { g''1 } >>")]
    [TestCase(@"\relative c'' \new Staff { c4 g' c, e }", @"\new Staff { c''4 g'' c'' e'' }")]
    [TestCase(@"\relative { \new Staff { c'4 g' } }", @"\new Staff { c'4 g' }")]
    // One with its own \relative, drums and lyrics change nothing for those after it
    [TestCase(
        @"\relative c' << \new Staff { c1 g' } \new Staff \relative c { c1 } \new Staff { a1 } >>",
        @"\new Staff { c'1 g' } \new Staff { c1 } \new Staff { a'1 }")]
    [TestCase(
        @"\relative c' << \new Staff { c1 } \new Lyrics \lyricmode { a1 } \new DrumStaff"
            + @" \drummode { bd1 } \new Staff { g'1 } >>",
        @"\new Staff { c'1 } \new Lyrics \lyricmode { a1 } \new DrumStaff \drummode { bd1 }"
            + @" \new Staff { g'1 }")]
    [TestCase(@"\relative c'' << \chords { g1 } \new Staff { c1 } >> \new Staff { c1 }",
        @"\chords { g1 } \new Staff { c''1 } \new Staff { c1 }")]
    public void RelativeAroundStaves(string staves, string same)
    {
        CheckSame(staves, same.Replace(" G ", " g, "));
    }

    [TestCase(@"\new Staff { c1 } << \new Staff { d1 } \new Staff { e1 } >>",
        @"\new Staff { c1 } \new Staff { d1 } \new Staff { e1 }")]
    [TestCase(@"{ \new PianoStaff << \new Staff { c1 } \new Staff { d1 } >> }",
        @"\new PianoStaff << \new Staff { c1 } \new Staff { d1 } >>")]
    [TestCase(@"\new PianoStaff { << \new Staff { c1 } \new Staff { d1 } >> }",
        @"\new PianoStaff << \new Staff { c1 } \new Staff { d1 } >>")]
    [TestCase(@"\new StaffGroup { << \new Staff { c1 } \new Staff { d1 } >> } \new Staff { e1 }",
        @"\new StaffGroup << \new Staff { c1 } \new Staff { d1 } >> \new Staff { e1 }")]
    [TestCase(@"{ << \new Staff { c1 } \new Lyrics \lyricmode { a1 } >> }",
        @"\new Staff { c1 } \new Lyrics \lyricmode { a1 }")]
    public void PartsInMoreBraces(string staves, string same)
    {
        CheckSame(staves, same);
    }

    // \simultaneous { } is << >>, and \sequential { } is { }
    [TestCase(@"\new Staff \sequential { c4 \simultaneous { { d } \\ { e } } \sequential { f } }",
        @"\new Staff { c4 << { d } \\ { e } >> { f } }")]
    [TestCase(@"\simultaneous { \new Staff { c1 } \new Staff { d1 } }",
        @"\new Staff { c1 } \new Staff { d1 }")]
    [TestCase(@"\new Staff \simultaneous { \key d \major { c4 } }",
        @"\new Staff << \key d \major { c4 } >>")]
    public void LongNamesOfBraces(string staves, string same)
    {
        CheckSame(staves, same);
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    private const string InBraces =
        "in { } this would come after what is before it: write << >> around staves that are at the"
        + " same time";

    [TestCase(@"\relative c'' { \new Staff { c1 } \new Staff { d1 } }", InBraces)]
    [TestCase(@"{ \new Staff { c1 } \new Lyrics \lyricmode { a1 } }", InBraces)]
    [TestCase(@"\new StaffGroup { \new Staff { c1 } \new Staff { d1 } }", InBraces)]
    [TestCase(@"\relative c'' << \new ChordNames { c1 } \new Staff { c1 } >>",
        @"chord names in a \relative that is around staves are in a \chordmode, as in \new"
            + @" ChordNames \chordmode { c1 g:7 }: its octaves do not go by the \relative")]
    [TestCase(@"\new Staff \simultaneous { c1 >>", @"the { of a \simultaneous ends with a }")]
    public void PartsThatCannotBe(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Does.EndWith(": " + expected));
    }
}
