using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Staves that show strings and frets</summary>
[TestFixture]
public class LunaTabTest : LunaTranslatorTest
{
    private static readonly Regex fret = new Regex(@"\.with_note_fret\((\d+), (\d+), (\d+)\)");

    /// <summary>The string and the fret of each note, as in 5/3, in the order they are found
    /// </summary>
    private string Frets(string staves)
    {
        string rust = Answer("score s << " + staves + " >>");
        List<string> all = new List<string>();
        foreach (Match match in fret.Matches(rust))
        {
            all.Add(match.Groups[2].Value + "/" + match.Groups[3].Value);
        }
        return string.Join(" ", all);
    }

    // The highest string that has the note
    [TestCase("e,4 a, d g", "6/0 5/0 4/0 3/0")]
    [TestCase("b4 e' c' e''", "2/0 1/0 2/1 1/12")]
    // A written string counts, but only for its own note
    [TestCase(@"e'4\2 e'\3 e' e'", "2/5 3/9 1/0 1/0")]
    // In a chord the written ones come first, and then the others from the highest one down
    [TestCase("<c e g c' e'>1", "1/0 2/1 3/0 4/2 5/3")]
    [TestCase(@"<c e\5>1", "5/7 6/8")]
    [TestCase(@"<c\5 e\4>1", "5/3 4/2")]
    // An open string is one that no finger is on
    [TestCase("b4-0 e'-0 e'-1 g", "2/0 1/0 1/0 3/0")]
    // The small notes too
    [TestCase(@"\grace d8 c4 \afterGrace e4 { f16 } g2", "4/0 5/3 4/3 4/2 3/0")]
    public void EachNoteHasAString(string notes, string expected)
    {
        Assert.That(Frets(@"\new TabStaff { " + notes + " }"), Is.EqualTo(expected));
    }

    // Frets under the lowest one are not used, except for open strings when these are allowed
    [TestCase(@"\set TabStaff.minimumFret = #5 c4 e g c'", "6/8 5/7 3/0 3/5")]
    [TestCase(
        @"\set TabStaff.minimumFret = #5 \set TabStaff.restrainOpenStrings = ##t g4 c' e' g",
        "4/5 3/5 2/5 4/5")]
    [TestCase(@"c'4 \set TabStaff.minimumFret = #5 c' c' c'", "2/1 3/5 3/5 3/5")]
    [TestCase(
        @"\set TabStaff.restrainOpenStrings = ##t \set TabStaff.minimumFret = #1 g4"
            + @" \set TabStaff.restrainOpenStrings = ##f g g g",
        "4/5 3/0 3/0 3/0")]
    public void SettingsCountFromWhereTheyAre(string notes, string expected)
    {
        Assert.That(Frets(@"\new TabStaff { " + notes + " }"), Is.EqualTo(expected));
    }

    [TestCase("stringTunings = #bass-tuning", "e,,4 a,, d, g,", "4/0 3/0 2/0 1/0")]
    [TestCase("stringTunings = #guitar-drop-d-tuning", "d,4 e, a, d", "6/0 6/2 5/0 4/0")]
    [TestCase("stringTunings = #ukulele-tuning", "c'4 e' g' a'", "3/0 2/0 2/3 1/0")]
    [TestCase("stringTunings = #violin-tuning", "g4 d' a' e''", "4/0 3/0 2/0 1/0")]
    [TestCase(@"stringTunings = \stringTuning <g, d a d'>", "g,4 e a f'", "4/0 3/2 2/0 1/3")]
    // The first string is the lowest line, also when it is not the lowest note
    [TestCase(@"stringTunings = \stringTuning <g' c' e' a'>", "c'4 e' a'", "3/0 2/0 1/0")]
    [TestCase(@"stringTunings = \stringTuning < bes, >", "c4 bes,", "1/2 1/0")]
    [TestCase("minimumFret = #5", "c4 e a c'", "6/8 5/7 4/7 3/5")]
    [TestCase("minimumFret = #5 restrainOpenStrings = ##t", "g4 c' e' g'", "4/5 3/5 2/5 2/8")]
    public void OptionsOfTheStaff(string options, string notes, string expected)
    {
        Assert.That(
            Frets(@"\new TabStaff \with { " + options + " } { " + notes + " }"),
            Is.EqualTo(expected));
    }

    // The same music has frets of its own on each staff, and none on one with usual notes
    [Test]
    public void SameMusicOnSeveralStaves()
    {
        string rust = Answer(
            @"music it { c4 e g c' } score s << \new Staff { \it } \new TabStaff { \it }"
                + @" \new TabStaff \with { stringTunings = #guitar-dadgad-tuning } { \it } >>");
        List<string> all = new List<string>();
        foreach (Match match in fret.Matches(rust))
        {
            all.Add(match.Groups[2].Value + "/" + match.Groups[3].Value);
        }
        Assert.That(
            string.Join(" ", all), Is.EqualTo("5/3 4/2 3/0 2/1 5/3 4/2 3/0 2/3"));
    }

