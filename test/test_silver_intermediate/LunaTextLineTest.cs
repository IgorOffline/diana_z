using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>The words and the line of a \startTextSpan, by \override TextSpanner.dash-period and
/// the like, also for all staves of a score</summary>
[TestFixture]
public class LunaTextLineTest : LunaTranslatorTest
{
    private const string Line = @" c4\startTextSpan d\stopTextSpan";
    private const string Words = @"\override TextSpanner.bound-details.left.text = ";

    private static readonly Regex look = new Regex(
        @"\.words_line_start\((""[^""]*"")\)|\.with_words_line_text\(vec!\[(.*?)\]\)"
        + @"|\.with_words_line_look\(LineLook \{ (.*?), \.\.LineLook::default\(\) \}\)"
        + @"|\.with_words_(line_style)\(LineStyle::(\w+)\)");

    /// <summary>What each line has of these, or the mistake in the music</summary>
    private static string Lines(string rust)
    {
        if (!rust.Contains("Event::")) return rust;
        string all = "";
        foreach (Match match in look.Matches(rust))
        {
            if (match.Groups[1].Success) all += (all == "" ? "" : "; ") + match.Groups[1].Value;
            else if (match.Groups[4].Success) all += " " + match.Groups[5].Value;
            else all += " " + match.Groups[2].Value + match.Groups[3].Value;
        }
        return all;
    }

    private string ScoreInRust(string staves)
    {
        return TranslateFile("score s << " + staves + " >>");
    }

    private string MusicLines(string music)
    {
        return Lines(TranslateFile("music m { " + music + " }"));
    }

