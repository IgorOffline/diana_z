using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>
/// Voices that share a staff: heads that are for two of them, and notes that choose their staff
/// </summary>
[TestFixture]
public class LunaSharedStaffTest : LunaTranslatorTest
{
    const string Around =
        @"write this \autoChange around the \relative, \transpose, \tuplet, \repeat or the like"
        + @" that it is in, as in \autoChange \relative { d'4 b }";

    const string OnTwoStaves =
        @"this \autoChange would have grace notes on another staff than their main note: write"
        + @" \change Staff = ""down"" and \change Staff = ""up"" yourself";

    const string MustBeLast =
        @"this \autoChange must be the last thing in its voice: write the notes after it in its"
        + " { } too";

    const string NothingBefore =
        @"something must come before this \autoChange in its staff, as the staff called ""down"" is"
        + @" not there yet: write a \clef or \key first, as in { \clef treble \autoChange { d'4 b }"
        + " }";

    const string Up = @"\new Staff = ""up"" ";

    const string Down = @" \new Staff = ""down"" { s1 }";

    static readonly Regex merge = new Regex(
        @"\.with_merge(_once)?\(MergeKind::(\w+), (true|false)\)");

    /// <summary>What changes at each note about the heads that voices share, or - for nothing, or
    /// the mistake in the music</summary>
    string Merges(string music)
    {
        string rust = TranslateFile("music m { " + music + " }");
        if (!rust.Contains("Event::")) return rust;
        List<string> all = new List<string>();
        string[] events = rust.Split("Event::");
        for (int i = 1; i < events.Length; i++)
        {
            List<string> one = new List<string>();
            foreach (Match match in merge.Matches(events[i]))
            {
                string once = match.Groups[1].Success ? "once " : "";
                one.Add(once + match.Groups[2].Value + " " + match.Groups[3].Value);
            }
            all.Add(one.Count == 0 ? "-" : string.Join(" + ", one));
        }
        return string.Join(", ", all);
    }

