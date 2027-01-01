using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Signs at other places than usual, by \override TextScript.extra-offset and the like,
/// and how the lines after words and the ends of hairpins look</summary>
[TestFixture]
public class LunaSignLookTest : LunaTranslatorTest
{
    private const string Paddings =
        "1:11: this padding is how far words are from the staff at least, in spaces between staff"
        + @" lines, as in \override TextScript.padding = #2, and at most 100 of them";

    private const string Offsets = "1:11: an extra-offset is how far to the right and how far up,"
        + @" in spaces between staff lines, as in \override TextScript.extra-offset ="
        + " #'(1 . -0.5), and at most 1000 of them";

    private const string Alignments = "1:11: a rehearsal mark starts at its barline with #LEFT,"
        + " ends there with #RIGHT, or has it in the middle with #CENTER, as in \\override"
        + " Score.RehearsalMark.self-alignment-X = #LEFT";

    static readonly Regex look = new Regex(
        @"\.with_(?:offset\(Omission::(\w+), |(mark)_offset\()"
        + @"SignOffset \{ right: (-?\d+), up: (-?\d+) \}"
        + @"|\.with_(mark)_(?:side|line)\(Mark(?:Side|Line)::(\w+)\)"
        + @"|\.at_(side)\(MarkSide::(\w+)\)|\.with_(end_mark)\(EndMark::new\(Mark::(\w+)"
        + @"|\.with_(\w+)_line_style\(LineStyle::(\w+)\)|\.with_(hairpin_over_barline)\(\)");

    /// <summary>What each note or rest has of these, or - for none, or the mistake in the music
    /// </summary>
    static string Looks(string rust)
    {
        if (!rust.Contains("Event::")) return rust;
        List<string> all = new List<string>();
        // A silence inside of a note has what comes later
        string[] events = Regex.Split(rust, @"(?<!with_later\()Event::");
        for (int i = 1; i < events.Length; i++)
        {
            List<string> one = new List<string>();
            foreach (Match match in look.Matches(events[i]))
            {
                List<string> words = new List<string>();
                for (int group = 1; group < match.Groups.Count; group++)
                {
                    if (match.Groups[group].Success) words.Add(match.Groups[group].Value);
                }
                one.Add(string.Join(" ", words));
            }
            all.Add(one.Count == 0 ? "-" : string.Join(" + ", one));
        }
        return string.Join(", ", all);
    }

    [TestCase(
        @"\override TextScript.extra-offset = #'(1 . -0.5) c4^""a"" d e_""b"""
            + @" \revert TextScript.extra-offset f^""c""",
        "TextScript 100 -50, -, TextScript 100 -50, -")]
    [TestCase(
        @"\once \override TextScript.extra-offset = #'( .25 . +2. ) c4^""a"" d^""b""",
        "TextScript 25 200, -")]
    [TestCase(
        @"\once \override TextScript.extra-offset = #'(1 . 1) c4 d^""b""", "-, -",
        Description = "only for the next note, which has none")]
    [TestCase(@"\override Voice.Script #'extra-offset = #'(0 . 1) c4-. d", "Script 0 100, -")]
    [TestCase(@"\override Rest.extra-offset = #'(0 . 1) c4 r2 r4 R1", "-, Rest 0 100,"
        + " Rest 0 100, -")]
    [TestCase(
        @"\override DynamicText.extra-offset = #'(1 . 0) \override Hairpin.extra-offset = #'(0 . 1)"
            + @" c4\p\< d\!",
        "DynamicText 100 0 + Hairpin 0 100, -")]
    [TestCase(
        @"\override TupletNumber.extra-offset = #'(0 . 1) \tuplet 3/2 { c4 d e } f2",
        "TupletNumber 0 100, TupletNumber 0 100, TupletNumber 0 100, -")]
    [TestCase(@"\override Fingering.extra-offset = #'(0 . 0) c4-1", "-")]
    [TestCase(
        @"\override TextScript.extra-offset = #'(1 . 0) << { c'4^""a"" } \\ { e4_""b"" } >>"
            + @" g^""c""",
        "-, -, TextScript 100 0", Description = "other voices have their own")]
    // A \once is not for what comes while the note goes on
    [TestCase(
        @"\override DynamicText.extra-offset = #'(1 . 0) \after 4 \f c2", "DynamicText 100 0")]
    [TestCase(@"\once \override DynamicText.extra-offset = #'(1 . 0) \after 4 \f c2", "-")]
    [TestCase(
        @"\override Slur.extra-offset = #'(1 . 0) \grace c8 d4( e)", "-, Slur 100 0, -")]
    public void SignsAtOtherPlaces(string music, string expected)
    {
        Assert.That(Looks(TranslateFile("music m { " + music + " }")), Is.EqualTo(expected));
    }

