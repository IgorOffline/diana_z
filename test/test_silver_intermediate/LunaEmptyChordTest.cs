using NUnit.Framework;

namespace Diana.Test;

/// The signs of a <>, a chord without notes, which are for the note, chord or rest after it
[TestFixture]
public class LunaEmptyChordTest : LunaTranslatorTest
{
    // Each pair looks the same: the second one has the signs at the notes
    [TestCase(@"<>\p c4 <>\f d", @"c4\p d\f")]
    [TestCase(@"<> c4 d <>", "c4 d")]
    [TestCase(@"<>^""a"" c4^""b""", @"c4^""a""^""b""")]
    [TestCase(@"<>\p <>^""a"" c4", @"c4\p^""a""")]
    [TestCase(@"<>( c4 d <>) e", "c4( d e)")]
    // An s1*0 lasts no time either
    [TestCase(@"c4 s1*0^""a"" d4^""b""", @"c4 d^""a""^""b""")]
    [TestCase(@"s1*0\p r4 c", @"r4\p c")]
    [TestCase(@"c4\< d <>\! e", @"c4\< d e\!")]
    [TestCase(@"<>\p <c e>4 <>\f q <>-. 8", @"<c e>4\p q\f 8-.")]
    [TestCase(@"<>\p r4 <>\f s", @"r4\p s\f")]
    [TestCase(@"<>\f R1", @"R1\f")]
    [TestCase(@"<>\p \skip 4 c4 <>\f \skip d", @"s4\p c4 s\f")]
    [TestCase(@"c4 <>\p \key d \major \grace d8 c4", @"c4 \key d \major \grace d8\p c4")]
    [TestCase(@"<>\p \tuplet 3/2 { c8 d e <>\f } e4", @"\tuplet 3/2 { c8\p d e } e4\f")]
    [TestCase(@"\relative { c'4 <>\p g' d }", @"\relative { c'4 g'\p d }")]
    [TestCase(@"<< { c''4 <>\p d'' } \\ { <>\f e'4 f' } >>",
        @"<< { c''4 d''\p } \\ { e'4\f f' } >>")]
    [TestCase(@"\tag ""x"" { <>\p } c4", @"c4\p")]
    [TestCase(@"\removeWithTag ""x"" { \tag ""x"" { <>\p } c4 <>\f \tag ""x"" d d }", @"c4 d\f")]
    // Only the first pass has those from before the repeat; those at its end are at the next pass
    [TestCase(@"<>\p \repeat unfold 3 { c4 d }", @"c4\p d c d c d")]
    [TestCase(@"\repeat unfold 2 { c4 d <>\p } e", @"c4 d c\p d e\p")]
    [TestCase(@"\relative { c'8 <>\p \repeat unfold 2 { g'4 c,8 } }", @"c'8 g'4\p c'8 g'4 c'8")]
    [TestCase(@"<>\p \unfoldRepeats { \repeat volta 2 { c1 } }", @"c1\p c")]
    [TestCase(@"\repeat volta 2 { <>\p c2 d <>\f } e1", @"\repeat volta 2 { c2\p d } e1\f")]
    [TestCase(@"<>\p \repeat percent 2 { c4 d }", @"\repeat percent 2 { c4\p d }")]
    public void SignsForTheNextNote(string music, string same)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(@"\new Dynamics { <>\p s2 <>\f s }", @"\new Dynamics { s2\p s\f }")]
    [TestCase(@"\new Dynamics { <>-""dolce"" s1 }", @"\new Dynamics { s1-""dolce"" }")]
    public void SignsBetweenStaves(string dynamics, string same)
    {
        string piano = @"\new PianoStaff << \new Staff { c''1 } ";
        string left = @" \new Staff { c'1 } >>";
        string[] both = TranslateTwo(piano + dynamics + left, piano + same + left);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    private const string Last =
        "a <> cannot be the last thing in this repeat: write its signs at the notes after it";
    private const string NotForNote =
        " is for a note, and a <> has none: write it right after the note";

    [TestCase(@"c4 <>4\p d",
        @"1:16: a <> lasts no time, so leave out this length, as in <>\p c4 d")]
    [TestCase(@"c4 s1*0\p",
        "1:18: the signs of an s1*0 are for the note, chord or rest after it, but nothing comes"
            + " after this one")]
    [TestCase(@"c4 <>\p",
        "1:16: the signs of a <> are for the note, chord or rest after it, but nothing comes after"
            + " this one")]
    [TestCase(@"<< { c''4 <>\p } \\ { c' } >> d'",
        "1:23: the signs of a <> are for the note, chord or rest after it, but nothing comes after"
            + " this one")]
    [TestCase(@"<>\p << { c''4 } \\ { c' } >>",
        @"1:13: several voices start after this <>: write it inside one of them, as in << { <>\p"
            + @" c''4 } \\ { e'4 } >>")]
    [TestCase("<>:32 c4", "1:13: a :32" + NotForNote)]
    [TestCase(@"<>\5 c4", @"1:13: a \5" + NotForNote)]
    [TestCase(@"<>\harmonic c4", @"1:13: a \harmonic" + NotForNote)]
    [TestCase("<>-. r4 c", "1:13: a rest cannot have a -., only a note can")]
    [TestCase(@"<>\p <>\f c4",
        @"1:18: a note has at most one dynamic, and this one has \p already")]
    [TestCase(@"\retrograde { c4 <>\p d }",
        @"1:28: a <> cannot be in a \retrograde: write its signs right after a note")]
    [TestCase(@"<>\p \chordmode { c1 } c",
        "1:13: what is after this <> cannot have signs: write a note, chord or rest")]
    [TestCase(@"\repeat percent 2 { c2 <>\p } d1", "1:36: " + Last)]
    [TestCase(@"\repeat unfold 2 { c2 } \alternative { { d <>\p } { e } }", "1:56: " + Last)]
    public void SignsWithoutANote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
