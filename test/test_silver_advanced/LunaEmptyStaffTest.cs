using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Dynamics on a line of their own, and staves that are left out where they are empty
/// </summary>
[TestFixture]
public class LunaEmptyStaffTest : LunaTranslatorTest
{
    private const string Signs = "kind: StaffKind::Dynamics, " + InC;

    [TestCase(@"{ s2\p s\f }", "s Half p, s Half f")]
    [TestCase(@"{ s2\p\< s\! }", "s Half p <, s Half !")]
    [TestCase(@"= ""signs"" { s1 }", "s Whole")]
    public void DynamicsHaveALineOfTheirOwn(string dynamics, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff { c1 } \new Dynamics " + dynamics),
            Is.EqualTo(InC + "C3 Whole\n" + Signs + expected));
    }

    [Test]
    public void RestsAmongDynamicsAreSkips()
    {
        string[] both = TranslateTwo(
            @"\new Staff { c1 } \new Dynamics { r4\p r8 r\f r2 }",
            @"\new Staff { c1 } \new Dynamics { s4\p s8 s\f s2 }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [Test]
    public void AWholeBarRestIsNoDynamic()
    {
        Assert.That(
            TranslateScore(@"\new Staff { c1 } \new Dynamics { R1 }"),
            Does.Contain(@"a \new Dynamics has only skips"));
    }

    // Words there are italic, unless they say something else
    [TestCase(@"s1^""dolce""", true)]
    [TestCase(@"s1^\markup \upright ""dolce""", false)]
    public void WordsAmongDynamicsAreItalic(string music, bool isItalic)
    {
        string rust = Answer(
            @"score s << \new Staff { c1 } \new Dynamics { " + music + " } >>");
        Assert.That(rust, Does.Contain("dolce"));
        Assert.That(rust.Contains(".italic()"), Is.EqualTo(isItalic));
    }

    [TestCase(
        "c1",
        @"1:46: a \new Dynamics has only skips, as in \new Dynamics { s2\p s2\f }, not c")]
    [TestCase(
        @"s2 \clef bass s2",
        @"1:49: a \new Dynamics cannot have a \clef: write it in the music of a staff")]
    [TestCase(
        @"s1\fermata",
        @"1:48: a \new Dynamics has only dynamics, hairpins, words and pedals, not \fermata")]
    [TestCase(
        @"\new Voice { s1 }",
        @"1:46: a \new Dynamics has no voices: write its skips right in its { }")]
    [TestCase(
        @"<< { s1 } \\ { s1 } >>",
        @"1:61: a \new Dynamics has no voices: write its skips right in its { }")]
    public void DynamicsHaveNoNotes(string music, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff { c1 } \new Dynamics { " + music + " }"),
            Is.EqualTo(expected));
    }

    // A key is for the staves, and nothing in a row without lines
    [TestCase(@"\key g \major s1\p", @"s1\p")]
    [TestCase(@"s2\p \key g \major s2", @"s2\p s2")]
    public void DynamicsDoNotShowAKey(string music, string expected)
    {
        string staves = @"\new Staff { c1 } \new Dynamics { ";
        string[] both = TranslateTwo(staves + music + " }", staves + expected + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(
        @"\new Dynamics { s1\p }",
        @"1:12: a \new Dynamics needs a \new Staff { } that it is next to")]
    [TestCase(
        @"\new Staff { c1 } \new Dynamics { s1 } \addlyrics { la }",
        @"1:51: lyrics are for a staff with notes: write them right after that staff, before a"
            + @" \new Dynamics")]
    [TestCase(
        @"\chords { c1 } \new Dynamics { s1 } \new Staff { c1 }",
        @"1:27: chord names are over a staff with notes: write them after this \new Dynamics")]
    [TestCase(
        @"\new Staff { c1 } \new Dynamics \with { instrumentName = ""x"" } { s1 }",
        @"1:52: a \new Dynamics has only \RemoveEmptyStaves or \RemoveAllEmptyStaves in its \with")]
    public void DynamicsAreNextToAStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string First = @"\override VerticalAxisGroup.remove-first = ";

    // A \with around staves is for all of them, and to leave out more is stronger
    [TestCase(
        @"\new Staff \with { \RemoveEmptyStaves } { c1 } \new Staff { d1 }", "LeftOut, Kept")]
    [TestCase(@"\new Staff \with { \RemoveAllEmptyStaves } { c1 }", "LeftOutAtStartToo")]
    [TestCase(
        @"\new Staff \with { \RemoveEmptyStaves \RemoveAllEmptyStaves } { c1 }",
        "LeftOutAtStartToo")]
    [TestCase(
        @"\new PianoStaff \with { \RemoveEmptyStaves } << \new Staff { c1 } \new Dynamics { s1 }"
            + @" \new Staff { c1 } >>",
        "LeftOut, LeftOut, LeftOut")]
    [TestCase(
        @"\new StaffGroup \with { \RemoveAllEmptyStaves } << \new Staff \with {"
            + @" \RemoveEmptyStaves } { c1 } >> \new Staff { c1 }",
        "LeftOutAtStartToo, Kept")]
    // remove-first is only for a staff that is left out anyway, and the last one counts
    [TestCase(
        @"\new Staff \with { \RemoveEmptyStaves " + First + "##t } { c1 }", "LeftOutAtStartToo")]
    [TestCase(@"\new Staff \with { " + First + "##t } { c1 }", "Kept")]
    [TestCase(@"\new Staff \with { \RemoveAllEmptyStaves " + First + "##f } { c1 }", "LeftOut")]
    [TestCase(
        @"\new Staff \with { " + First + @"##f \RemoveAllEmptyStaves } { c1 }",
        "LeftOutAtStartToo")]
    [TestCase(
        @"\new Staff \with { \override VerticalAxisGroup.remove-empty = ##t } { c1 }", "LeftOut")]
    [TestCase(
        @"\new StaffGroup \with { " + First + @"##t } << \new Staff \with { \RemoveEmptyStaves } {"
            + " c1 } >>",
        "LeftOutAtStartToo")]
    [TestCase(
        @"\new StaffGroup \with { \RemoveAllEmptyStaves } << \new Staff \with { " + First
            + "##f } { c1 } >>",
        "LeftOut")]
    public void EmptyStavesMayBeLeftOut(string staves, string expected)
    {
        string rust = Answer("score s << " + staves + " >>");
        List<string> rules = new List<string>();
        foreach (Match rule in Regex.Matches(rust, @"when_empty: WhenEmpty::(\w+)"))
        {
            rules.Add(rule.Groups[1].Value);
        }
        Assert.That(string.Join(", ", rules), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff \with { \RemoveEmptyStaves = ""x"" } { c1 }",
        @"1:31: \RemoveEmptyStaves has nothing after it: write it without the =")]
    [TestCase(
        @"\new Staff \with { \override VerticalAxisGroup.remove-first = #1 } { c1 }",
        "1:31: VerticalAxisGroup.remove-first is ##t or ##f, as in"
            + @" \override VerticalAxisGroup.remove-first = ##t")]
    public void ARuleForEmptyStavesHasNoValue(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string Keep = @"\set Staff.keepAliveInterfaces = #'(";

    // Which rests keep a staff: r, R or both of them
    [TestCase(Keep + "rhythmic-grob-interface)", "EmptyRest FromHere, EmptyBarRest UntilHere")]
    [TestCase(
        Keep + " rhythmic-grob-interface\n multi-measure-rest-interface lyric-interface)",
        "EmptyRest FromHere, EmptyBarRest FromHere")]
    [TestCase(
        Keep + "note-head-interface rest-interface)", "EmptyRest FromHere, EmptyBarRest FromHere")]
    [TestCase(Keep + "note-head-interface)", "EmptyRest UntilHere, EmptyBarRest UntilHere")]
    [TestCase(
        @"\unset Staff.keepAliveInterfaces", "EmptyRest UntilHere, EmptyBarRest UntilHere")]
    public void RestsMayKeepAStaff(string setting, string expected)
    {
        string rust = Answer(@"score s << \new Staff { c'1 { " + setting + " } R1 } >>");
        List<string> changes = new List<string>();
        foreach (Match change in Regex.Matches(
            rust, @"StaffSign::(\w+), SignLook::\w+, LookSpan::(\w+)"))
        {
            changes.Add(change.Groups[1].Value + " " + change.Groups[2].Value);
        }
        Assert.That(string.Join(", ", changes), Is.EqualTo(expected), rust);
    }

    [Test]
    public void NotesAlwaysKeepAStaff()
    {
        Assert.That(
            TranslateScore(@"\new Staff { c'1 " + Keep + "rest-interface) R1 }"),
            Is.EqualTo(
                "1:29: a staff always stays where it has notes: write note-head-interface or"
                    + " rhythmic-grob-interface too in these keepAliveInterfaces"));
    }
}
