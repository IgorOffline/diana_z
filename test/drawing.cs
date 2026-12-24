#:include common/LunaMusic.cs

// What is in the picture of some music, and where

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

const string CMajor = @"c \major";
const string DMajor = @"d \major";
List<DrawingCase> cases = new List<DrawingCase>();

// A dotted note has its dots and its own glyph
Has(CMajor, "4/4", "2 dot, 1 half stem down, 1 eighth rest", "d2.. r8");

// A tie is drawn once; the bar keeps the first sharp, and the tie carries it into the next bar
Has(CMajor, "4/4", "1 tie, 1 sharp", "fis2 fis2~ fis2");
// Four bars fill a line, so the tie from bar 4 to bar 5 is drawn in two halves
Has(CMajor, "4/4", "2 tie", "d1 d1 d1 d1~ d1");
// A note across the barline is drawn as two tied notes
Has(CMajor, "4/4", "2 half stem down, 0 whole, 1 tie", "r2 f1 r2");

// The key is on every staff of every line: here two lines of two staves
Has(DMajor, "4/4", "8 sharp", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1");
Has(@"f \major", "4/4", "1 flat", "d1");
// The time is on every staff of the first line only
Has(CMajor, "4/4", "4 digit 4", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1");
Has(CMajor, "12/8", "1 digit 1, 1 digit 2, 1 digit 8", "r1.");

// Bar 1: fis is in the key, f needs a natural once, and then fis its sharp back
// Bar 2: the barline cancels them, so f needs its natural again
Has(DMajor, "4/4", "2 natural, 3 sharp", "fis4 f4 f4 fis4 f4");

// Stems go up below the middle line, which is d, and down from it; a whole note has none
Has(CMajor, "4/4", "1 quarter stem up, 3 quarter stem down, 1 whole", "c4 d4 e4 f4 c1");

// Eighths in one beat are beamed as bare heads, and a lone one keeps its flag
Has(CMajor, "4/4", "1 beam, 2 head, 1 eighth stem down", "d8 d8 r4 r8 d8 r4");
// Sixteenths get a second beam, and a lone one a short one
Has(CMajor, "4/4", "2 beam", "d16 d16 d16 d16");
Has(CMajor, "4/4", "2 beam", "d8. d16");
// Four eighths that fill half a bar share a beam, and from beat 2 they have one for each beat
Has(CMajor, "4/4", "2 beam", "d8 d8 d8 d8 d8 d8 d8 d8");
Has(CMajor, "2/4", "1 beam", "d8 d8 d8 d8");
Has(CMajor, "4/4", "2 beam", "d4 d8 d8 d8 d8 d4");
// Only plain eighths share it: one beam over beat 1, and two over beat 2
Has(CMajor, "4/4", "3 beam", "d8 d8 d16 d16 d8 r2");
Has(CMajor, "3/4", "3 beam", "d8 d8 d8 d8 d8 d8");

// Notes that start together are in one column
Draw("a2 over d4 d4", new ColumnReader(), CMajor, "4/4",
    "1 and 2 notes, first together: True, second: False", "a2", "d4 d4");

// Ties curve away from the stems
Draw("tie under stems up", new TieReader(), CMajor, "4/4", "down", "b,2~ b,2");
Draw("tie over stems down", new TieReader(), CMajor, "4/4", "up", "f2~ f2");

// A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
// e one above it and g three
Draw("beam of b, and e", new BeamReader(), CMajor, "4/4", "above 2 heads", "b,8 e8");
Draw("beam of b, and g", new BeamReader(), CMajor, "4/4", "below 2 heads", "b,8 g8");

string[] crates = { "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi" };
const string Rust = """
    use diana_glyph_spi::{Bounds, GlyphSource, Outline};
    use diana_music::{Key, Mode, Time};

    /// Every glyph is a small box whose path names its code point, so the SVG says what was drawn
    struct NamedBoxes;

    impl GlyphSource for NamedBoxes {
        fn outline(&self, character: char) -> Option<Outline> {
            Some(Outline {
                svg_path: format!("M0 0 H300 V250 H0 Z glyph-{:X}", character as u32),
                bounds: Bounds { x_min: 0.0, y_min: 0.0, x_max: 300.0, y_max: 250.0 },
            })
        }

        fn units_per_em(&self) -> f32 {
            1000.0
        }
    }

    fn svg(key: Key, time: Time, parts: &[&[Event]]) -> String {
        let rastral = diana_rastral_spi::Rastral {
            staff_height_mm: 7.0,
            line_count: 5,
            line_thickness_mm: 0.15,
        };
        diana_gfx::Engraver::new(Box::new(NamedBoxes))
            .bass_score(&rastral, parts, key, time)
            .expect("the score can be drawn")
            .svg
    }
    """;
string[] questions = new string[cases.Count];
for (int i = 0; i < questions.Length; i++) questions[i] = cases[i].Question;
string[] svgs = LunaMusic.Ask("drawing", crates, Rust, questions);
for (int i = 0; i < svgs.Length; i++)
{
    string actual = cases[i].Reader.Read(new Drawing(svgs[i]));
    Check.Equal(cases[i].Name, cases[i].Expected, actual);
}

return Check.Result();

// How many there are of each thing named in expected
void Has(string key, string time, string expected, params string[] parts)
{
    string name = key + " " + time + " " + string.Join(" over ", parts);
    Draw(name, new CountReader(expected), key, time, expected, parts);
}

// What the reader sees in the drawing of these parts, each on its own staff;
// they are all drawn together at the end, in one Rust program
void Draw(
    string name, IDrawingReader reader, string key, string time, string expected,
    params string[] parts)
{
    List<string> staves = new List<string>();
    foreach (string part in parts) staves.Add(LunaMusic.Part(part));
    string question = "svg(" + LunaMusic.Key(key) + ", " + LunaMusic.Time(time) + ", &["
        + string.Join(", ", staves) + "])";
    cases.Add(new DrawingCase(name, question, expected, reader));
}

/// <summary>Says in words what is in a drawing</summary>
interface IDrawingReader
{
    string Read(Drawing drawing);
}

/// <summary>Counts the things named in a text such as "1 tie, 2 sharp"</summary>
class CountReader : IDrawingReader
{
    readonly string counts;

    public CountReader(string counts)
    {
        this.counts = counts;
    }

    public string Read(Drawing drawing)
    {
        List<string> counted = new List<string>();
        foreach (string count in counts.Split(", "))
        {
            // What comes after the number, which may be more than one word
            string thing = count.Substring(count.IndexOf(' ') + 1);
            counted.Add(drawing.Count(thing) + " " + thing);
        }
        return string.Join(", ", counted);
    }
}

/// <summary>Whether a half note is right above the first or the second quarter</summary>
class ColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> halves = drawing.Glyphs("half stem down");
        List<Glyph> quarters = drawing.Glyphs("quarter stem down");
        bool first = halves[0].X == quarters[0].X;
        bool second = halves[0].X == quarters[1].X;
        return halves.Count + " and " + quarters.Count + " notes, first together: " + first
            + ", second: " + second;
    }
}