    [TestCase(@"\mergeDifferentlyHeadedOn c4 d", "DifferentHeads true, -")]
    [TestCase(@"c4 \mergeDifferentlyHeadedOff d", "-, DifferentHeads false")]
    [TestCase(@"\mergeDifferentlyDottedOn c4", "DifferentDots true")]
    [TestCase(@"c4 \mergeDifferentlyDottedOff d", "-, DifferentDots false")]
    [TestCase(@"\once \mergeDifferentlyHeadedOn c4 d", "once DifferentHeads true, -")]
    [TestCase(@"\once \mergeDifferentlyDottedOff c4", "once DifferentDots false")]
    [TestCase(
        @"\mergeDifferentlyHeadedOn \mergeDifferentlyDottedOn c4",
        "DifferentHeads true + DifferentDots true")]
    // Any voice may ask for it
    [TestCase(@"<< { c4 } \\ { \mergeDifferentlyHeadedOn e } >>", "-, DifferentHeads true")]
    // After the last note of the voices it is for what follows them
    [TestCase(
        @"<< { c4 } \\ { e \mergeDifferentlyHeadedOn } >> d", "-, -, DifferentHeads true")]
    public void HeadsThatVoicesShare(string music, string expected)
    {
        Assert.That(Merges(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"{ \clef treble \autoChange { d'4 b c' e' } }",
        "D4, to staff 1 B3, C4, to staff 0 E4")]
    [TestCase(
        @"{ \clef treble \autoChange { b4 d' b2 } }",
        "to staff 1 B3, to staff 0 D4, to staff 1 B3")]
    // Middle C stays where the note before it is, whatever its accidental
    [TestCase(
        @"{ \clef treble \autoChange { c'4 ces' cis' bis } }",
        "C4, Cb4, C#4, to staff 1 B#3")]
    // A rest is on the staff of the note after it
    [TestCase(@"{ \clef treble \autoChange { d'4 r b r } }", "D4, to staff 1 -, B3, -")]
    [TestCase(@"{ \clef treble \autoChange { d'4 r c' b } }", "D4, -, C4, to staff 1 B3")]
    // A chord goes by the note that is written first
    [TestCase(
        @"{ \clef treble \autoChange { <b d'>2 <d' b> } }",
        "to staff 1 <B3 D4>, to staff 0 <D4 B3>")]
    [TestCase(
        @"{ \clef treble \autoChange d' { d'4 c' e' d' } }",
        "D4, to staff 1 C4, to staff 0 E4, D4")]
    [TestCase(@"{ \clef treble \autoChange \relative { d'2 b } }", "D4, to staff 1 B3")]
    [TestCase(
        @"{ \clef treble \autoChange { \transpose c d { c'2 b } } }", "D4, C#4")]
    [TestCase(@"{ \clef treble \autoChange { d'2 \grace a8 b2 } }",
        "D4, {A3 Eighth} to staff 1 B3")]
    [TestCase(@"{ d'2 \autoChange { b4 d' } }", "D4, to staff 1 B3, to staff 0 D4")]
    public void NotesThatChooseTheirStaff(string staff, string expected)
    {
        string notes = TranslateScore(Up + staff + Down);
        Assert.That(Regex.Replace(notes, " (Whole|Half|Quarter)", ""), Does.Contain(expected));
    }

    [TestCase(Up + @"{ \autoChange { d'2 b } }" + Down, "1:32: " + NothingBefore)]
    [TestCase(
        Up + @"\with { \omit TimeSignature } { \autoChange { d'2 b } }" + Down,
        "1:62: " + NothingBefore)]
    [TestCase(
        Up + @"{ \clef treble \autoChange { d'2 b } }",
        @"1:45: this \autoChange needs two staves, but no staff is called ""down"": name it in the"
            + @" same score, as in \new Staff = ""down"" { }")]
    [TestCase(Up + @"{ \clef treble \autoChange { d'4 b } b2 }" + Down, "1:45: " + MustBeLast)]
    [TestCase(
        Up + @"{ \clef treble \autoChange { d'4 b } \autoChange { b2 } }" + Down,
        "1:45: " + MustBeLast)]
    [TestCase(
        Up + @"{ \clef treble \relative { \autoChange { d'2 b } } }" + Down, "1:57: " + Around)]
    [TestCase(
        Up + @"{ \clef treble \repeat unfold 2 { \autoChange { d'4 b } } }" + Down,
        "1:64: " + Around)]
    [TestCase(
        Up + @"{ \clef treble \autoChange { \grace b8 d'1 } }" + Down, "1:45: " + OnTwoStaves)]
    [TestCase(
        Up + @"{ \clef treble \autoChange { d'2 \afterGrace d' { b16 } } }" + Down,
        "1:45: " + OnTwoStaves)]
    [TestCase(
        Up + @"{ \clef treble \autoChange { d'2 \change Staff = ""down"" b } }" + Down,
        @"1:63: an \autoChange chooses the staff of each note in it: leave out this \change")]
    [TestCase(
        Up + @"{ \clef treble \autoChange { << { d'1 } \\ { b1 } >> } }" + Down,
        @"1:45: an \autoChange is for one voice: write one in each voice, as in << { \autoChange {"
            + @" d'4 b } } \\ { c'2 } >>")]
    [TestCase(
        Up + @"{ \clef treble \autoChange { \repeat percent 2 { d'4 b } } }" + Down,
        @"1:45: an \autoChange cannot have a \repeat percent in it: write its music out")]
    [TestCase(
        Up + @"{ \clef treble \autoChange \with { \clef alto } { d'2 b } }" + Down,
        @"1:57: an \autoChange has no \with here: write the \clef in \new Staff = ""up"" { } and"
            + @" \new Staff = ""down"" { }")]
    public void NotesThatCannotChooseTheirStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Where the other staff comes first, it is there already
    [Test]
    public void NotesThatChooseTheirStaffAfterTheOtherStaff()
    {
        string notes = TranslateScore(
            @"\new Staff = ""down"" { s1 } \new Staff = ""up"" { \autoChange { d'2 b } }");
        Assert.That(notes, Does.Contain("D4 Half, to staff 0 B3 Half"));
    }
}