    [TestCase("", @"""""")]
    [TestCase(Words + @"""rit.""", @"""rit.""")]
    [TestCase(Words + @"#""rit.""", @"""rit.""")]
    [TestCase(Words + @"""""", @"""""")]
    [TestCase(Words + @"\markup \bold rit.", @""""" TextPart::new(""rit."").bold().italic()")]
    [TestCase(
        Words + @"\markup rit. \override TextSpanner.font-shape = #'upright",
        @""""" TextPart::new(""rit."")")]
    [TestCase(
        Words + @"""rit."" \override TextSpanner.font-shape = #'upright",
        @""""" TextPart::new(""rit."")")]
    public void WordsForAllLines(string setting, string expected)
    {
        Assert.That(MusicLines(setting + Line), Is.EqualTo(expected));
    }

    // Those of a \tweak count more
    [TestCase(
        Words + @"""rit."" c4\tweak bound-details.left.text ""acc."" \startTextSpan d\stopTextSpan",
        @"""acc.""")]
    [TestCase(@"\once " + Words + @"""rit.""" + Line + Line, @"""rit.""; """"")]
    [TestCase(
        Words + @"""rit.""" + Line + @" \revert TextSpanner.bound-details.left.text" + Line,
        @"""rit.""; """"")]
    public void WordsForSomeLines(string music, string expected)
    {
        Assert.That(MusicLines(music), Is.EqualTo(expected));
    }

    [TestCase("dash-period = #1", "period: 100")]
    [TestCase("dash-period = #-1", "period: -100")]
    [TestCase("dash-fraction = #0.5", "fraction: 50")]
    [TestCase("font-size = #-5", "size: -500")]
    [TestCase("bound-details.left.padding = #1", "start_padding: 100")]
    [TestCase("bound-details.right.padding = #-1", "end_padding: -100")]
    [TestCase("staff-padding = #3", "staff_padding: Some(300)")]
    [TestCase("bound-details.left.stencil-align-dir-y = #CENTER", "is_centered: true")]
    [TestCase("style = #'line", "Solid")]
    public void LookOfLines(string setting, string expected)
    {
        Assert.That(
            MusicLines(@"\override TextSpanner." + setting + Line),
            Is.EqualTo(@""""" " + expected));
    }

    [TestCase("dash-period = #3")]
    [TestCase("dash-fraction = #0.2")]
    [TestCase("font-size = #0")]
    public void UsualLook(string setting)
    {
        string music = @"\override TextSpanner." + setting + Line;
        Assert.That(MusicLines(music), Is.EqualTo(@""""""));
    }

    [TestCase(
        "dash-fraction = #2",
        "1:11: this is how much of a line is dashes, from 0 to 1, and the rest is between them, as"
            + @" in \override TextSpanner.dash-fraction = #0.5")]
    [TestCase(
        "font-shape = #'bold",
        "1:11: these words are #'italic or #'upright, as in \\override TextSpanner.font-shape ="
            + " #'upright")]
    [TestCase(
        "bound-details.left.stencil-align-dir-y = #UP",
        "1:11: only the middle of the words can be at their line, as in \\override"
            + " TextSpanner.bound-details.left.stencil-align-dir-y = #CENTER")]
    [TestCase(
        "bound-details.left.text = #1",
        "1:11: the words of a line are between quotes, as in \\override"
            + " TextSpanner.bound-details.left.text = \"rit.\"")]
    public void MistakesInLooks(string setting, string expected)
    {
        Assert.That(
            MusicLines(@"\override TextSpanner." + setting + " c4"), Is.EqualTo(expected));
    }

    private const string Staff = @"\new Staff {" + Line + " } ";
    private const string Fraction = @"\override Score.TextSpanner.dash-fraction = #0.5 ";

    // Those of a voice count more, one by one
    [TestCase(Fraction + Staff, @""""" fraction: 50")]
    [TestCase(Staff + Staff + Fraction, @""""" fraction: 50; """" fraction: 50")]
    [TestCase(
        @"\new PianoStaff << " + Staff + Staff + Fraction + ">>",
        @""""" fraction: 50; """" fraction: 50")]
    [TestCase(@"\new ChoirStaff << " + Fraction + Staff + ">>", @""""" fraction: 50")]
    [TestCase(
        @"\new Staff { \override TextSpanner.dash-fraction = #1 \override TextSpanner.dash-period"
            + " = #1" + Line + " } " + Fraction,
        @""""" period: 100, fraction: 100")]
    [TestCase(
        Staff + @"\override Score.TextSpanner.bound-details.left.text = \markup \bold a ",
        @""""" TextPart::new(""a"").bold().italic()")]
    public void LookForAllStaves(string staves, string expected)
    {
        Assert.That(Lines(ScoreInRust(staves)), Is.EqualTo(expected));
    }

    private const string TwoStaves = @"\new Staff { c1 } \new Staff { d1 } ";

    [TestCase(@"\accidentalStyle modern-cautionary", "with_accidental_style")]
    [TestCase(@"\override Score.TimeSignature.style = #'()", "with_numeric_times")]
    [TestCase(@"\override Score.BarNumber.break-visibility = #all-visible", "with_staff_sign")]
    public void SettingsAfterTheStavesAreInTheFirst(string setting, string expected)
    {
        string rust = ScoreInRust(TwoStaves + setting);
        Assert.That(Regex.Matches(rust, expected), Is.Not.Empty);
        int second = rust.LastIndexOf("Staff {");
        Assert.That(rust.IndexOf(expected, second), Is.EqualTo(-1));
    }

    [TestCase(
        TwoStaves + @"\override TextSpanner.dash-period = #1",
        @"1:48: between the staves there can only be settings for all of them, as in \override"
            + " Score.TextSpanner.dash-period = #1: write this one in the music of its staff")]
    [TestCase(
        TwoStaves + @"\once " + Fraction,
        @"1:48: a \once between the staves is only for what starts with the music: write it in"
            + @" front of its note, without the Score., or leave out the \once for all of the"
            + " score")]
    [TestCase(
        @"\new Staff { " + Fraction + "c1 }",
        "1:25: this is for the voices of all staves: write it between the staves, as in score s <<"
            + @" \new Staff { c'1 } \override Score.TextSpanner.dash-period = #1 >>, or"
            + " TextSpanner.dash-fraction for only this voice")]
    [TestCase(
        @"\new PianoStaff << " + TwoStaves + @"\accidentalStyle modern >>",
        @"1:67: an \accidentalStyle here is only for the first staff, and that has to be before it,"
            + " not in a group: write one at the start of each staff that it is for")]
    public void MistakesBetweenStaves(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string Chords = @"\new ChordNames \chordmode { c1:maj7 } \new Staff { c1 } ";

    [TestCase("", "with_raised(ChordSign::MajorSeventh))")]
    [TestCase(
        @"\set Score.majorSevenSymbol = \markup { maj7 }", @"with_raised_words(""maj7""))")]
    [TestCase(@"\set Score.majorSevenSymbol = ""j7""", @"with_raised_words(""j7""))")]
    [TestCase(
        @"\override Score.ChordName.font-size = #0",
        "with_raised(ChordSign::MajorSeventh).with_size(-150))")]
    [TestCase(
        @"\override Score.ChordName.font-family = #'serif",
        "with_raised(ChordSign::MajorSeventh))")]
    public void LookOfChordNames(string setting, string expected)
    {
        Assert.That(ScoreInRust(Chords + setting), Does.Contain(expected));
    }

    private const string ForChords = "this is for the names of all chords: write it between the"
        + @" staves, as in score s << \new ChordNames \chordmode { c1 } \new Staff { c'1 }"
        + @" \override Score.ChordName.font-size = #0 >>";

    [TestCase(@"\new Staff { \override Score.ChordName.font-size = #0 c1 }", "1:25: " + ForChords)]
    [TestCase(@"\new Staff { \set Score.majorSevenSymbol = ""a"" c1 }", "1:25: " + ForChords)]
    [TestCase(
        Chords + @"\set Score.majorSevenSymbol = \markup \bold a",
        "1:99: only plain words are supported for a major seventh, as in \\set"
            + " Score.majorSevenSymbol = \"maj7\"")]
    public void MistakesInTheLookOfChordNames(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
