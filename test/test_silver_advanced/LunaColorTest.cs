using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>
/// Signs, heads and words with a color, and heads that show the places of notes in the scale
/// </summary>
[TestFixture]
public class LunaColorTest : LunaTranslatorTest
{
    const string OnlyOverrides =
        @"this \override is not supported: there are only those for a color, as in"
        + @" \override NoteHead.color = ""red"", for a sign that is not there,"
        + @" as in \override TupletBracket.stencil = ##f, one that is not seen, as in \override"
        + @" Stem.transparent = ##t, a side, as in \override Stem.direction = #UP, the style of"
        + @" heads, as in \override NoteHead.style = #'cross, the brackets of tuplets, as in"
        + @" \override TupletBracket.bracket-visibility = ##f, a sign at another place, as in"
        + @" \override TextScript.extra-offset = #'(1 . -0.5), the line after words, as in"
        + @" \override TextSpanner.style = #'none, its dashes, as in"
        + @" TextSpanner.dash-fraction = #0.5, its words, as in"
        + @" TextSpanner.bound-details.left.text = ""rit."", its dash-period, font-size,"
        + @" font-shape, staff-padding, bound-details.left.padding and"
        + @" bound-details.right.padding, Hairpin.to-barline, TextScript.padding,"
        + @" DynamicLineSpanner.padding, Hairpin.minimum-length,"
        + @" Stem.length-fraction,"
        + @" Stem.details.beamed-lengths, NoteColumn.force-hshift,"
        + @" Fingering.padding, Fingering.font-size,"
        + @" DynamicText.self-alignment-X, DynamicText.X-offset, Script.script-priority,"
        + " SustainPedal.self-alignment-X, UnaCordaPedal.self-alignment-X,"
        + " Script.avoid-slur,"
        + @" Rest.staff-position, Beam.positions, Beam.gap, Beam.gap-count,"
        + @" TupletNumber.Y-offset, Slur.positions, Slur.height-limit,"
        + @" TrillSpanner.bound-details.right.padding,"
        + @" Score.RehearsalMark.self-alignment-X, Score.RehearsalMark.break-visibility,"
        + @" Score.RehearsalMark.break-align-symbols, Score.SpacingSpanner.spacing-increment, or"
        + @" Score.SpacingSpanner.shortest-duration-space";

    const string OnlyColor =
        @"write one for the signs from there on, as in \override NoteHead.color = ""red"", up to a"
        + @" \revert NoteHead.color";

    const string SignNames =
        " is not supported: write it for NoteHead, Rest, Stem, Flag, Beam, Dots, Accidental,"
        + " TupletNumber, TupletBracket, Slur, PhrasingSlur, Tie, Script, Fingering, TextScript,"
        + " DynamicText, Hairpin or BreathingSign";

    const string BeforeNote =
        @"a \tweak color goes in front of one note, chord or rest, as in \tweak color ""red"" c4,"
        + @" or of one note in a chord, as in <c \tweak color ""red"" e>4: " + OnlyColor;

    const string OnlyTweak =
        @"1:11: a \tweak is only for the color of a note, chord or rest, as in \tweak color"
        + @" ""red"" c4, or for words with a line, as in d4\tweak bound-details.left.text"
        + @" ""rit."" \startTextSpan, or for where a sign is, as in c4-\tweak padding #2 ^""a""";

    const string NoColor =
        " is not a color: write one of the names for the web, such as \"red\", \"blue\","
        + " \"darkgreen\", \"orange\" or \"gray\", or its red, green and blue, as in \"#ff8800\"";

    static readonly Regex color = new Regex(
        @"\.with_(?:head_color\((\d)|color\(Omission::(\w+)), Color::new\((\d+), (\d+), (\d+)\)\)"
        + @"|\.with_shape_notes\(ShapeNotes::(\w+)\)");

    static readonly Regex wordColor = new Regex(
        @"TextPart::\w+\((?:""(\w+)""|TextKind::(\w+)|TextSign::(\w+)|Duration::(\w+))[^""]*?"
        + @"\.with_color\(Color::new\((\d+), (\d+), (\d+)\)\)");

    /// <summary>The colors of each note or rest, or - for none, or the mistake in the music
    /// </summary>
    string Colors(string music)
    {
        string rust = TranslateFile("music m { " + music + " }");
        if (!rust.Contains("Event::")) return rust;
        List<string> all = new List<string>();
        string[] events = rust.Split("Event::");
        for (int i = 1; i < events.Length; i++)
        {
            List<string> one = new List<string>();
            foreach (Match match in color.Matches(events[i]))
            {
                string name = match.Groups[2].Value;
                if (match.Groups[1].Success) name = "head " + match.Groups[1].Value;
                one.Add(match.Groups[6].Success ? match.Groups[6].Value : name + Numbers(match, 3));
            }
            all.Add(one.Count == 0 ? "-" : string.Join(" + ", one));
        }
        return string.Join(", ", all);
    }