/// <summary>Which way each tie curves</summary>
class TieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> ways = new List<string>();
        foreach (Tie tie in drawing.Ties) ways.Add(Way(tie));
        return string.Join(", ", ways);
    }

    // Up is larger, as in a font
    static string Way(Tie tie)
    {
        if (tie.Control > tie.Start) return "up";
        if (tie.Control < tie.Start) return "down";
        return "straight";
    }
}

/// <summary>On which side of the heads the first beam is</summary>
class BeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double beam = drawing.Beams[0];
        List<Glyph> heads = drawing.Glyphs("head");
        int over = 0;
        int under = 0;
        foreach (Glyph head in heads)
        {
            if (beam > head.Y) over++;
            if (beam < head.Y) under++;
        }
        string side = "among";
        if (over == heads.Count) side = "above";
        else if (under == heads.Count) side = "below";
        return side + " " + heads.Count + " heads";
    }
}

/// <summary>Some music to draw, and what should be in the drawing</summary>
class DrawingCase
{
    public readonly string Name;
    public readonly string Question;
    public readonly string Expected;
    public readonly IDrawingReader Reader;

    public DrawingCase(string name, string question, string expected, IDrawingReader reader)
    {
        Name = name;
        Question = question;
        Expected = expected;
        Reader = reader;
    }
}

/// <summary>A glyph of the music font, and where it is drawn</summary>
class Glyph
{
    public readonly string Code;
    public readonly double X;
    public readonly double Y;

    public Glyph(string code, double x, double y)
    {
        Code = code;
        X = x;
        Y = y;
    }
}

/// <summary>The height a tie starts at, and the height it is pulled to</summary>
class Tie
{
    public readonly double Start;
    public readonly double Control;

    public Tie(double start, double control)
    {
        Start = start;
        Control = control;
    }
}

/// <summary>What was drawn, read from the SVG</summary>
class Drawing
{
    static readonly Regex glyphPath =
        new Regex(@"<path transform=""translate\((\S+) (\S+)\)"" [^>]*glyph-(\w+)");
    static readonly Regex tiePath = new Regex(@"<path d=""M \S+ (\S+) Q \S+ (\S+) ");
    static readonly Regex beamPath = new Regex(@"<path d=""M \S+ (\S+) L ");

    readonly List<Glyph> glyphs = new List<Glyph>();

    public readonly List<Tie> Ties = new List<Tie>();

    /// <summary>The height each beam starts at</summary>
    public readonly List<double> Beams = new List<double>();

    public Drawing(string svg)
    {
        foreach (Match match in glyphPath.Matches(svg))
        {
            glyphs.Add(new Glyph(match.Groups[3].Value, Number(match, 1), Number(match, 2)));
        }
        foreach (Match match in tiePath.Matches(svg))
        {
            Ties.Add(new Tie(Number(match, 1), Number(match, 2)));
        }
        foreach (Match match in beamPath.Matches(svg)) Beams.Add(Number(match, 1));
    }

    public List<Glyph> Glyphs(string name)
    {
        string code = Code(name);
        List<Glyph> found = new List<Glyph>();
        foreach (Glyph glyph in glyphs)
        {
            if (glyph.Code == code) found.Add(glyph);
        }
        return found;
    }

    public int Count(string thing)
    {
        if (thing == "tie") return Ties.Count;
        if (thing == "beam") return Beams.Count;
        return Glyphs(thing).Count;
    }

    /// <summary>The code points of the music font</summary>
    static string Code(string name)
    {
        switch (name)
        {
            case "digit 1": return "E081";
            case "digit 2": return "E082";
            case "digit 4": return "E084";
            case "digit 8": return "E088";
            case "head": return "E0A4";
            case "whole": return "E1D2";
            case "half stem down": return "E1D4";
            case "quarter stem up": return "E1D5";
            case "quarter stem down": return "E1D6";
            case "eighth stem down": return "E1D8";
            case "dot": return "E1E7";
            case "flat": return "E260";
            case "natural": return "E261";
            case "sharp": return "E262";
            case "eighth rest": return "E4E6";
            default: throw new ArgumentException("no glyph " + name);
        }
    }

    static double Number(Match match, int group)
    {
        // With a point, whatever the language of the computer is
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }
}
