using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Diana.Test;

/// <summary>Braces and brackets of pianos and groups, by systemStartDelimiter</summary>
[TestFixture]
public class LunaGroupSignTest : LunaTranslatorTest
{
    const string Staves = @" << \new Staff { c1 } \new Staff { c1 } >>";
    const string Brace = @" \with { systemStartDelimiter = #'SystemStartBrace }";
    const string Bracket = @" \with { systemStartDelimiter = #'SystemStartBracket }";
    const string Removed = @" \with { \remove System_start_delimiter_engraver }";

    [TestCase(@"\new PianoStaff" + Staves, "Brace")]
    [TestCase(@"\new GrandStaff" + Staves, "Brace")]
    [TestCase(@"\new StaffGroup" + Staves, "Bracket")]
    [TestCase(@"\new ChoirStaff" + Brace + Staves, "Brace")]
    [TestCase(@"\new PianoStaff" + Bracket + Staves, "Bracket")]
    [TestCase(@"\new StaffGroup" + Removed + Staves, "Nothing")]
    [TestCase(@"\new StaffGroup \with { \remove ""System_start_delimiter_engraver"" }" + Staves,
        "Nothing")]
    [TestCase(@"\new StaffGroup \with { systemStartDelimiter = #'SystemStartBar }" + Staves,
        "Nothing")]
    [TestCase(@"\new StaffGroup" + Removed + @" << \new StaffGroup" + Brace + Staves + " >>",
        "Nothing Brace")]
    public void Signs(string group, string expected)
    {
        string rust = Answer("score s << " + group + " >>");
        List<string> signs = new List<string>();
        foreach (Match match in Regex.Matches(rust, @"sign: GroupSign::(\w+)"))
        {
            signs.Add(match.Groups[1].Value);
        }
        Assert.That(string.Join(" ", signs), Is.EqualTo(expected));
    }

    const string ThreeKinds = "what is in front of a group is a brace with #'SystemStartBrace, a"
        + " bracket with #'SystemStartBracket or only a line with #'SystemStartBar, as in"
        + " systemStartDelimiter = #'SystemStartBrace";

    [TestCase(@"\new StaffGroup \with { systemStartDelimiter = #'SystemStartSquare }" + Staves,
        "1:36: " + ThreeKinds)]
    [TestCase(@"\new StaffGroup \with { systemStartDelimiter = ""a"" }" + Staves,
        "1:36: " + ThreeKinds)]
    [TestCase(@"\new StaffGroup \with { \remove Bar_engraver }" + Staves,
        @"1:36: only \remove System_start_delimiter_engraver is supported in a \with, for a group"
            + " without a brace or bracket")]
    [TestCase(@"\new Staff" + Brace + " { c1 }",
        "1:31: systemStartDelimiter is for a group of staves: write it in the \\with of a \\new"
            + " StaffGroup or the like")]
    [TestCase(@"\new Staff" + Removed + " { c1 }",
        "1:31: this \\remove is for a group of staves: write it in the \\with of a \\new"
            + " StaffGroup or the like")]
    public void Mistakes(string staves, string expected)
    {
        Assert.That(Answer("score s << " + staves + " >>"), Is.EqualTo(expected));
    }
}