    static string Numbers(Match match, int first)
    {
        string numbers = "";
        for (int i = first; i < first + 3; i++) numbers += " " + match.Groups[i].Value;
        return numbers;
    }

    [TestCase(
        @"\override NoteHead.color = ""red"" c4 r <c e> \revert NoteHead.color d",
        "NoteHead 255 0 0, -, NoteHead 255 0 0, -")]
    [TestCase(@"\once \override Stem.color = ""blue"" c4 d", "Stem 0 0 255, -")]
    [TestCase(@"\override Rest.color=""red"" c4 r", "-, Rest 255 0 0")]
    [TestCase(
        @"\override Slur.color = ""red"" \override Tie.color = ""blue"" c4( d) e",
        "Slur 255 0 0 + Tie 0 0 255, Tie 0 0 255, Tie 0 0 255")]
    // The names have no capitals that count, and the green of the web is a dark one
    [TestCase(@"\override Stem.color = ""DarkGreen"" c4", "Stem 0 100 0")]
    [TestCase(@"\override Stem.color = ""green"" c4", "Stem 0 128 0")]
    [TestCase(@"\override Stem.color = ""#FF8800"" c4", "Stem 255 136 0")]
    [TestCase(@"\override Stem.color = ""#f80"" c4", "Stem 255 136 0")]
    [TestCase(@"\override Stem.color = #""red"" c4", "Stem 255 0 0")]
    // The last one counts, but a \revert is not for what a \once says
    [TestCase(
        @"\once \override Stem.color = ""red"" \override Stem.color = ""blue"" c4 d",
        "Stem 0 0 255, Stem 0 0 255")]
    [TestCase(
        @"\override Stem.color = ""blue"" \once \override Stem.color = ""red"" c4 d",
        "Stem 255 0 0, Stem 0 0 255")]
    [TestCase(
        @"\once \override Stem.color = ""red"" \revert Stem.color c4 d",
        "Stem 255 0 0, -")]
    // It is for the breath mark between two notes, also when it comes after that
    [TestCase(
        @"c4 \breathe \once \override BreathingSign.color = ""red"" d \breathe e",
        "BreathingSign 255 0 0, -, -")]
    [TestCase(
        @"\override Stem.color = ""red"" << { c'4 } \\ { e4 } >> g",
        "-, -, Stem 255 0 0")]
    [TestCase(
        @"\override DynamicText.color = ""red"" \after 4 \f c2 d",
        "-, DynamicText 255 0 0, -")]
    public void SignsWithColors(string music, string expected)
    {
        Assert.That(Colors(music), Is.EqualTo(expected));
    }

    [TestCase(@"\tweak color ""red"" c4 d", "head 0 255 0 0, -")]
    [TestCase(@"\tweak color ""red"" r4 r", "Rest 255 0 0, -")]
    [TestCase(@"<c \tweak color ""red"" e>4 q", "head 1 255 0 0, head 1 255 0 0")]
    // A note of a chord keeps its own
    [TestCase(
        @"\tweak color ""red"" <c \tweak color ""blue"" e>4 <c e>",
        "head 0 255 0 0 + head 1 0 0 255, -")]
    [TestCase(
        @"\override NoteHead.color = ""red"" \tweak color ""blue"" c4",
        "head 0 0 0 255 + NoteHead 255 0 0")]
    [TestCase(
        @"\tweak color ""red"" \parenthesize c4 \parenthesize \tweak color ""red"" d",
        "head 0 255 0 0, head 0 255 0 0")]
    [TestCase(@"\retrograde { \tweak color ""red"" c4 d }", "-, head 0 255 0 0")]
    [TestCase(@"\tweak color ""red"" { c4 }", "1:30: " + BeforeNote)]
    [TestCase(@"\tweak color ""red"" R1", "1:30: " + BeforeNote)]
    [TestCase(@"c4\tweak color ""red"" -.", "1:32: " + BeforeNote)]
    [TestCase(@"\tweak color red c4", OnlyTweak)]
    [TestCase(@"\tweak Stem.color ""red"" c4", OnlyTweak)]
    [TestCase(@"\tweak color ""rot"" c4", @"1:11: ""rot""" + NoColor)]
    public void HeadsWithColors(string music, string expected)
    {
        Assert.That(Colors(music), Is.EqualTo(expected));
    }

    // Grace notes have colors for what they always have; they are in the middle of their main note,
    // whose own colors come after them
    [TestCase(
        @"\override Stem.color = ""red"" \grace d8 c4",
        "-, Stem 255 0 0 + Stem 255 0 0")]
    [TestCase(
        @"\override Slur.color = ""red"" \acciaccatura d8 c4",
        @"1:11: grace notes after this Slur.color are not supported yet: write \revert"
            + " Slur.color before them")]
    [TestCase(
        @"\once \override Stem.color = ""red"" \grace d8 c4",
        @"1:11: write this \once \override Stem.color = ""red"" after the grace notes: before"
            + " them it is only for the first of these, which is not supported yet")]
    public void GraceNotesWithColors(string music, string expected)
    {
        Assert.That(Colors(music), Is.EqualTo(expected));
    }

