using NUnit.Framework;

/// <summary>The longer ways to write lyrics: \lyricmode in other braces, braces around a \lyricsto
/// or \lyricmode, and \lyrics</summary>
[TestFixture]
public class LunaLyricsBraceTest : LunaTranslatorTest
{
    private const string Sung = @"\new Staff \new Voice = ""mel"" { c'4 d' e' f' g'1 } ";

    private const string InBraces =
        @"the braces of a \new Lyrics have one \lyricsto, or one \lyricmode after another, and"
        + @" nothing next to them, as in \new Lyrics { \lyricmode { la4 lo } \lyricmode { \skip 4"
        + " la } }";

    private const string OutOfPlace =
        @"\lyricmode comes right after a \new Lyrics or in its braces, as in \new Lyrics"
        + @" \lyricmode { la4 lo2 }";

    // Among syllables, \lyricmode { } is the same as { }
    [TestCase(@"\addlyrics { \lyricmode { la lo } }", @"\addlyrics { la lo }")]
    [TestCase(@"\addlyrics{ \lyricmode{ la -- } lo }", @"\addlyrics { la -- lo }")]
    [TestCase(
        @"\new Lyrics \lyricsto mel { \set stanza = ""1."" \lyricmode { la lo } li }",
        @"\new Lyrics \lyricsto ""mel"" { \set stanza = ""1."" la lo li }")]
    [TestCase(
        @"\new Lyrics \lyricmode { la2 \repeat unfold 2 \lyricmode { le4 lo } }",
        @"\new Lyrics \lyricmode { la2 le4 lo le4 lo }")]
    // Braces around all that a \new Lyrics has
    [TestCase(@"\new Lyrics { \lyricsto mel { la lo } }", @"\new Lyrics \lyricsto mel { la lo }")]
    [TestCase(
        @"\new Lyrics = one { \lyricmode { la4 lo } }", @"\new Lyrics \lyricmode { la4 lo }")]
    // The length before a \lyricmode is also that of the first syllable in it
    [TestCase(
        @"\new Lyrics { \lyricmode { \skip 4 la2 } \lyricmode { lo le4 } }",
        @"\new Lyrics \lyricmode { \skip 4 la2 lo2 le4 }")]
    // The outer one of these has nothing of its own
    [TestCase(
        @"\new Lyrics { \context Lyrics = one \lyricmode { la4 lo } }",
        @"\new Lyrics \lyricmode { la4 lo }")]
    [TestCase(
        @"\new Lyrics { \context Lyrics = ""one"" { \lyricsto mel { la lo } } }",
        @"\new Lyrics \lyricsto mel { la lo }")]
    [TestCase(@"\lyrics { la4 lo }", @"\new Lyrics \lyricmode { la4 lo }")]
    [TestCase(
        @"\lyrics { la4 } \lyrics { lo4 }",
        @"\new Lyrics \lyricmode { la4 } \new Lyrics \lyricmode { lo4 }")]
    public void LongerLyrics(string longer, string shorter)
    {
        string[] both = TranslateTwo(Sung + longer, Sung + shorter);
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(
        @"one = \lyricmode { la4 lo } two = \lyricmode { le2 }",
        @"\new Lyrics { \one \two }",
        "C4 Quarter sings 'la', D4 Quarter sings 'lo', E4 Quarter sings 'le', F4 Quarter,"
            + " G4 Whole")]
    [TestCase(
        @"one = \lyricmode { la4 lo }",
        @"\new Lyrics = words { \one \lyricmode { le2 } }",
        "C4 Quarter sings 'la', D4 Quarter sings 'lo', E4 Quarter sings 'le', F4 Quarter,"
            + " G4 Whole")]
    [TestCase(
        @"one = \lyrics { la4 lo }",
        @"\one",
        "C4 Quarter sings 'la', D4 Quarter sings 'lo', E4 Quarter, F4 Quarter, G4 Whole")]
    [TestCase(
        @"one = \new Lyrics { \lyricsto mel { la lo } }",
        @"\one",
        "C4 Quarter sings 'la', D4 Quarter sings 'lo', E4 Quarter, F4 Quarter, G4 Whole")]
    [TestCase(
        @"one = \lyricmode { la4 lo }",
        @"\new Lyrics { \one \lyricmode { le } }",
        "2:95: the first syllable in the lyrics of a variable, and the first one after them, need a"
            + " length of their own, as in la4")]
    [TestCase(
        @"one = \lyricmode { la4 lo }",
        @"\new Lyrics { \one s4 }",
        "2:82: " + InBraces)]
    public void LyricsOfVariables(string variables, string lyrics, string expected)
    {
        string right = expected.StartsWith("2:") ? expected : InC + expected;
        Assert.That(TranslateWith(variables, Sung + lyrics), Is.EqualTo(right));
    }

