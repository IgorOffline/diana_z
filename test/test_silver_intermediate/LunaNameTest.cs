using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Names in front of staves that have a style or change in the middle of the music, and
/// instruments that sound higher or lower than they are written</summary>
[TestFixture]
public class LunaNameTest : LunaTranslatorTest
{
    private static readonly Regex name = new Regex(
        @"InstrumentName \{ full: (.*?), short: (.*?), later: (.*?) \}(?=,$|, stays|, joins)",
        RegexOptions.Multiline);

    /// <summary>In ticks</summary>
    private const string Quarter = "20160";

    /// <summary>The names of all staves, pianos and groups, or the mistake in them</summary>
    private string Names(string staves)
    {
        string rust = Answer("score s << " + staves + " >>");
        if (!rust.Contains("pub fn ")) return rust;
        List<string> names = new List<string>();
        foreach (Match match in name.Matches(rust))
        {
            string all = match.Groups[1].Value + "; " + match.Groups[2].Value + "; "
                + match.Groups[3].Value;
            all = Regex.Replace(all, @"TextPart::new\(""([^""]*)""\)", "$1");
            all = all.Replace("TextPart::group(TextKind::", "(").Replace("Vec::new()", "-");
            names.Add(all.Replace("vec!", "").Replace("NameChange ", ""));
        }
        return string.Join(" / ", names);
    }

    [TestCase(
        @"\new Staff \with { instrumentName = \markup \column { ""Clarinet"" \italic ""in B"" } }"
            + " { c1 }",
        "[(Column, [Clarinet, in B.italic()])]; -; -")]
    [TestCase(
        @"\new Staff \with { shortInstrumentName = \markup \bold Cl. } { c1 }",
        "-; [Cl..bold()]; -")]
    [TestCase(
        @"\new Staff { \set Staff.instrumentName = ""A"" \set Staff.shortInstrumentName = ""B"""
            + " c1 }",
        "[A]; [B]; -",
        Description = "at the start")]
    [TestCase(
        @"\new Staff \with { instrumentName = ""A"" } { \set Staff.instrumentName = ""B"" c1 }",
        "[B]; -; -",
        Description = "one takes the place of that of the staff")]
    // Only the first line has a full name
    [TestCase(
        @"\new Staff \with { instrumentName = ""A"" } { c1 \set Staff.instrumentName = ""B"" c }",
        "[A]; -; -",
        Description = "a later full name")]
    public void NamesHaveStyles(string staves, string expected)
    {
        Assert.That(Names(staves), Is.EqualTo(expected));
    }

