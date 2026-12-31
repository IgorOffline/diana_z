using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Grids that show where the fingers go, as a line over a staff and among words</summary>
[TestFixture]
public class LunaFretDiagramTest : LunaTranslatorTest
{
    private static readonly Regex diagram = new Regex(
        @"(?:with_fret_diagram|TextPart::diagram)\(FretDiagram::new\((\d+)\)"
            + @"((?:\.\w+\([^()]*\))*)\)");

    private static readonly Regex part = new Regex(@"\.with_(\w+)\(([^()]*)\)");

    /// <summary>Each grid as its number of strings, and what it has: a dot as its string, fret and
    /// finger, as in 5/3-2; or the mistake in the score</summary>
    private string Diagrams(string staves, string before = "")
    {
        string rust = Answer(before + " score s << " + staves + " >>");
        if (!rust.Contains("pub fn ")) return rust;
        List<string> all = new List<string>();
        foreach (Match match in diagram.Matches(rust))
        {
            string text = match.Groups[1].Value + ":";
            foreach (Match each in part.Matches(match.Groups[2].Value))
            {
                text += " " + Part(each.Groups[1].Value, each.Groups[2].Value.Split(", "));
            }
            all.Add(text);
        }
        return string.Join(", ", all);
    }

    private static string Part(string name, string[] values)
    {
        switch (name)
        {
            case "muted":
                return "x" + values[0];
            case "open":
                return "o" + values[0];
            case "dot":
                return values[0] + "/" + values[1];
            case "finger":
                return values[0] + "/" + values[1] + "-" + values[2].Trim('\'');
            case "barre":
                return "barre " + values[0] + "-" + values[1] + "/" + values[2];
            default:
                return name + " " + values[0].Replace("DiagramFingers::", "");
        }
    }