    [TestCase(
        @"\new Lyrics \lyricsto mel \lyricmode { la }",
        @"1:89: a \lyricsto has its braces right after the name, without a \lyricmode, as in"
            + @" \new Lyrics \lyricsto ""alto"" { Hel -- lo }")]
    [TestCase(
        @"\new Lyrics \lyricsto ""mel"" \lyrics { la }",
        @"1:91: a \lyricsto has its braces right after the name, without a \lyrics, as in"
            + @" \new Lyrics \lyricsto ""alto"" { Hel -- lo }")]
    [TestCase(
        @"\addlyrics \lyricmode { la }",
        @"1:74: \addlyrics has its syllables in braces, without a \lyricmode before them, as in"
            + @" \addlyrics { Hel -- lo }")]
    [TestCase(
        @"\new Lyrics \lyrics { la4 }",
        @"1:75: a \lyrics is a \new Lyrics already: write \lyrics { la4 } or \new Lyrics"
            + @" \lyricmode { la4 }")]
    [TestCase(@"\new Lyrics { s4 \lyricmode { la4 } }", "1:77: " + InBraces)]
    [TestCase(@"\new Lyrics { \lyricmode { la4 } s4 }", "1:96: " + InBraces)]
    // The second one would start again at the first note
    [TestCase(@"\new Lyrics { \lyricsto mel { la } \lyricsto mel { lo } }", "1:77: " + InBraces)]
    [TestCase(@"\new Lyrics { { \lyricmode { la4 } } }", "1:79: " + OutOfPlace)]
    [TestCase(@"\new Staff { \lyricmode { la4 } }", "1:76: " + OutOfPlace)]
    public void WrongBraces(string lyrics, string expected)
    {
        Assert.That(TranslateScore(Sung + lyrics), Is.EqualTo(expected));
    }

    private const string Mel = @"\new Voice = ""mel"" { c'4 d' e' f' g'1 }";

    private const string La = @" \new Lyrics \lyricsto mel { la lo lu li le }";

    private const string High = @"\new Voice = ""a"" { \voiceOne c''2 d'' }";

    private const string Low = @" \new Voice = ""b"" { \voiceTwo c'2 d' }";

    private const string InStaff =
        @" \new Voice = ""alto"" { e'4 f' } \new Lyrics \lyricsto ""alto"" { Hel -- lo } >>";

    // Lyrics in the << >> of a staff are the same as those right after it
    [TestCase(@"\new Staff << " + Mel + La + " >>", @"\new Staff { " + Mel + " }" + La)]
    [TestCase(
        @"\new Staff << " + Mel + La
            + @" >> \new Lyrics \lyricsto mel { ba } \new Staff { c'1 c' }",
        @"\new Staff { " + Mel + " }" + La
            + @" \new Lyrics \lyricsto mel { ba } \new Staff { c'1 c' }")]
    [TestCase(
        @"\new Staff << { \key d \major s1 } " + Mel + La + La + " >>",
        @"\new Staff << { \key d \major s1 } " + Mel + " >>" + La + La)]
    [TestCase(
        @"\new Staff << " + High + @" \new Lyrics \lyricsto ""a"" { la }" + Low
            + @" \new Lyrics \lyricsto ""b"" { ba bo } >>",
        @"\new Staff << " + High + Low
            + @" >> \new Lyrics \lyricsto ""a"" { la } \new Lyrics \lyricsto ""b"" { ba bo }")]
    // With lengths of their own they need no voice before them
    [TestCase(
        @"\new Staff << \lyrics { la2 lo } { c'1 } \\ { a1 } >>",
        @"\new Staff << { c'1 } \\ { a1 } >> \new Lyrics \lyricmode { la2 lo }")]
    [TestCase(
        @"\new ChoirStaff << \new Staff << " + Mel + La + @" >> \new Staff { c'1 c' } >>",
        @"\new ChoirStaff << \new Staff { " + Mel + " }" + La + @" \new Staff { c'1 c' } >>")]
    [TestCase(
        @"\new Lyrics = one { s1 } \new Staff << " + Mel
            + @" \context Lyrics = one \lyricsto mel { la } >>",
        @"\new Lyrics = one { s1 } \new Staff { " + Mel
            + @" } \context Lyrics = one \lyricsto mel { la }")]
    public void LyricsInAStaff(string inside, string after)
    {
        string[] both = TranslateTwo(inside, after);
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(
        @"\new Staff <<" + La + " " + Mel + " >>",
        @"1:26: a \lyricsto comes after its voice, as in \new Staff <<" + InStaff)]
    [TestCase(
        @"\new Staff << \new Lyrics = one { s1 } " + Mel + " >>",
        @"1:26: the lyrics in the << >> of a staff need their syllables there, as in \new Staff <<"
            + InStaff)]
    [TestCase(
        @"\new Staff << " + Mel + La + @" >> \addlyrics { ba }",
        @"1:114: this staff has lyrics in its << >>: write these there too, as in \new Staff <<"
            + InStaff)]
    [TestCase(
        @"\new Staff { " + Mel + La + " }",
        @"1:70: a \new Lyrics cannot be in { }: write it in << >> without braces around them, right"
            + " after the staff, or in those of the staff, after the voice that it is for")]
    public void WrongLyricsInAStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