    // How far words are from the staff at least; notes without words have none
    [TestCase(@"\override TextScript.padding = #2 c4^""a"" d", 200)]
    [TestCase(@"\override Voice.TextScript #'padding = #2.5 c4 d_""a""", 250)]
    [TestCase(@"\once \override TextScript.padding = #.7 s4_""a"" d^""b""", 70)]
    public void RoomBetweenWordsAndTheStaff(string music, int expected)
    {
        string[] parts = TranslateFile("music m { " + music + " }").Split(".with_words_padding(");
        Assert.That(parts.Length, Is.EqualTo(2));
        Assert.That(parts[1], Does.StartWith(expected + ")"));
    }

    // The length that every hairpin has at least, in hundredths; - for one that is as usual
    [TestCase(@"\override Hairpin.minimum-length = #8 c4\< d\! e\> f\!", "800 800")]
    [TestCase(@"\once \override Hairpin.minimum-length = #2.5 c4\< d\! e\> f\!", "250 -")]
    [TestCase(@"\override Hairpin.minimum-length = #8 c4\< d\!"
        + @" \revert Hairpin.minimum-length e\> f\!", "800 -")]
    [TestCase(@"\override Hairpin.minimum-length = #8 \after 8 \< c4 d\!", "800")]
    // A voice's own length comes before that of the staff
    [TestCase(@"\override Staff.Hairpin.minimum-length = #8 \override Hairpin.minimum-length = #4"
        + @" c4\< d\! \revert Hairpin.minimum-length e\> f\!", "400 800")]
    [TestCase(@"\override Staff.Hairpin.minimum-length = #8 << { c''4\< d''\! } \\ { a4\> b\! } >>",
        "800 800")]
    [TestCase(@"\override Hairpin.minimum-length = #8 << { c''4\< d''\! } \\ { a4\> b\! } >>",
        "- -")]
    public void LengthsOfHairpins(string music, string expected)
    {
        string[] parts = TranslateFile("music m { " + music + " }").Split("Event::");
        List<string> lengths = new List<string>();
        for (int i = 1; i < parts.Length; i++)
        {
            if (!parts[i].Contains(".hairpin_start(")) continue;
            string[] words = parts[i].Split(".with_hairpin_length(");
            lengths.Add(words.Length > 1 ? words[1].Split(')')[0] : "-");
        }
        Assert.That(string.Join(" ", lengths), Is.EqualTo(expected));
    }

    // In hundredths of the usual length; a rest has no stem
    [TestCase(@"\override Stem.length-fraction = #0.4 c4 r \revert Stem.length-fraction d", 40)]
    [TestCase(@"\once \override Stem.length-fraction = #1.5 <c e>4 d", 150)]
    public void LongerAndShorterStems(string music, int expected)
    {
        string[] parts = TranslateFile("music m { " + music + " }").Split(".with_stem_length(");
        Assert.That(parts.Length, Is.EqualTo(2));
        Assert.That(parts[1], Does.StartWith(expected + ")"));
    }