    // The frets are those that a tab has
    [TestCase("<c e g c' e'>1", "6: x6 o3 o1 2/1 4/2 5/3")]
    [TestCase("e'1", "6: x6 x5 x4 x3 x2 o1")]
    [TestCase(@"<c\6 g\5>1", "6: x4 x3 x2 x1 5/10 6/8")]
    [TestCase(@"\predefinedFretboardsOff \chordmode { c1 }", "6: x6 x5 x4 1/3 2/5 3/5")]
    // With one finger at least, all fingers are shown
    [TestCase("<c-3 e-2 g c'-1 e'>1", "6: fingers UnderString x6 o3 o1 2/1-1 4/2-2 5/3-3")]
    [TestCase("c'1-1", "6: fingers UnderString x6 x5 x4 x3 x1 2/1-1")]
    // An open string has no finger
    [TestCase("<e'-0 c'>1", "6: x6 x5 x4 x3 o1 2/1")]
    // A finger on several strings is over all from the first to the last of them
    [TestCase(
        "<f,-1 c-3 f-4 a-2 c'-1 f'-1>1",
        "6: fingers UnderString 1/1-1 2/1-1 3/2-2 4/3-4 5/3-3 6/1-1 barre 6-1/1")]
    // Rests and skips have no grid, and a repeated chord has one again
    [TestCase("<e b>4 r s q", "6: x6 x5 x3 x1 o2 4/2, 6: x6 x5 x3 x1 o2 4/2")]
    public void GridsOfChords(string chords, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards { " + chords + @" } \new Staff { c4 d e f }"),
            Is.EqualTo(expected));
    }

    private const string OpenC = "6: fingers UnderString x6 o3 o1 5/3-3 4/2-2 2/1-1";
    private const string PlainC = "6: x6 x5 x4 1/3 2/5 3/5";

    // The chords of a \chordmode have the shape that is common on a guitar
    [TestCase(@"\chordmode { c1 }", OpenC)]
    [TestCase(@"\chordmode { a1:m }", "6: fingers UnderString x6 o5 o1 4/2-2 3/2-3 2/1-1")]
    [TestCase(@"\chordmode { d1:7 }", "6: fingers UnderString x6 x5 o4 3/2-2 2/1-1 1/2-3")]
    [TestCase(@"\chordmode { e1:9 }", "6: fingers UnderString o6 o4 o2 5/2-2 3/1-1 1/2-3")]
    [TestCase(
        @"\chordmode { f1 }",
        "6: fingers UnderString 6/1-1 5/3-3 4/3-4 3/2-2 2/1-1 1/1-1 barre 6-1/1")]
    // Two names of one key have the same one
    [TestCase(@"\chordmode { ais1:m }",
        "6: fingers UnderString x6 5/1-1 4/3-3 3/3-4 2/2-2 1/1-1 barre 5-1/1")]
    [TestCase(@"\chordmode { bes1:m }",
        "6: fingers UnderString x6 5/1-1 4/3-3 3/3-4 2/2-2 1/1-1 barre 5-1/1")]
    // So have the same notes, an octave higher or lower too, and those of a \transpose
    [TestCase("<c' e' g'>1", OpenC)]
    [TestCase("<c e g>1", OpenC)]
    [TestCase(@"\chordmode { c'1 }", OpenC)]
    [TestCase(@"\transpose d c { \chordmode { d1 } }", OpenC)]
    [TestCase("<c' e' g'>2 q", OpenC + ", " + OpenC)]
    // Other notes, or the same ones in another order, are where a tab has them
    [TestCase("<c' e' g' c''>1", "6: x6 x5 1/8 2/8 3/9 4/10")]
    [TestCase(@"\chordmode { c1/e }", "6: x6 x5 x1 o3 2/1 4/2")]
    [TestCase("<e' c' g'>1", PlainC)]
    [TestCase(
        @"\predefinedFretboardsOff \chordmode { c2 } \predefinedFretboardsOn \chordmode { c }",
        PlainC + ", " + OpenC)]
    [TestCase(
        @"\chordmode { \predefinedFretboardsOff c2 \predefinedFretboardsOn c }",
        PlainC + ", " + OpenC)]
    public void CommonShapes(string chords, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards { " + chords + @" } \new Staff { c2 d }"),
            Is.EqualTo(expected));
    }

    // They are for the usual strings of a guitar
    [Test]
    public void OtherStringsHaveNoCommonShapes()
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #guitar-drop-d-tuning }"
                + @" \chordmode { c1 } \new Staff { c1 }"),
            Is.EqualTo(PlainC));
    }

    private const string UkuleleC = "4: fingers UnderString o4 o3 o2 1/3-3";

    [TestCase(@"\chordmode { c1 }", UkuleleC)]
    [TestCase(@"\chordmode { c1:6 }", "4: fingers UnderString o4 o3 o2 o1")]
    [TestCase(@"\chordmode { a1:m }", "4: fingers UnderString o3 o2 o1 4/2-2")]
    [TestCase(@"\chordmode { c1:sus4 }", "4: fingers UnderString o4 o3 2/1-1 1/3-3")]
    [TestCase(
        @"\chordmode { c1:m7 }",
        "4: fingers UnderString 4/3-1 3/3-1 2/3-1 1/3-1 barre 4-1/3")]
    [TestCase("<c' e' g'>1", UkuleleC)]
    [TestCase(@"\transpose d c { \chordmode { d1 } }", UkuleleC)]
    // The same notes as those of c:6, but in the order of a:m7
    [TestCase("<a c' e' g'>1", "4: fingers UnderString o4 o3 o2 o1")]
    [TestCase(@"\predefinedFretboardsOff <c' f' a'>1", "4: x4 o3 o1 2/1")]
    public void CommonUkuleleShapes(string chords, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #ukulele-tuning } { "
                + chords + @" } \new Staff { c1 }"),
            Is.EqualTo(expected));
    }

    [TestCase("g1", "4: fingers UnderString o4 o3 2/2-1 1/3-2")]
    [TestCase("g,1", "4: fingers UnderString o4 o3 2/2-1 1/3-2")]
    [TestCase("d1", "4: fingers UnderString o3 o2 4/2-1 1/2-2")]
    // Two fingers, each flat over two strings
    [TestCase(
        "c1:6",
        "4: fingers UnderString 4/2-1 3/2-1 2/3-2 1/3-2 barre 4-3/2 barre 2-1/3")]
    [TestCase("c1:7", NoShape
        + @"\chordmode { c:7 } #mandolin-tuning ""3-2;2-1;3-3;3-4;""")]
    public void CommonMandolinShapes(string chord, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #mandolin-tuning }"
                + @" \chordmode { " + chord + @" } \new Staff { c1 }"),
            Does.EndWith(expected));
    }

    private const string Six = @"\chordmode { c1:6 }";

    // Each instrument has its own kinds of chords, and each tuning its own strings
    [TestCase("guitar-tuning")]
    [TestCase("tenor-ukulele-tuning")]
    public void SixthChordOnlyHasAUkuleleShape(string tuning)
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #" + tuning + " } "
                + Six + @" \new Staff { c1 }"),
            Does.Not.Contain("fingers"));
    }

    [TestCase("c1:dim", @"\chordmode { c:dim } #ukulele-tuning ""5-4;3-2;2-1;3-3;""")]
    [TestCase("bes'1:maj7", @"\chordmode { bes:maj7 } #ukulele-tuning ""2-2;2-3;1-1-(;1-1-);""")]
    public void ChordWithoutACommonUkuleleShape(string chord, string proposed)
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #ukulele-tuning }"
                + @" \chordmode { " + chord + @" } \new Staff { c1 }"),
            Does.EndWith(": " + NoShape + proposed));
    }

    private const string NoShape =
        "this chord has no common shape here: write one before the first score, such as "
            + Store;

    private const string Store = @"\storePredefinedDiagram #default-fret-table ";
    private const string C7 = @"\chordmode { c:7 } #guitar-tuning ""x;3-3;2-2;3-4;1-1;o;""";

    private const string OwnFingers =
        "this chord has a common shape, which would take the place of its own fingers and strings:"
            + @" write \predefinedFretboardsOff before it";

    // What is proposed can be written like that, also in another language
    [TestCase("", @"\chordmode { c1:7 }", NoShape + C7)]
    [TestCase(
        @"\language ""english"" ",
        @"\chordmode { bf1:maj7 }",
        NoShape + @"\chordmode { bf:maj7 } #guitar-tuning ""x;1-1;3-3;2-2;3-4;1-1;""")]
    [TestCase("", "<c-1 e g>1", OwnFingers)]
    [TestCase("", @"<c\5 e g>1", OwnFingers)]
    public void ChordWithoutACommonShape(string before, string chord, string expected)
    {
        Assert.That(
            Answer(before + @"score s << \new FretBoards { " + chord + @" } \new Staff { c1 } >>"),
            Does.EndWith(": " + expected));
    }

    private const string OwnC =
        Store + @"\chordmode { c } #guitar-tuning ""x;x;5-T;5-2-(;5-2-);8;""";
    private const string OwnShape =
        "6: fingers UnderString x6 x5 4/5-T 3/5-2 2/5-2 1/8 barre 3-2/5";

    // It takes the place of the common shape, also an octave higher or lower and after a \transpose
    [TestCase(OwnC, @"\chordmode { c1 }", OwnShape)]
    [TestCase(OwnC, "<c e g>1", OwnShape)]
    [TestCase(OwnC, @"\transpose d c { \chordmode { d'1 } }", OwnShape)]
    [TestCase(OwnC, @"\predefinedFretboardsOff \chordmode { c1 }", PlainC)]
    [TestCase(OwnC, @"\chordmode { a1:m }", "6: fingers UnderString x6 o5 o1 4/2-2 3/2-3 2/1-1")]
    [TestCase(Store + C7, @"\chordmode { c1:7 }",
        "6: fingers UnderString x6 o1 5/3-3 4/2-2 3/3-4 2/1-1")]
    // For a chord in another order, which has no common shape
    [TestCase(
        Store + @"<e' g' c''> #guitar-tuning ""o;x;x;x;x;o;""",
        "<e' g' c''>1",
        "6: fingers UnderString x5 x4 x3 x2 o6 o1")]
    // The common shape is at c', so one for c is only for that octave and the one under it
    [TestCase(Store + @"<c e g> #guitar-tuning ""o;x;x;x;x;o;""", @"\chordmode { c1 }", OpenC)]
    [TestCase(
        Store + @"<c e g> #guitar-tuning ""o;x;x;x;x;o;""",
        "<c e g>1",
        "6: fingers UnderString x5 x4 x3 x2 o6 o1")]
    // One for other strings
    [TestCase(
        Store + @"\chordmode { c } #ukulele-tuning ""o;o;o;x;""", @"\chordmode { c1 }", OpenC)]
    // Between music blocks, in another language
    [TestCase(
        @"music a { c1 } \language ""english"" " + Store
            + @"\chordmode { bf } #guitar-tuning ""o;x;x;x;x;o;"" music b { c1 }",
        @"\chordmode { bf1 }",
        "6: fingers UnderString x5 x4 x3 x2 o6 o1")]
    public void StoredShape(string before, string chords, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards { " + chords + @" } \new Staff { c1 }", before),
            Is.EqualTo(expected));
    }

    // Strings are the same by any name
    [TestCase("bass-tuning", "bass-four-string-tuning", "4: fingers UnderString o4 o3 o2 o1")]
    [TestCase("bass-tuning", "bass-drop-d-tuning", "4: x4 1/12 2/14 3/15")]
    public void StoredShapeIsForItsStrings(string stored, string used, string expected)
    {
        Assert.That(
            Diagrams(
                @"\new FretBoards \with { stringTunings = #" + used + " } { <c e g>1 }"
                    + @" \new Staff { c1 }",
                Store + "<c e g> #" + stored + @" ""o;o;o;o;"""),
            Does.EndWith(expected));
    }

    // A violin has the strings of a mandolin, and so its shapes
    [Test]
    public void ViolinHasTheShapesOfAMandolin()
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { stringTunings = #violin-tuning }"
                + @" \chordmode { g1 } \new Staff { c1 }"),
            Is.EqualTo("4: fingers UnderString o4 o3 2/2-1 1/3-2"));
    }

    // Own strings share the shapes of those with the same notes and names, but not of fes for e
    [TestCase(@"\stringTuning <e, a, d g b e'>", OpenC)]
    [TestCase(@"\stringTuning <fes, a, d g b e'>", PlainC)]
    [TestCase(@"\stringTuning <g, d a d'>", "4: fingers UnderString o4 3/2-1 2/3-3 1/2-2")]
    public void GridsOfOwnStrings(string strings, string expected)
    {
        Assert.That(
            Diagrams(
                @"\new FretBoards \with { stringTunings = " + strings + " }"
                    + @" \chordmode { c1 } \new Staff { c1 }",
                Store + @"\chordmode { c } \stringTuning <g, d a d'> ""o;2-1;3-3;2-2;"""),
            Is.EqualTo(expected));
    }

    private const string OnlyNotes =
        @"a \stringTuning has only the note of each string, as in \stringTuning <c g d' a'>";

    private const string NotANote =
        @"' is not the note of a string: a \stringTuning has only notes, with a space between them,"
            + @" as in \stringTuning <c g d' a'>";

    [TestCase(@"\stringTuning", OnlyNotes)]
    [TestCase(@"\stringTuning c", OnlyNotes)]
    [TestCase(@"\stringTuning <c g>4", OnlyNotes)]
    [TestCase(@"\stringTuning { <c g> }", OnlyNotes)]
    [TestCase(@"\stringTuning <>", "'" + NotANote)]
    [TestCase(@"\stringTuning <c-1 g>", "'c-1" + NotANote)]
    [TestCase(@"\stringTuning <c',' g>", "'c','" + NotANote)]
    [TestCase(@"\stringTuning <cih g>", "a string cannot have a quarter tone here, as cih does")]
    [TestCase(
        @"\stringTuning <c c c c c c c c c c c c c>",
        "an instrument has 12 strings at most here")]
    public void WrongOwnStrings(string strings, string expected)
    {
        Assert.That(
            Diagrams(@"\new TabStaff \with { stringTunings = " + strings + " } { c1 }"),
            Does.EndWith(": " + expected));
    }

    [TestCase(@"\set TabStaff.stringTunings = #bass-tuning")]
    [TestCase(@"\set stringTunings = \stringTuning <c g>")]
    public void StringsInsideMusic(string strings)
    {
        Assert.That(
            Diagrams(@"\new TabStaff { " + strings + " c1 }"),
            Does.EndWith(
                @": the strings are the same for all of a staff: write them in its \with, as in"
                    + @" \new TabStaff \with { stringTunings = #bass-tuning } { e,,4 }"));
    }

    private const string StoreExample =
        "a \\storePredefinedDiagram needs its table, one chord, the strings of an instrument and a"
            + " shape in quotes: write it as " + Store + C7;

    private const string OneChord =
        @"a \storePredefinedDiagram is for one chord, as in \chordmode { c:7 }";

    private const string ShapeEnds =
        @"a shape has a ; after each string, also the last one, and no spaces, as in"
            + @" ""x;3-3;2-2;3-4;1-1;o;""";

    [TestCase(@"\storePredefinedDiagram", StoreExample)]
    [TestCase(@"\storePredefinedDiagram " + C7, StoreExample)]
    [TestCase(Store + @"c' #guitar-tuning ""x;x;x;x;x;o;""", StoreExample)]
    [TestCase(Store + @"<> #guitar-tuning ""x;x;x;x;x;o;""", StoreExample)]
    [TestCase(Store + @"<c'-1 e'> #guitar-tuning ""x;x;x;x;x;o;""", StoreExample)]
    [TestCase(Store + @"\chordmode { c } #guitar-tuning", StoreExample)]
    [TestCase(Store + @"\chordmode { c d } #guitar-tuning ""x;x;x;x;x;o;""", OneChord)]
    [TestCase(Store + @"\chordmode { r } #guitar-tuning ""x;x;x;x;x;o;""", OneChord)]
    [TestCase(Store + @"<c' c'> #guitar-tuning ""x;x;x;x;x;o;""", "C4 is already in this chord")]
    [TestCase(Store + @"\chordmode { c } #guitar-tuning ""x;x;x;x;x;o""", ShapeEnds)]
    [TestCase(Store + @"\chordmode { c } #guitar-tuning ""x;x;x;x;x; o;""", ShapeEnds)]
    [TestCase(
        Store + @"\chordmode { c } #guitar-tuning ""x;x;x;x;o;""",
        "#guitar-tuning has 6 strings, but this shape 5")]
    [TestCase(
        OwnC + Store + @"<c' e' g'> #guitar-tuning ""x;x;x;x;x;o;""",
        @"this chord has a \storePredefinedDiagram already: leave one out")]
    [TestCase(
        "score a << \\new Staff { c1 } >> " + OwnC,
        @"a \storePredefinedDiagram is for all scores: write it before the first one")]
    [TestCase(
        "music a { " + OwnC + "\n c1 }",
        @"a \storePredefinedDiagram is for the whole file: write it before the first score, and not"
            + " inside music")]
    public void WrongStoredShape(string before, string expected)
    {
        Assert.That(Diagrams(@"\new Staff { c1 }", before), Does.EndWith(": " + expected));
    }

    [Test]
    public void StoredShapeForUnknownStrings()
    {
        Assert.That(
            Diagrams(
                @"\new Staff { c1 }", Store + @"\chordmode { c } #my-tuning ""x;x;x;x;x;o;"""),
            Does.Contain("#my-tuning is not the name of any strings: write their notes, as in"
                + @" \stringTuning <c g d' a'>, or use #banjo-c-tuning, "));
    }

    [TestCase(@"\new Staff { \predefinedFretboardsOff c1 }")]
    [TestCase(@"\new Staff \chordmode { \predefinedFretboardsOff c1 }")]
    [TestCase(@"\new TabStaff { \predefinedFretboardsOff c1 }")]
    [TestCase(@"\new ChordNames { \predefinedFretboardsOff c1 } \new Staff { c1 }")]
    [TestCase(@"\chords { \predefinedFretboardsOff c1 } \new Staff { c1 }")]
    public void OnlyGridsHaveCommonShapes(string staves)
    {
        Assert.That(
            Diagrams(staves),
            Does.EndWith(@": \predefinedFretboardsOff is only for a \new FretBoards { }, which"
                + " shows where the fingers of chords go"));
    }

    [TestCase("stringTunings = #ukulele-tuning", @"<g'\4 c' e' c''>1", "4: o4 o3 o2 1/3")]
    [TestCase("minimumFret = #5", "<c g>1", "6: x5 x4 x2 x1 o3 6/8")]
    [TestCase("minimumFret = #1 restrainOpenStrings = ##t", "b1", "6: x6 x5 x4 x2 x1 3/4")]
    public void StringsOfGrids(string options, string chord, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards \with { " + options + " } { " + chord
                + @" } \new Staff { c1 }"),
            Is.EqualTo(expected));
    }

    [TestCase(@"\fret-diagram ""6-x;5-3;4-2;3-o;2-1;1-o;""", "6: x6 o3 o1 5/3 4/2 2/1")]
    [TestCase(@"\fret-diagram ""6-x; 5-3 ;1-o;""", "6: x6 o1 5/3")]
    [TestCase(@"\fret-diagram #""6-3-2;5-2-T;""", "6: 6/3-2 5/2-T")]
    [TestCase(
        @"\fret-diagram ""w:4;h:5;s:1.25;f:1;c:4-1-2;4-2;""",
        "4: frets 5 percent 125 fingers InDot 4/2 barre 4-1/2")]
    [TestCase(@"\fret-diagram ""f:2;w:7;7-3;""", "7: fingers UnderString 7/3")]
    [TestCase(@"\fret-diagram-terse ""x;3;2;o;1;o;""", "6: x6 o3 o1 5/3 4/2 2/1")]
    [TestCase(@"\fret-diagram-terse ""o;3-2;1 3;x;""", "4: x1 o4 3/3-2 2/1 2/3")]
    [TestCase(
        @"\fret-diagram-terse ""1-1-(;3-3;3-4;2-2;1-1;1-1-);""",
        "6: 6/1-1 5/3-3 4/3-4 3/2-2 2/1-1 1/1-1 barre 6-1/1")]
    public void GridsAmongWords(string markup, string expected)
    {
        Assert.That(
            Diagrams(@"\new Staff { c'1^\markup " + markup + " }"), Is.EqualTo(expected));
    }

    // Also with other words, and as a word of a song
    [TestCase(@"\new Staff { c'1_\markup \column { ""C"" \fret-diagram ""6-3;"" } }")]
    [TestCase(@"\new Staff { c'1^\markup \with-color ""red"" \box \fret-diagram ""6-3;"" }")]
    [TestCase(@"\new Staff { \mark \markup { a \fret-diagram ""6-3;"" } c'1 }")]
    [TestCase(@"\new Staff { c'1 } \addlyrics { \markup \fret-diagram ""6-3;"" }")]
    public void GridWhereverWordsAre(string staves)
    {
        Assert.That(Diagrams(staves), Is.EqualTo("6: 6/3"));
    }

    // Columns are counted from the \fret-diagram
    [TestCase(@"\fret-diagram ""6-x;5-3""", "each string of this grid has a ; after it")]
    [TestCase(@"\fret-diagram-terse ""x;3""", "each string of this grid has a ; after it")]
    [TestCase(@"\fret-diagram ""7-3;""", "'7-3' needs a string from 1 to 6")]
    [TestCase(@"\fret-diagram ""6-0;""", "'6-0' needs a number from 1 to 24 for a fret, where o")]
    [TestCase(@"\fret-diagram ""6-3-5;""", "'6-3-5' needs a finger from 1 to 4, or T")]
    [TestCase(@"\fret-diagram ""6-x-1;""", "'6-x-1' has a finger, but none is on this string")]
    [TestCase(@"\fret-diagram ""6-x;6-o;""", "string 6 has an x or o already")]
    [TestCase(@"\fret-diagram ""6;""", "'6' is not a string and its fret")]
    [TestCase(@"\fret-diagram ""6-3;;""", "'' is not a string and its fret")]
    [TestCase(@"\fret-diagram ""6-3;w:7;""", "the w: with how many strings there are is before")]
    [TestCase(@"\fret-diagram ""s:9;""", "the s: of a \\fret-diagram is its size, from s:0.5")]
    [TestCase(@"\fret-diagram ""f:3;""", "the f: of a \\fret-diagram is where its fingers are")]
    [TestCase(@"\fret-diagram ""d:0.5;""", "'d:0.5' is not supported in a \\fret-diagram")]
    [TestCase(@"\fret-diagram ""c:1-6-3;""", "'c:1-6-3' goes from a lower string to a higher one")]
    [TestCase(@"\fret-diagram ""c:6-1;""", "'c:6-1' needs two strings and a fret")]
    [TestCase(@"\fret-diagram ""c:6-1-7;""", "a barre is at a fret that this grid does not show")]
    [TestCase(@"\fret-diagram-terse ""x;;3;""", "'' is not for a string of a \\fret-diagram-terse")]
    [TestCase(@"\fret-diagram-terse ""x; 3;""", "'' is not for a string of a \\fret-diagram-terse")]
    [TestCase(@"\fret-diagram-terse ""1-(;2;""", "the barre at fret 1 has no end")]
    [TestCase(@"\fret-diagram-terse ""1;2-);""", "this barre has no start")]
    [TestCase(@"\fret-diagram-terse ""1-(;1-);1-(;1-);""", "there is a barre at fret 1 already")]
    [TestCase(@"\fret-diagram a", "a \\fret-diagram needs its strings and frets in quotes")]
    [TestCase(@"\fret-diagram-verbose a", "\\fret-diagram-verbose is not supported: write")]
    public void GridThatCannotBeRead(string markup, string expected)
    {
        Assert.That(
            Diagrams(@"\new Staff { c'1^\markup " + markup + " }"),
            Does.StartWith("1:").And.Contain(": " + expected));
    }

    [TestCase("<c-1 a-1>1", "finger 1 would be at fret 2 and at fret 3 of this chord")]
    [TestCase("c'1-5", "the fingers of this chord are from 1 to 4")]
    [TestCase("c'1-1-2", "a note has only one finger here")]
    [TestCase("c'1-0", "C4 is on no open string: write its finger instead of the -0")]
    [TestCase("c'1->", @"a \new FretBoards has only fingers and strings at its notes")]
    [TestCase("<c~ e>2 <c e>", "the grids of chords have no ties: leave out this ~")]
    [TestCase("c,1", "C2 is too low for this staff")]
    [TestCase("<c e g>1 <e, f, g,>", "no free string has")]
    [TestCase(@"\clef bass c1", @"a \new FretBoards has only chords such as")]
    [TestCase("c1 c c", "these grids last longer than the music of the staves")]
    [TestCase("c2.. c8", "this chord starts inside a note or rest of the staff next to it")]
    public void ChordThatHasNoGrid(string chords, string expected)
    {
        Assert.That(
            Diagrams(@"\new FretBoards { " + chords + @" } \new Staff { c1 c }"),
            Does.StartWith("1:").And.Contain(": " + expected));
    }

    [TestCase(
        @"\new FretBoards \with { instrumentName = ""a"" } { c1 } \new Staff { c1 }",
        @"the \with of a \new FretBoards has only its stringTunings, minimumFret and")]
    [TestCase(
        @"\new FretBoards \with { \omit Stem } { c1 } \new Staff { c1 }",
        @"the \with of a \new FretBoards has only its stringTunings, minimumFret and")]
    [TestCase(
        @"\new FretBoards \with { minimumFret = #1 minimumFret = #2 } { c1 } \new Staff { c1 }",
        @"minimumFret given twice in one \with")]
    [TestCase(@"\new FretBoards c1 \new Staff { c1 }", @"the chords are after a \new FretBoards")]
    [TestCase(@"\new FretBoards { c1 }", @"chord names need a \new Staff { }")]
    [TestCase(
        @"\new Staff \with { minimumFret = #1 } { c1 }",
        @"only a \new TabStaff or a \new FretBoards has a minimumFret")]
    public void LineOfGridsThatCannotBeRead(string staves, string expected)
    {
        Assert.That(Diagrams(staves), Does.StartWith("1:").And.Contain(": " + expected));
    }
}
