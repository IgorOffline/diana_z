using NUnit.Framework;

/// <summary>Lyrics that are only for some singers, by \tag, \keepWithTag and \removeWithTag among
/// syllables, and a \lyricsto with its lyrics in << >></summary>
[TestFixture]
public class LunaLyricsTagTest : LunaTranslatorTest
{
    private const string Sung = @"\new Staff \new Voice = ""mel"" { c'4 d' e' f' g'1 } ";

    private const string To = @"\new Lyrics \lyricsto mel { ";

    private const string Timed = @"\new Lyrics \lyricmode { ";

    // Without a \keepWithTag or \removeWithTag a \tag changes nothing
    [TestCase(To + @"\tag ""a"" la \tag #'b { lo li } }", To + "la lo li }")]
    [TestCase(To + @"\tag #'(a b) la -- \tag ""a"",""b"" lo __ }", To + "la -- lo __ }")]
    [TestCase(To + @"\keepWithTag ""a"" { la \tag ""a"" lo \tag ""b"" { li le } lu } }",
        To + "la lo lu }")]
    [TestCase(To + @"\removeWithTag #'a { la \tag ""a"" lo \tag ""b"" { li le } } }",
        To + "la li le }")]
    [TestCase(To + @"\keepWithTag #'(a b) { \tag #'a la \tag #'b lo \tag #'c li } }",
        To + "la lo }")]
    // Two at one syllable, which then has both
    [TestCase(To + @"\keepWithTag ""a"" { \tag ""b"" \tag ""a"" la \tag ""b"" lo } }", To + "la }")]
    [TestCase(To + @"\removeWithTag ""a"" { \tag ""b"" \tag ""a"" la \tag ""b"" lo } }", To + "lo }")]
    // In braces, each tag counts for itself
    [TestCase(To + @"\keepWithTag ""a"" { \tag ""a"" { la \tag ""b"" lo } li } }", To + "la li }")]
    [TestCase(To + @"\keepWithTag ""a"" \removeWithTag ""b"" { \tag ""a"" la \tag ""b"" lo li } }",
        To + "la li }")]
    // The line after a syllable goes with it
    [TestCase(To + @"\keepWithTag ""a"" { \tag ""a"" la -- lo \tag ""b"" li __ le } }",
        To + "la -- lo le }")]
    [TestCase(To + @"\removeWithTag ""a"" { la \tag ""a"" { lo -- li } le } }", To + "la le }")]
    [TestCase(To + @"\removeWithTag ""a"" \repeat unfold 2 { la \tag ""a"" lo } }", To + "la la }")]
    [TestCase(To + @"\removeWithTag ""a"" { \tag ""a"" \set stanza = ""1."" la \tag ""a"" _ lo } }",
        To + "la lo }")]
    // A syllable without a length has that of the one before it, also of one that is left out
    [TestCase(Timed + @"\removeWithTag ""a"" { la4 \tag ""a"" lo2 li } }", Timed + "la4 li2 }")]
    [TestCase(Timed + @"\removeWithTag ""a"" { \tag ""a"" { la4 lo } \tag ""a"" li le lu } }",
        Timed + "le4 lu }")]
    [TestCase(Timed + @"\removeWithTag ""a"" { la4 \tag ""a"" lo2 li4 le } }",
        Timed + "la4 li4 le }")]
    [TestCase(Timed + @"\removeWithTag ""a"" { la4 \tag ""a"" \skip 2 li } }", Timed + "la4 li }")]
    // Only one \lyrics is in the << >>, so they are nothing
    [TestCase(@"\new Lyrics \lyricsto mel << \lyrics { la -- lo } >>", To + "la -- lo }")]
    [TestCase(@"\new Lyrics \lyricsto ""mel"" << \lyricmode { la { lo } } >>", To + "la lo }")]
    public void SameLyrics(string longer, string shorter)
    {
        string[] both = TranslateTwo(Sung + longer, Sung + shorter);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("yllable"));
    }

    [TestCase(@"\new Lyrics \lyricsto mel { \keepWithTag ""a"" \words }", "'la'", "'li'")]
    [TestCase(@"\new Lyrics \lyricsto mel { \removeWithTag ""a"" { \words } }", "'lo'", "'li'")]
    [TestCase(@"\new Lyrics \lyricsto mel << \words >>", "'la'", "'lo'")]
    public void LyricsOfVariables(string lyrics, string first, string second)
    {
        string words = @"words = \lyricmode { \tag ""a"" la \tag ""b"" lo li }";
        Assert.That(
            TranslateWith(words, Sung + lyrics),
            Does.StartWith(InC + "C4 Quarter sings " + first + ", D4 Quarter sings " + second));
    }

    // The tags of music and of lyrics are the same ones
    [Test]
    public void TagThatOnlyLyricsHave()
    {
        string staff = @"\new Staff \new Voice = ""mel"" { \keepWithTag ""a"" { c'4 d' } } ";
        Assert.That(
            TranslateScore(staff + To + @"\tag ""a"" la }"),
            Is.EqualTo(InC + "C4 Quarter sings 'la', D4 Quarter"));
    }

    [TestCase(To + @"\keepWithTag ""a"" { la } }",
        @"1:91: no music in this file has this tag: write \tag ""a"" in front of what it is for, as"
            + @" in \tag ""a"" c4")]
    [TestCase(To + @"la \tag ""a"" -- lo }",
        "1:103: a -- comes right after its syllable, in the same braces, as in Twin -- kle or Ah"
            + " __")]
    [TestCase(To + @"\tag la }",
        @"1:91: lyrics have only syllables such as la or \markup \italic la, --, __, _, |, \skip 1,"
            + @" \repeat unfold 2 { la lo }, \tag ""part"" la, \keepWithTag ""part"" { la } and"
            + @" \set stanza = ""1."": other commands are not supported there")]
    [TestCase(@"\new Lyrics \lyricsto mel << \lyrics { la } { lo } >>",
        @"1:107: the << >> of a \lyricsto have only a \lyrics { } for each verse: write a \new"
            + @" Lyrics \lyricsto for anything else")]
    public void Mistakes(string lyrics, string expected)
    {
        Assert.That(TranslateScore(Sung + lyrics), Is.EqualTo(expected));
    }
}