    [TestCase("#0")]
    [TestCase("#20")]
    [TestCase("##f")]
    public void WrongLengthsOfStems(string value)
    {
        string music = @"\override Stem.length-fraction = " + value + " c4";
        Assert.That(
            TranslateMusic(music),
            Is.EqualTo("1:11: this is how long stems are next to the usual ones, from 0.1 to 10"
                + @" times, as in \override Stem.length-fraction = #0.4"));
    }

    // Only what starts at the note is moved
    [TestCase(@"\override DynamicLineSpanner.padding = #1.2 c4\p d", "120")]
    [TestCase(@"\override DynamicLineSpanner.padding = #1.2 c4\< d\!", "120")]
    [TestCase(@"\override DynamicLineSpanner.padding = #-1 c4\cresc d\!", "0")]
    [TestCase(@"\override Staff.DynamicLineSpanner.padding = #3 c4\p d", "300")]
    [TestCase(@"\once \override DynamicLineSpanner.padding = #3 c4\p d\f", "300")]
    public void RoomBetweenDynamicsAndTheStaff(string music, string expected)
    {
        string[] parts = TranslateFile("music m { " + music + " }").Split(".with_dynamic_padding(");
        Assert.That(parts.Length, Is.EqualTo(2));
        Assert.That(parts[1], Does.StartWith(expected + ")"));
    }

    const string ForTheStaff =
        @"this is for all voices of the staff: write it before they start and without a \once, or"
        + " Hairpin.minimum-length for only this voice";

