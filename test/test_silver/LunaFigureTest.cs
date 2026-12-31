using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Figured bass: numbers at a staff that are only drawn</summary>
[TestFixture]
public class LunaFigureTest : LunaTranslatorTest
{
    private const string Staff = @"\new Staff { c1 } ";

    private static readonly Regex line = new Regex(
        @"FigureLine \{\s*staff: (\d+),\s*is_under: (\w+)");
    private static readonly Regex stack = new Regex(
        @"FigureStack \{ length: Length::new\(Duration::(\w+), (\d)\)(.*?), figures: vec!\[(.*)\],"
            + @" has_lines: (\w+) \}");

    // Numbers from the top down, with their signs
    [TestCase("<6>1", "Whole 6")]
    [TestCase("<6 4>2. <5 3>4", "Half. 6 4, Quarter 5 3")]
    [TestCase("<10 _ 06>1", "Whole 10 empty 6")]
    [TestCase(
        "<6+ 5- 4!>2 <3++ 2-->",
        "Half 6 Sharp 5 Flat 4 Natural, Half 3 DoubleSharp 2 DoubleFlat")]
    [TestCase("<6+! 5!- 4+->1", "Whole 6 Natural 5 Flat 4 Natural")]
    [TestCase("<_+ 6[-]>1", "Whole empty Sharp 6 [Flat]")]
    [TestCase(@"<5/ 6\\ 4\+>1", "Whole 5 Slash 6 Backslash 4 Plus")]
    [TestCase(@"<5/+ 6-\\>1", "Whole 5 Sharp Slash 6 Flat Backslash")]
    [TestCase(@"<""t.s."" 6>1", "Whole 't.s.' 6")]
    // Brackets around some of them, before or after the other signs
    [TestCase("<[6 4] 3>1", "Whole 6 [ 4 ] 3")]
    [TestCase("<[6]+ [5-]>1", "Whole 6 Sharp [ ] 5 Flat [ ]")]
    // Silences, and lengths as everywhere else
    [TestCase("r4 <6> s2", "Quarter, Quarter 6, Half")]
    [TestCase("<6>4*2 <5>4*2/3", "Quarter*2/1 6, Quarter*2/3 5")]
    [TestCase("<6>2 <5> | %{ the end %}", "Half 6, Half 5")]
    // Lines from one figure to the next
    [TestCase(
        @"\bassFigureExtendersOn <6>2 <6\!>4 \bassFigureExtendersOff <6>",
        "Half 6 with lines, Quarter 6 again with lines, Quarter 6")]
    public void FiguresOfOneStaff(string figures, string expected)
    {
        Assert.That(
            Figures(Staff + @"\figures { " + figures + " }"), Is.EqualTo("under 0: " + expected));
    }

    // Under the staff before them, or over the first one
    [TestCase(@"\new Staff { c1 } \new FiguredBass \figuremode { <6>1 }", "under 0: Whole 6")]
    [TestCase(@"\figures { <6>1 } \new Staff { c1 }", "over 0: Whole 6")]
    [TestCase(
        @"\new Staff { c1 } \new Staff { c1 } \figures { <6>1 } \figures { <5>1 }",
        "under 1: Whole 6; under 1: Whole 5")]
    [TestCase(
        @"\new StaffGroup << \new Staff { c1 } \figures { <6>1 } \new Staff { c1 } >>",
        "under 0: Whole 6")]
    [TestCase(@"\chords { c1 } \figures { <6>1 } \new Staff { c1 }", "over 0: Whole 6")]
    [TestCase(@"\new Staff { c1 } \figures { <6>1 } \chords { c1 }", "under 0: Whole 6")]
    [TestCase(
        @"\new Staff { c1 } \addlyrics { la } \figures { <6>1 } \new Dynamics { s1 }",
        "under 0: Whole 6")]
    public void PlacesOfFigures(string staves, string expected)
    {
        Assert.That(Figures(staves), Is.EqualTo(expected));
    }

