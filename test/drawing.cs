#:include common/LunaMusic.cs

// What is in the picture of some music, and where

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

const string CMajor = @"c \major";
const string DMajor = @"d \major";
var questions = new List<string>();
var checks = new List<Action<Drawing>>();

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
Draw("a2 over d4 d4", CMajor, "4/4", new[] { "a2", "d4 d4" }, drawing =>
{
    var half = drawing.Glyphs("half stem down").Select(glyph => glyph.X).ToArray();
    var quarters = drawing.Glyphs("quarter stem down").Select(glyph => glyph.X).ToArray();
    return $"{half.Length} and {quarters.Length} notes, "
        + $"first together: {half[0] == quarters[0]}, second: {half[0] == quarters[1]}";
}, "1 and 2 notes, first together: True, second: False");

// Ties curve away from the stems
Draw("tie under stems up", CMajor, "4/4", new[] { "b,2~ b,2" }, Bulges, "down");
Draw("tie over stems down", CMajor, "4/4", new[] { "f2~ f2" }, Bulges, "up");

// A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
// e one above it and g three
Draw("beam of b, and e", CMajor, "4/4", new[] { "b,8 e8" }, BeamSide, "above 2 heads");
Draw("beam of b, and g", CMajor, "4/4", new[] { "b,8 g8" }, BeamSide, "below 2 heads");

var svgs = LunaMusic.Ask("drawing",
    new[] { "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi" },
    """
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
    """,
    questions.ToArray());
foreach (var (check, svg) in checks.Zip(svgs)) check(new Drawing(svg));

return Check.Result();

// How many there are of each thing named in expected
void Has(string key, string time, string expected, params string[] parts) =>
    Draw($"{key} {time} {string.Join(" over ", parts)}", key, time, parts,
        drawing => string.Join(", ", expected.Split(", ").Select(count => count.Split(' ', 2)[1])
            .Select(thing => $"{drawing.Count(thing)} {thing}")),
        expected);

void Draw(
    string name, string key, string time, string[] parts, Func<Drawing, string> read,
    string expected)
{
    var staves = string.Join(", ", parts.Select(LunaMusic.Part));
    questions.Add($"svg({LunaMusic.Key(key)}, {LunaMusic.Time(time)}, &[{staves}])");
    checks.Add(drawing => Check.Equal(name, expected, read(drawing)));
}

// Up is larger, as in a font
static string Bulges(Drawing drawing) => string.Join(", ",
    drawing.Ties.Select(tie => tie.Control > tie.Start ? "up"
        : tie.Control < tie.Start ? "down" : "straight"));

static string BeamSide(Drawing drawing)
{
    var beam = drawing.Beams[0];
    var heads = drawing.Glyphs("head").Select(head => head.Y).ToArray();
    var side = heads.All(head => beam > head) ? "above"
        : heads.All(head => beam < head) ? "below" : "among";
    return $"{side} {heads.Length} heads";
}

/// <summary>What was drawn, read from the SVG</summary>
class Drawing
{
    /// <summary>The code points of the music font</summary>
    static readonly Dictionary<string, string> codes = new()
    {
        ["digit 1"] = "E081",
        ["digit 2"] = "E082",
        ["digit 4"] = "E084",
        ["digit 8"] = "E088",
        ["head"] = "E0A4",
        ["whole"] = "E1D2",
        ["half stem down"] = "E1D4",
        ["quarter stem up"] = "E1D5",
        ["quarter stem down"] = "E1D6",
        ["eighth stem down"] = "E1D8",
        ["dot"] = "E1E7",
        ["flat"] = "E260",
        ["natural"] = "E261",
        ["sharp"] = "E262",
        ["eighth rest"] = "E4E6",
    };

    readonly (string Code, double X, double Y)[] glyphs;

    /// <summary>Where each tie starts, and the height it is pulled to</summary>
    public readonly (double Start, double Control)[] Ties;

    /// <summary>The height each beam starts at</summary>
    public readonly double[] Beams;

    public Drawing(string svg)
    {
        glyphs = Regex.Matches(svg, @"<path transform=""translate\((\S+) (\S+)\)"" [^>]*glyph-(\w+)")
            .Select(match => (match.Groups[3].Value, Number(match, 1), Number(match, 2))).ToArray();
        Ties = Regex.Matches(svg, @"<path d=""M \S+ (\S+) Q \S+ (\S+) ")
            .Select(match => (Number(match, 1), Number(match, 2))).ToArray();
        Beams = Regex.Matches(svg, @"<path d=""M \S+ (\S+) L ")
            .Select(match => Number(match, 1)).ToArray();
    }

    public (string Code, double X, double Y)[] Glyphs(string name) =>
        glyphs.Where(glyph => glyph.Code == codes[name]).ToArray();

    public int Count(string thing) => thing switch
    {
        "tie" => Ties.Length,
        "beam" => Beams.Length,
        _ => Glyphs(thing).Length,
    };

    static double Number(Match match, int group) =>
        double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
}