    [TestCase(
        @"\new TabStaff { c4\1 }",
        "1:28: C3 is too low for string 1, which is E4")]
    [TestCase(
        @"\new TabStaff { c4\7 }", "1:28: there is no string 7: this staff has 6")]
    [TestCase(
        @"\new TabStaff { <c\5 d\5>4 }", "1:28: two notes of this chord are on string 5")]
    [TestCase(
        @"\new TabStaff { c,4 }",
        @"1:28: C2 is too low for this staff, whose lowest string is E2: \with { stringTunings ="
            + " #bass-tuning } has lower ones")]
    [TestCase(
        @"\new TabStaff { <e, f, g,>4 }",
        @"1:28: no free string has F2 near the other notes of this chord: write the strings"
            + @" yourself, as in <c\5 e\4>4")]
    [TestCase(
        @"\new TabStaff { cih4 }", "1:28: there is no fret for the quarter tone C half sharp 3")]
    [TestCase(
        @"\new TabStaff { \clef bass c4 }",
        @"1:28: a \new TabStaff has only a \clef tab, which it has by itself: leave this one out")]
    [TestCase(
        @"\new Staff { \clef tab c4 }", @"1:25: a \clef tab is only for a \new TabStaff")]
    [TestCase(
        @"\new Staff { c4 \set TabStaff.minimumFret = #5 c4 }",
        @"1:28: this is only for a \new TabStaff, which shows the frets")]
    [TestCase(
        @"\new Staff \with { minimumFret = #5 } { c4 }",
        @"1:31: only a \new TabStaff or a \new FretBoards has a minimumFret")]
    [TestCase(
        @"\new TabStaff \with { minimumFret = ""5"" } { c4 }",
        "1:34: minimumFret needs the number of a fret, as in minimumFret = #5")]
    [TestCase(
        @"\new TabStaff \with { restrainOpenStrings = #5 } { c4 }",
        "1:34: restrainOpenStrings needs ##t or ##f, as in restrainOpenStrings = ##t")]
    public void StavesThatCannotBeRead(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase("c4", "Tab(6)")]
    [TestCase(@"\tabFullNotation c4", "FullTab(6)")]
    [TestCase(@"\time 3/4 \tabFullNotation c2.", "FullTab(6)")]
    [TestCase(@"<< { \tabFullNotation c4 } \\ { e4 } >>", "FullTab(6)")]
    // Where ties cannot be seen they may go to another string
    [TestCase(@"e'4\2~ e'", "Tab(6)")]
    [TestCase(@"\tabFullNotation e'4\2~ e'\2 <c e>~ <c g>", "FullTab(6)")]
    public void FullNotation(string notes, string expected)
    {
        Assert.That(
            Answer(@"score s << \new TabStaff { " + notes + " } >>"),
            Does.Contain("kind: StaffKind::" + expected + ","));
    }

    private const string TwoStrings =
        "this ~ goes from string 2 to string 1: write the same one at both notes, as in"
            + @" e'4\2~ e'\2";

    [TestCase(@"\tabFullNotation e'4\2~ e'", "1:50: " + TwoStrings)]
    [TestCase(@"\tabFullNotation << { e'4\2~ e' } \\ { c2 } >>", "1:55: " + TwoStrings)]
    [TestCase(
        @"c4 \tabFullNotation d",
        @"1:31: a \tabFullNotation is for the whole staff here: write it before the first note")]
    public void FullNotationThatCannotBeRead(string notes, string expected)
    {
        Assert.That(
            TranslateScore(@"\new TabStaff { " + notes + " }"), Is.EqualTo(expected));
    }

    [Test]
    public void UsualStaffHasNoFullNotation()
    {
        Assert.That(
            TranslateScore(@"\new Staff { \tabFullNotation c4 }"),
            Is.EqualTo(@"1:25: this is only for a \new TabStaff, which shows the frets"));
    }

    [Test]
    public void UnknownTuning()
    {
        Assert.That(
            TranslateScore(@"\new TabStaff \with { stringTunings = #harp-tuning } { c4 }"),
            Does.StartWith("1:34: stringTunings needs the name of a tuning, as in stringTunings ="
                + @" #bass-tuning, or its notes, as in stringTunings = \stringTuning <c g d' a'>:"
                + " there are also #banjo-c-tuning, "));
    }
}