    [TestCase("<6>", "1:41: '<6>' needs a length, like <6>4: it is the first in its staff or music"
        + " block, so there is no length to repeat")]
    [TestCase("<6>1 <5>4", "1:46: this figured bass lasts longer than the music of the staves")]
    [TestCase("<6>2 | <5>", "1:46: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(
        "<>4", "1:41: there are no figures between < and >: write s4 or r4 where nothing is")]
    [TestCase(
        "<[6>1",
        "1:42: this [ needs a ] before the >: a bracket is around figures of one stack")]
    [TestCase(
        "<6]>1",
        "1:43: this ] has no [ before it: a bracket goes around figures, as in <[6 4]>4")]
    [TestCase("<[6 [5]]>1", "1:45: a [ of figures cannot be inside another one")]
    [TestCase(
        "<6+++>1", "1:43: a figure has two sharps or flats at most, as in 6++ or 6--")]
    [TestCase("<6+[+]>1", "1:44: a figure has one accidental at most, as in 6+ or 6[+]")]
    [TestCase(
        @"<6/\\>1",
        @"1:44: a figure has one of /, \\ and \+ at most, as in 6\\ or 4\+")]
    [TestCase(
        @"<""a""+>1", "1:42: words among figures have no signs: only a number does, as in 6+")]
    [TestCase(
        "<_/>1",
        "1:42: a _ is an empty row, which only has an accidental, as in <_+>4: write the other"
            + " signs at a number, as in 5/")]
    [TestCase(
        "<+>1",
        "1:42: a sign comes after its number, as in <6+>4, or after a _ without one, as in <_+>4")]
    [TestCase(
        "<1234>1",
        "1:42: a figure is a small number: write a space between two of them, as in <6 4>4")]
    [TestCase("6", "1:41: figures are between < and >, as in <6>4 or <6 4>4")]
    [TestCase("c4", "1:41: 'c'" + NotAFigure)]
    [TestCase("<6>4-.", "1:45: '-'" + NotAFigure)]
    [TestCase("{ <6>1 }", "1:41: '{'" + NotAFigure)]
    [TestCase("<6>2 { <7>2 }", "1:46: '{'" + NotAFigure)]
    [TestCase(@"\repeat unfold 2 { { <6>2 } }", "1:60: '{'" + NotAFigure)]
    [TestCase(@"\repeat unfold 2 { <6>4 } { <6>2 }", "1:67: '{'" + NotAFigure)]
    [TestCase("<6>2 , <7>2", "1:46: ','" + NotAFigure)]
    [TestCase("<6>2 2", "1:46: figures are between < and >, as in <6>4 or <6 4>4")]
    [TestCase(@"\repeat percent 2 { <6>2 }", @"1:41: figured bass has no \repeat percent" + NoKind)]
    [TestCase(@"\repeat tremolo 4 { <6>4 }", @"1:41: figured bass has no \repeat tremolo" + NoKind)]
    [TestCase(@"\repeat segno 2 { <6>2 }", @"1:41: figured bass has no \repeat segno" + NoKind)]
    [TestCase(@"\repeat volta 2 { <6>1 }", "1:41" + NoVolta)]
    [TestCase(
        @"\repeat unfold 2 { <6>1 }",
        "1:60: this figured bass lasts longer than the music of the staves")]
    [TestCase(
        @"\repeat unfold 2 { <6>2 | }",
        "1:65: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase("<6 , 4>1", "1:44: ','" + NotAFigure)]
    public void FiguresThatCannotBe(string figures, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff { c1 } \figures { " + figures + " }"),
            Is.EqualTo(expected));
    }

    private const string NotAFigure =
        " is not allowed in figured bass: write figures like <6>4, <6 4>2. or <5+ _->, with + - ! /"
        + @" \\ \+ or \! after a number, [ ] around some, words like ""t.s."", r and s for nothing,"
        + @" bar checks |, \repeat unfold 2 { <6>2 } and \bassFigureExtendersOn or"
        + @" \bassFigureExtendersOff";

    private const string NoKind =
        ": write its figures once, as they follow the repeats of the staves, or use"
        + @" \repeat unfold";

    private const string NoVolta =
        @": the staves have no \repeat volta from here to the same place, with as many passes and"
        + " the same endings: write it there too, or these figures once without it";

    [TestCase("c1 d", @"\repeat unfold 2 { <6>2 <7> }", "Half 6, Half 7, Half 6, Half 7")]
    // A length from before is the same in each pass, but lines that are on stay on
    [TestCase(
        "c1 d",
        @"<5>4 \repeat unfold 2 { <6> r8 \bassFigureExtendersOn }",
        "Quarter 5, Quarter 6, Eighth, Quarter 6 with lines, Eighth with lines")]
    [TestCase(
        "c1 d",
        @"\repeat unfold 2 { \repeat unfold 2 { <6>4 } <7>2 | }",
        "Quarter 6, Quarter 6, Half 7, Quarter 6, Quarter 6, Half 7")]
    [TestCase(
        "c1 d",
        @"\repeat unfold 2 { <6>2 } \alternative { { <7> } { <5> } }",
        "Half 6, Half 7, Half 6, Half 5")]
    // One with signs is only written once, as in the staves
    [TestCase(@"\repeat volta 2 { c1 d }", @"\repeat volta 2 { <6>1 <7> }", "Whole 6, Whole 7")]
    [TestCase(@"\repeat volta 2 { c1 d }", "<6>1 <7>", "Whole 6, Whole 7")]
    [TestCase(
        @"\repeat volta 3 { c1 } \alternative { { d1 } { e1 } }",
        @"\repeat volta 3 { <6>1 \alternative { \volta 1,2 { <7> } \volta 3 { <5> } } }",
        "Whole 6, Whole 7, Whole 5")]
    public void RepeatedFigures(string notes, string figures, string expected)
    {
        string staves =
            @"\new Staff { " + notes + @" } \new FiguredBass \figuremode { " + figures + " }";
        Assert.That(Figures(staves), Is.EqualTo("under 0: " + expected));
    }

    [TestCase(@"\repeat volta 2 { c1 d }", @"\repeat volta 3 { <6>1 <7> }")]
    [TestCase(@"\repeat volta 2 { c1 d }", @"\repeat volta 2 { <6>1 } <7>")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 } }",
        @"\repeat volta 2 { <6>1 <7> } <5>")]
    [TestCase(@"\repeat segno 2 { c1 d }", @"\repeat volta 2 { <6>1 <7> }")]
    public void RepeatThatTheStavesDoNotHave(string notes, string figures)
    {
        Assert.That(
            TranslateScore(@"\new Staff { " + notes + @" } \figures { " + figures + " }"),
            Does.EndWith(NoVolta));
    }

    private const string Place =
        @": write it after a staff of a score, as in \new Staff { c1 } \new FiguredBass"
        + @" \figuremode { <6 4>1 }, or \figures { <6 4>1 }";

    [TestCase(
        @"\figures { <6>1 }",
        @"1:12: figured bass needs a \new Staff { } that it is under, as in \new Staff { c1 }"
            + @" \figures { <6>1 }")]
    [TestCase(
        @"\new Staff { c1 } \new Dynamics { s1 } \figures { <6>1 }",
        @"1:51: figured bass is under a staff with notes: write it right after that staff, before"
            + @" this \new Dynamics")]
    [TestCase(
        @"\figures { <6>1 } \new Dynamics { s1 } \new Staff { c1 }",
        @"1:12: figured bass is at a staff with notes: write it after this \new Dynamics and the"
            + " staff after that")]
    [TestCase(
        @"\new Staff { c1 } \chords { c1 } \figures { <6>1 }",
        "1:45: figured bass is under the staff before it: write it right after that staff and its"
            + " lyrics, before these chord names")]
    [TestCase(
        @"\figures { <6>1 } \chords { c1 } \new Staff { c1 }",
        "1:30: chord names over a staff are over its figured bass too: write them before it")]
    [TestCase(
        @"\new Staff { c1 } \figures { <6>1 } \new Lyrics \lyricmode { la1 }",
        "1:48: these lyrics are under the staff before the figured bass: write them right after"
            + " that staff")]
    [TestCase(
        @"\new Lyrics \lyricmode { la1 } \figures { <6>1 } \new Staff { c1 }",
        "1:43: figured bass over a staff is over its lyrics too: write it before them")]
    [TestCase(
        @"\new Staff { c1 } \new FiguredBass { <6>1 }",
        @"1:47: a \new FiguredBass has its figures in a \figuremode, as in \new FiguredBass"
            + @" \figuremode { <6 4>4 <5+> }")]
    [TestCase(
        @"\new Staff { c1 } \figuremode { <6>1 }",
        @"1:30: a \figuremode is for a \new FiguredBass" + Place)]
    [TestCase(
        @"\new Staff { c1 \figures { <6>1 } }",
        @"1:28: \figures is not for the notes of a staff" + Place)]
    [TestCase(
        @"\new Staff { c1 } \figures <6>1",
        @"1:30: \figures has its figures in braces, as in \figures { <6 4>4 <5+> }")]
    public void PlacesWithoutFigures(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    /// <summary>Each line as its place and stacks, as in under 0: Half 6 4, Half 5</summary>
    private string Figures(string staves)
    {
        string rust = TranslateFile("score s << " + staves + " >>");
        List<string> all = new List<string>();
        string[] parts = line.Split(rust);
        // Without any it is the mistake in the score
        if (parts.Length == 1) return rust;
        for (int i = 1; i < parts.Length; i += 3)
        {
            List<string> stacks = new List<string>();
            foreach (Match match in stack.Matches(parts[i + 2])) stacks.Add(Stack(match));
            string side = parts[i + 1] == "true" ? "under " : "over ";
            all.Add(side + parts[i] + ": " + string.Join(", ", stacks));
        }
        return string.Join("; ", all);
    }

    private static string Stack(Match match)
    {
        string text = match.Groups[1].Value + (match.Groups[2].Value == "1" ? "." : "");
        text += Regex.Replace(match.Groups[3].Value, @"\.multiplied\((\d+), (\d+)\)", "*$1/$2");
        string figures = match.Groups[4].Value;
        figures = Regex.Replace(figures, @"Figure::number\((\d+)\)", "$1");
        figures = Regex.Replace(figures, @"Figure::words\(""([^""]*)""\)", "'$1'");
        figures = figures.Replace("Figure::empty()", "empty").Replace(".written_again()", " again");
        figures = Regex.Replace(
            figures, @"\.with_bracketed_accidental\(Accidental::(\w+)\)", " [$1]");
        figures = Regex.Replace(figures, @"\.with_(?:accidental|sign)\(\w+::(\w+)\)", " $1");
        figures = figures.Replace(".bracket_start()", " [").Replace(".bracket_end()", " ]");
        figures = figures.Replace(", ", " ");
        if (figures != "") text += " " + figures;
        return match.Groups[5].Value == "true" ? text + " with lines" : text;
    }
}