    // The last one counts of those at the same time
    [TestCase(
        @"\new Staff { \set Staff.instrumentName = ""A"" \set Staff.instrumentName = ""B"" c1 }",
        "[B]; -; -")]
    [TestCase(
        @"\new Staff << { \set Staff.instrumentName = ""A"" c'1 } \\"
            + @" { \set Staff.instrumentName = #'""B"" e1 } >>",
        "[B]; -; -")]
    [TestCase(
        @"\new Staff { c4 \set Staff.shortInstrumentName = ""A"""
            + @" \set Staff.shortInstrumentName = ""B"" d2. }",
        "-; -; [{ at: Q, short: [B] }]")]
    // The ticks of a name are those of the music before it, in whichever voice it is
    [TestCase(
        @"\new Staff { c4 \set Staff.shortInstrumentName = ""B"" d2. }",
        "-; -; [{ at: Q, short: [B] }]")]
    [TestCase(
        @"\new Staff { << { c'2 d' } \\ { e4 \set Staff.shortInstrumentName = ""B"" f2. } >> }",
        "-; -; [{ at: Q, short: [B] }]")]
    [TestCase(
        @"\new Staff { c4 \set Staff.shortInstrumentName = """" d2. }",
        "-; -; [{ at: Q, short: - }]")]
    [TestCase(
        @"\new DrumStaff \drummode { bd4 \set DrumStaff.shortInstrumentName = ""B"" bd2. }",
        "-; -; [{ at: Q, short: [B] }]")]
    [TestCase(
        @"\new PianoStaff << \new Staff { c1 } \new Dynamics { s4"
            + @" \set PianoStaff.shortInstrumentName = ""B"" s2. } \new Staff { c1 } >>",
        "-; -; [{ at: Q, short: [B] }]")]
    // A piano is a grand staff as well
    [TestCase(
        @"\new PianoStaff << \new Staff { c4 \set GrandStaff.shortInstrumentName = ""B"" d2. } >>",
        "-; -; [{ at: Q, short: [B] }]")]
    // The innermost group of that kind
    [TestCase(
        @"\new StaffGroup \with { instrumentName = ""A"" } << \new StaffGroup \with {"
            + @" instrumentName = ""B"" } << \new Staff { c4"
            + @" \set StaffGroup.shortInstrumentName = ""C"" d2. } >> >>",
        "[A]; -; - / [B]; -; [{ at: Q, short: [C] }]")]
    public void NamesChangeInTheMusic(string staves, string expected)
    {
        Assert.That(Names(staves), Is.EqualTo(expected.Replace("Q", Quarter)));
    }

    private const string Example = "write the name in quotes or as a \\markup, as in"
        + " \\set Staff.shortInstrumentName = \"Vln.\"";

    [TestCase(@"\new Staff { \set Staff.instrumentName = A c1 }", "1:53: " + Example)]
    [TestCase(@"\new Staff { \set Staff.instrumentName ""A"" c1 }", "1:51: " + Example)]
    [TestCase(
        @"\new Staff { \set PianoStaff.instrumentName = ""A"" c1 }",
        @"1:25: this music is not in a \new PianoStaff, so there is no name to change with this")]
    [TestCase(
        @"\new GrandStaff << \new Staff { \set PianoStaff.instrumentName = ""A"" c1 } >>",
        @"1:44: this music is not in a \new PianoStaff, so there is no name to change with this")]
    [TestCase(
        @"\new ChoirStaff << \new Staff { \set StaffGroup.instrumentName = ""A"" c1 } >>",
        @"1:44: this music is not in a \new StaffGroup, so there is no name to change with this")]
    // Here the second voice is written first
    [TestCase(
        @"\new Staff << \new Voice { \voiceTwo \set Staff.instrumentName = ""A"" c1 }"
            + @" \new Voice { \voiceOne \set Staff.instrumentName = ""B"" e1 } >>",
        @"1:109: another \set Staff.instrumentName is at the same time, on line 1, and it is not"
            + " clear which one counts: leave one out")]
    [TestCase(
        @"\new Staff = ""a"" { c1 } \new Staff { c2 \change Staff = ""a"""
            + @" \set Staff.instrumentName = ""A"" c }",
        @"1:72: write this \set Staff.instrumentName in the music of the staff that it is for, not"
            + @" after a \change Staff")]
    public void MistakesWithNames(string staves, string expected)
    {
        Assert.That(Names(staves), Is.EqualTo(expected));
    }

    // What a written c' sounds like is not changed by what is around it
    [TestCase(@"\transposition bes c4", "Flat, 3")]
    [TestCase(@"\relative c'' { \transposition bes c4 }", "Flat, 3")]
    [TestCase(@"\transpose c d { \transposition bes c4 }", "Flat, 3")]
    [TestCase(@"\fixed c'' { \transposition bes' c4 }", "Flat, 4")]
    [TestCase(@"\transposition beh c4", "HalfFlat, 3")]
    public void TranspositionIsWhatMiddleCSoundsLike(string music, string expected)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(
            rust,
            Does.Contain(
                ".with_transposition(Pitch::new(Letter::B, Accidental::" + expected + "))"));
    }

    [TestCase(
        @"\new Staff { \transposition 5 c1 }",
        @"1:40: a \transposition needs the note that a written c' sounds like, as in"
            + @" \transposition bes for a clarinet in B flat")]
    [TestCase(
        @"\new Staff { c1 \transposition bes }",
        @"1:28: nothing is played after this \transposition: a note or rest must follow")]
    [TestCase(
        @"\new DrumStaff \drummode { \transposition bes bd1 }",
        @"1:39: a drum staff has no pitches, so it cannot have a \transposition")]
    [TestCase(
        @"\new Staff { << { \transposition bes c'1 } \\ { \transposition f c1 } >> }",
        @"1:60: another \transposition starts at the same time, on line 1: a staff has one at a"
            + " time")]
    public void MistakesWithTranspositions(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