    [TestCase(@"<< { \override Staff.Hairpin.minimum-length = #8 c''4 } \\ { a4 } >>",
        "1:16: " + ForTheStaff)]
    [TestCase(@"\once \override Staff.Hairpin.minimum-length = #8 c4", "1:11: " + ForTheStaff)]
    [TestCase(@"\override Hairpin.minimum-length = #200 c4",
        "1:11: this is how long hairpins are at least, in spaces between staff lines, as in"
        + @" \override Hairpin.minimum-length = #8, and at most 100 of them")]
    [TestCase(@"\override DynamicLineSpanner.padding = #UP c4",
        "1:11: this padding is how far dynamics are from the staff and its notes, in spaces between"
        + @" staff lines, as in \override DynamicLineSpanner.padding = #2, and at most 100 of"
        + " them")]
    [TestCase(@"\override Hairpin.minimum-length = #8 \grace { c16\< d } c4\!",
        "1:11: grace notes after this Hairpin.minimum-length are not supported yet: write"
        + @" \revert Hairpin.minimum-length before them")]
    public void WrongRoomForDynamics(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.Contain(expected));
    }

    [TestCase(@"\override TextScript.padding = #-1 c4^""a""")]
    [TestCase(@"\override TextScript.padding = #2 c4 \revert TextScript.padding c^""a""")]
    public void NoMoreRoomThanUsual(string music)
    {
        string translated = TranslateFile("music m { " + music + " }");
        Assert.That(translated, Does.Contain("Event::"));
        Assert.That(translated, Does.Not.Contain("with_words_padding"));
    }

    [TestCase(
        @"\override TextSpanner.style = #'none"
            + @" c4\tweak bound-details.left.text ""rit."" \startTextSpan d\stopTextSpan",
        "words Hidden, -")]
    [TestCase(
        @"\once \override TextSpanner.style = #'line"
            + @" c4\tweak bound-details.left.text ""rit."" \startTextSpan d\stopTextSpan",
        "words Solid, -")]
    [TestCase(@"\override DynamicTextSpanner.style = #'none c4\cresc d\!", "hairpin Hidden, -")]
    [TestCase(@"\override DynamicTextSpanner.style = #'line c4\dim d\!", "hairpin Solid, -")]
    [TestCase(@"\override DynamicTextSpanner.style = #'dashed-line c4\cresc d\!", "-, -")]
    [TestCase(@"\override DynamicTextSpanner.style = #'none c4\< d\!", "-, -")]
    [TestCase(
        @"\override Hairpin.to-barline = ##f c4\< d\! \revert Hairpin.to-barline e\< f\!",
        "hairpin_over_barline, -, -, -")]
    [TestCase(@"\override Hairpin.to-barline = ##t c4\< d\!", "-, -")]
    [TestCase(@"\override Hairpin.to-barline = ##f c4\cresc d\!", "-, -")]
    public void LinesAndHairpins(string music, string expected)
    {
        Assert.That(Looks(TranslateFile("music m { " + music + " }")), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff { c'1 \once \override Score.RehearsalMark.self-alignment-X = #LEFT"
            + @" \mark ""a"" d' \mark ""b"" e' }",
        "-, mark Right, -")]
    [TestCase(
        @"\new Staff { \override Score.RehearsalMark.self-alignment-X = #RIGHT c'1 \mark ""a"" d'"
            + @" \revert Score.RehearsalMark.self-alignment-X e' \mark ""b"" f' }",
        "-, mark Left, -, -")]
    // Also after the mark, when it is at the same time, and in any staff
    [TestCase(
        @"\new Staff { c'1 \mark ""a"" \override Score.RehearsalMark.extra-offset = #'(1 . 2) d' }",
        "-, mark 100 200")]
    [TestCase(
        @"\new Staff { c'1 \once \override Score.RehearsalMark.self-alignment-X = #1 d' }"
            + @" \new Staff { c'1 \mark ""a"" d' }",
        "-, -, -, mark Left")]
    // A \once is only for a mark at its own time
    [TestCase(
        @"\new Staff { \once \override Score.RehearsalMark.self-alignment-X = #LEFT c'1"
            + @" \mark ""a"" d' }",
        "-, -")]
    [TestCase(
        @"\new Staff { \override Score.RehearsalMark.self-alignment-X = #LEFT c'1 \once"
            + @" \override Score.RehearsalMark.self-alignment-X = #CENTER \mark ""a"" d'"
            + @" \mark ""b"" e' }",
        "-, mark Middle, mark Right")]
    // Between two lines: at the start of the second one, at the end of the first one, or at both
    [TestCase(
        Visibility + @"#begin-of-line-invisible \mark ""a"" c'1 \break"
            + @" \revert Score.RehearsalMark.break-visibility \mark ""b"" d' }",
        "mark Last, -")]
    [TestCase(Visibility + @"##(#t #t #f) \mark ""a"" c'1 }", "mark Last")]
    [TestCase(Visibility + @"#all-visible \mark ""a"" c'1 }", "mark Both")]
    [TestCase(Visibility + @"##( #t #t #t ) \mark ""a"" c'1 }", "mark Both")]
    [TestCase(Visibility + @"#end-of-line-invisible \mark ""a"" c'1 }", "-")]
    [TestCase(Visibility + @"##(#f #t #t) \mark ""a"" c'1 }", "-")]
    // After the last note, in any staff and in any voice
    [TestCase(@"\new Staff { c'1 \mark ""a"" \bar ""|."" }", "end_mark Words")]
    [TestCase(@"\new Staff { \mark 3 c'1 \mark \default }", "end_mark Number")]
    [TestCase(@"\new Staff { c'1 d' } \new Staff { c'1 d' \mark ""a"" }",
        "-, -, -, end_mark Words")]
    [TestCase(@"\new Staff { << { c''1 } \\ { c'1 \mark ""a"" } >> }", "-, end_mark Words")]
    [TestCase(
        @"\new Staff { c'1 \once \override Score.RehearsalMark.self-alignment-X = #RIGHT"
            + @" \mark ""Fine"" }",
        "end_mark Words + side Left")]
    [TestCase(@"\new Staff { c'1 \mark ""a"" } \new Staff { c'1 d' }", "1:29: " + EndMarks)]
    public void PlacesOfMarks(string staves, string expected)
    {
        Assert.That(
            Looks(TranslateFile("score s << " + staves + " >>")), Is.EqualTo(expected));
    }

    const string Visibility = @"\new Staff { \override Score.RehearsalMark.break-visibility = ";

    const string EndMarks = @"nothing is played at this \mark, and the music goes on: a note or"
        + " rest must follow it, as in s1";

    // At the time signature, if there is one; also without a space after the \once
    [TestCase(AtTime + @"\mark ""a"" c'1 \mark ""b"" d' }", "Before, Before")]
    [TestCase(AtTime + @"\override Score.RehearsalMark.self-alignment-X = #LEFT \mark ""a"" c'1 }",
        "From")]
    [TestCase(
        AtTime + @"\override Score.RehearsalMark.self-alignment-X = #CENTER \mark ""a"" c'1 }",
        "Over")]
    [TestCase(AtTime + @"\mark ""a"" c'1 \revert Score.RehearsalMark.break-align-symbols"
        + @" \mark ""b"" d' }", "Before")]
    [TestCase(@"\new Staff { \once\override Score.RehearsalMark.break-align-symbols ="
        + @" #'(time-signature) \mark ""a"" c'1 \mark ""b"" d' }", "Before")]
    [TestCase(@"\new Staff { \mark ""a"" c'1 }", "")]
    public void MarksAtTimeSignatures(string staff, string expected)
    {
        string translated = TranslateFile("score s << " + staff + " >>");
        string[] parts = translated.Split(".with_mark_at_time_signature(TimeMark::");
        List<string> places = new List<string>();
        for (int i = 1; i < parts.Length; i++) places.Add(parts[i].Split(')')[0]);
        Assert.That(string.Join(", ", places), Is.EqualTo(expected));
    }

    const string AtTime =
        @"\new Staff { \override Score.RehearsalMark.break-align-symbols = #'(time-signature) ";

    [TestCase(@"\override TextScript.extra-offset = #'(1 , 2) c4", Offsets)]
    [TestCase(@"\override TextScript.extra-offset = #'(1 . 2000) c4", Offsets)]
    [TestCase(@"\override TextScript.extra-offset = ##f c4", Offsets)]
    [TestCase(@"\override TextScript.padding = #UP c4", Paddings)]
    [TestCase(@"\override TextScript.padding = #200 c4", Paddings)]
    [TestCase(@"\override Score.RehearsalMark.self-alignment-X = #UP c4", Alignments)]
    [TestCase(
        @"\override Score.RehearsalMark.break-visibility = ##(#f #f #t) c4",
        "1:11: a rehearsal mark between two lines is at the start of the second one with"
            + " #end-of-line-invisible, at the end of the first one with #begin-of-line-invisible,"
            + @" or at both with #all-visible, as in \override"
            + " Score.RehearsalMark.break-visibility = #begin-of-line-invisible")]
    [TestCase(
        @"\override Score.RehearsalMark.break-align-symbols = #'(clef) c4",
        "1:11: a rehearsal mark is at its barline, or at a new time signature after an \\override"
            + " Score.RehearsalMark.break-align-symbols = #'(time-signature): other signs are not"
            + " supported yet")]
    [TestCase(
        @"\override Hairpin.to-barline = #1 c4",
        @"1:11: write ##t or ##f after it, as in \override Hairpin.to-barline = ##f")]
    [TestCase(
        @"\override TextSpanner.style = #'zigzag c4",
        "1:11: this style of a line is not supported: write #'dashed-line, #'line or, for only the"
            + @" words, #'none, as in \override TextSpanner.style = #'none")]
    [TestCase(
        @"\override TextScript.extra-offset = #'(1 . 2) \grace d8^""a"" c4",
        "1:11: grace notes after this TextScript.extra-offset are not supported yet: write"
            + @" \revert TextScript.extra-offset before them")]
    [TestCase(
        @"\once \override TextScript.extra-offset = #'(1 . 2) \grace d8 c4",
        @"1:11: write this \once \override TextScript.extra-offset = #'(1 . 2) after the grace"
            + " notes: before them it is only for the first of these, which is not supported yet")]
    public void MistakesInLooks(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