    [TestCase(@"\override Stem.color = ""rot"" c4", @"1:11: ""rot""" + NoColor)]
    [TestCase(@"\override Stem.color = ""#ff00"" c4", @"1:11: ""#ff00""" + NoColor)]
    [TestCase(@"\override Stem.color = ""#gg0000"" c4", @"1:11: ""#gg0000""" + NoColor)]
    [TestCase(
        @"\override Stem.color = red c4",
        "1:11: this color needs a = and its name in quotes: " + OnlyColor)]
    [TestCase(
        @"\override Stem.color = #red c4",
        "1:11: this color needs a = and its name in quotes: " + OnlyColor)]
    [TestCase(
        @"\override Stem.length = #7 c4",
        "1:11: " + OnlyOverrides)]
    [TestCase(@"\override", "1:11: " + OnlyOverrides)]
    [TestCase(
        @"\revert Stem c4",
        @"1:11: this \revert is not supported: write one for a color, for a sign that is not"
            + @" there or not seen, or for a side, as in \revert NoteHead.color, \revert"
            + @" TupletBracket.stencil or \revert Stem.direction")]
    [TestCase(
        @"\once \revert Stem.color c4",
        @"1:11: a \revert is for all signs from there on: write it without the \once")]
    [TestCase(
        @"\override Staff.Clef.color = ""red"" c4",
        "1:11: a color for Staff.Clef" + SignNames)]
    [TestCase(@"\revert Arpeggio.color c4", "1:11: a color for Arpeggio" + SignNames)]
    [TestCase(
        @"\override Voice.Stem.color = ""red"" c4",
        "1:11: Voice.Stem.color is only supported for one voice: write Stem.color")]
    public void OtherOverrides(string music, string expected)
    {
        Assert.That(Colors(music), Is.EqualTo(expected));
    }

    [TestCase(@"\with-color ""red"" solo", "solo 255 0 0")]
    [TestCase(@"{ a \with-color ""red"" { b \bold c } d }", "b 255 0 0, c 255 0 0")]
    [TestCase(@"\with-color ""red"" { a \with-color #""blue"" b }", "a 255 0 0, b 0 0 255")]
    [TestCase(@"\with-color ""red"" \sharp", "Accidental 255 0 0")]
    [TestCase(@"\with-color ""red"" \note { 4. } #1", "Quarter 255 0 0")]
    [TestCase(@"\box \with-color ""red"" a", "a 255 0 0")]
    [TestCase(
        @"\with-color solo",
        @"1:14: a \with-color needs a color in quotes after it, as in \with-color ""red"""
            + @" ""dolce""")]
    [TestCase(@"\with-color ""rot"" solo", @"1:14: ""rot""" + NoColor)]
    public void WordsWithColors(string markup, string expected)
    {
        string rust = TranslateFile(@"music m { c4^\markup " + markup + " }");
        List<string> all = new List<string>();
        foreach (Match match in wordColor.Matches(rust))
        {
            string name = "";
            for (int i = 1; i <= 4; i++) name += match.Groups[i].Value;
            all.Add(name + Numbers(match, 5));
        }
        Assert.That(all.Count == 0 ? rust : string.Join(", ", all), Is.EqualTo(expected));
    }

    // The frame has the color too when it is inside
    [Test]
    public void FramesWithColors()
    {
        string rust = TranslateFile(@"music m { c4^\markup \with-color ""red"" \box a }");
        Assert.That(rust.Split(".with_color(Color::new(255, 0, 0))").Length - 1, Is.EqualTo(2));
    }

    [TestCase(
        @"\aikenHeads c4 r \sacredHarpHeads d \unset shapeNoteStyles e",
        "Aiken, -, SacredHarp, -")]
    [TestCase(@"\aikenHeadsMinor c4 \sacredHarpHeadsMinor d", "AikenMinor, SacredHarpMinor")]
    // An \xNote says more, and other voices have their own
    [TestCase(@"\aikenHeads \xNote c4 d", "-, Aiken")]
    [TestCase(@"\aikenHeads << { c'4 } \\ { e4 } >> g", "-, -, Aiken")]
    [TestCase(@"\unset shapeNoteStyles c4", "-")]
    [TestCase(
        @"\aikenHeads c4 \xNotesOn d",
        @"1:26: the \aikenHeads before this still holds here: write \unset shapeNoteStyles first")]
    [TestCase(
        @"\xNotesOn c4 \aikenHeads d",
        @"1:24: the \xNotesOn before this still holds here: write \xNotesOff first")]
    public void HeadsThatGoByTheKey(string music, string expected)
    {
        Assert.That(Colors(music), Is.EqualTo(expected));
    }
}
