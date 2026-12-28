using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>A glyph of the music font, and where it is drawn</summary>
public class Glyph
{
    public readonly string Code;
    public readonly double X;
    public readonly double Y;
    /// <summary>1 for its own size, and 2 for twice as large</summary>
    public readonly double Scale;

    public Glyph(string code, double x, double y, double scale)
    {
        Code = code;
        X = x;
        Y = y;
        Scale = scale;
    }
}

/// <summary>Where a tie starts and ends, the height it starts at, and the height it is pulled to
/// </summary>
public class Tie
{
    public readonly double FromX;
    public readonly double ToX;
    public readonly double Start;
    public readonly double Control;

    public Tie(double fromX, double toX, double start, double control)
    {
        FromX = fromX;
        ToX = toX;
        Start = start;
        Control = control;
    }
}

/// <summary>The outer edge of a slur: where it starts and ends, and the heights that it is pulled
/// to at one and at two thirds of the way</summary>
public class Slur
{
    public readonly double FromX;
    public readonly double ToX;
    readonly double[] heights;

    public Slur(double fromX, double toX, double[] heights)
    {
        FromX = fromX;
        ToX = toX;
        this.heights = heights;
    }

    /// <summary>The usual formula for such a curve (a cubic Bézier curve)</summary>
    public double HeightAt(double x)
    {
        double t = (x - FromX) / (ToX - FromX);
        double s = 1 - t;
        return s * s * s * heights[0] + 3 * s * s * t * heights[1]
            + 3 * s * t * t * heights[2] + t * t * t * heights[3];
    }
}

/// <summary>The wavy line in front of a chord, around X</summary>
public class Arpeggio
{
    public readonly double X;
    public readonly double Low;
    public readonly double High;
    public readonly int Waves;

    public Arpeggio(double x, double low, double high, int waves)
    {
        X = x;
        Low = low;
        High = high;
        Waves = waves;
    }
}

/// <summary>A straight line from one note to the next</summary>
public class Slide
{
    public readonly double FromX;
    public readonly double FromY;
    public readonly double ToX;
    public readonly double ToY;

    public Slide(double fromX, double fromY, double toX, double toY)
    {
        FromX = fromX;
        FromY = fromY;
        ToX = toX;
        ToY = toY;
    }
}

/// <summary>Where a hairpin starts and ends, and how far its lines are apart there</summary>
public class Hairpin
{
    public readonly double FromX;
    public readonly double ToX;
    public readonly double FromOpen;
    public readonly double ToOpen;

    public Hairpin(double fromX, double toX, double fromOpen, double toOpen)
    {
        FromX = fromX;
        ToX = toX;
        FromOpen = fromOpen;
        ToOpen = toOpen;
    }
}

/// <summary>What was drawn, read from the SVG</summary>
public class Drawing
{
    static readonly Regex glyphPath =
        new Regex(@"<path transform=""translate\((\S+) (\S+)\)(?: scale\((\S+)\))?[^""]*"""
            + @" [^>]*glyph-(\w+)");
    static readonly Regex tiePath = new Regex(@"<path d=""M (\S+) (\S+) Q \S+ (\S+) (\S+) ");
    static readonly Regex viewBoxSides = new Regex(@"viewBox=""(\S+) \S+ (\S+) ");
    // The first group is how far a system on a page is moved to the right
    const string SystemStart = @"<g transform=""(?:translate\((\S+) 0\)|scale)";
    static readonly Regex viewBox = new Regex(@"viewBox=""\S+ (\S+) ");
    static readonly Regex slurPath =
        new Regex(@"<path d=""M (\S+) (\S+) C \S+ (\S+) \S+ (\S+) (\S+) (\S+) C ");
    static readonly Regex hairpinPath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+) L (\S+) (\S+) M \S+ (\S+) L \S+ ([^""]+)""");
    // Each wave has two curves
    static readonly Regex wavePath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+)(?: Q \S+ \S+ \S+ ([^"" ]+))+""");
    static readonly Regex slidePath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+) L (\S+) ([^"" ]+)""");
    static readonly Regex beamPath = new Regex(@"<path d=""M (\S+) (\S+) L (\S+) ");

    static readonly Regex box = new Regex(@"<rect x=""(\S+)"" [^>]*width=""(\S+)"" height=""(\S+)""");
    static readonly Regex fullBox =
        new Regex(@"<rect x=""(\S+)"" y=""(\S+)"" width=""(\S+)"" height=""(\S+)""");

    // 0.12 staff spaces thick
    static readonly Regex pedalLine =
        new Regex(@"<rect x=""(\S+)"" y=""-[^>]*height=""(?:30|29\.99\d*|30\.00\d*)""");

    readonly List<Glyph> glyphs = new List<Glyph>();
    readonly List<double> boxHeights = new List<double>();

    /// <summary>Between two staff lines, in the 1000 units per em of the test's font</summary>
    public const double StaffSpace = 250;

    public readonly List<Tie> Ties = new List<Tie>();
    public readonly List<Slur> Slurs = new List<Slur>();
    /// <summary>The right ends of the brackets with an 8, 15 or 22</summary>
    public readonly List<double> OctaveHooks = new List<double>();
    public readonly List<Arpeggio> Arpeggios = new List<Arpeggio>();
    public readonly List<Slide> Slides = new List<Slide>();
    public readonly List<Hairpin> Hairpins = new List<Hairpin>();

    /// <summary>How long each dash after a word such as cresc. is, and where they start</summary>
    public const double DashLength = 0.6 * StaffSpace;
    public readonly List<double> Dashes = new List<double>();

    /// <summary>Where the brackets for the middle pedal start, which are under the staff</summary>
    public readonly List<double> PedalLines = new List<double>();

    /// <summary>The hyphens of lyrics, 0.12 staff spaces thick, and their lines under held notes,
    /// 0.08 thick: where each starts and ends, from left to right, and the SVG's height</summary>
    public readonly List<double[]> Hyphens = new List<double[]>();
    public readonly List<double[]> HeldLines = new List<double[]>();

    /// <summary>The upper edge of the picture; the SVG measures down, and the glyphs up</summary>
    public readonly double Top;

    /// <summary>Where the music of a page ends when it fills its line: as far from the edge as
    /// where it starts</summary>
    public readonly double RightMargin;

    public readonly List<double> LineEnds = new List<double>();

    /// <summary>Where the upright boxes are; beamed notes and chords have upright stems too, so
    /// these are the barlines only in music without them</summary>
    public readonly List<double> Barlines = new List<double>();
    public readonly List<double> BarlineWidths = new List<double>();
    public readonly List<double> BarlineHeights = new List<double>();

    /// <summary>Where the brackets over the endings of a repeat have a hook</summary>
    public readonly List<double> Hooks = new List<double>();

    /// <summary>The height each beam starts at</summary>
    public readonly List<double> Beams = new List<double>();

    /// <summary>From left to right, where each of them starts and ends</summary>
    public readonly List<double> BeamStarts = new List<double>();
    public readonly List<double> BeamEnds = new List<double>();

    public Drawing(string svg)
    {
        if (svg == "") return;
        Top = -Number(viewBox.Match(svg), 1);
        Match sides = viewBoxSides.Match(svg);
        RightMargin = Number(sides, 2) + 2 * Number(sides, 1);
        foreach (Match system in Regex.Matches(svg, SystemStart + @"(?:(?!<g ).)*"))
        {
            double right = system.Groups[1].Success ? Number(system, 1) : 0;
            foreach (Match line in box.Matches(system.Value))
            {
                // Nothing else is so wide and so low
                bool isLine = Number(line, 2) > 5 * StaffSpace && Number(line, 3) < 40;
                if (isLine) LineEnds.Add(right + Number(line, 1) + Number(line, 2));
            }
        }
        foreach (Match match in glyphPath.Matches(svg))
        {
            double scale = match.Groups[3].Success ? Number(match, 3) : 1;
            glyphs.Add(new Glyph(match.Groups[4].Value, Number(match, 1), Number(match, 2),
                scale));
        }
        foreach (Match match in tiePath.Matches(svg))
        {
            Ties.Add(new Tie(Number(match, 1), Number(match, 4), Number(match, 2),
                Number(match, 3)));
        }
        foreach (Match match in slurPath.Matches(svg))
        {
            double[] heights =
            {
                Number(match, 2), Number(match, 3), Number(match, 4), Number(match, 6)
            };
            Slurs.Add(new Slur(Number(match, 1), Number(match, 5), heights));
        }
        foreach (Match match in hairpinPath.Matches(svg))
        {
            double fromOpen = Number(match, 2) - Number(match, 5);
            double toOpen = Number(match, 4) - Number(match, 6);
            Hairpins.Add(new Hairpin(Number(match, 1), Number(match, 3), fromOpen, toOpen));
        }
        foreach (Match match in wavePath.Matches(svg))
        {
            // The last curve ends at the top
            Arpeggios.Add(new Arpeggio(Number(match, 1), Number(match, 2), Number(match, 3),
                match.Groups[3].Captures.Count / 2));
        }
        foreach (Match match in slidePath.Matches(svg))
        {
            Slides.Add(new Slide(
                Number(match, 1), Number(match, 2), Number(match, 3), Number(match, 4)));
        }
        foreach (Match match in pedalLine.Matches(svg)) PedalLines.Add(Number(match, 1));
        foreach (Match match in fullBox.Matches(svg))
        {
            double width = Number(match, 3);
            double height = Number(match, 4);
            if (width < height) continue;
            double[] line = { Number(match, 1), Number(match, 1) + width, Number(match, 2) };
            if (Math.Abs(height - 0.12 * StaffSpace) < 0.01) Hyphens.Add(line);
            if (Math.Abs(height - 0.08 * StaffSpace) < 0.01) HeldLines.Add(line);
        }
        foreach (Match match in box.Matches(svg))
        {
            boxHeights.Add(Number(match, 3));
            if (Math.Abs(Number(match, 3) - 2 * StaffSpace) < 0.01)
            {
                Hooks.Add(Number(match, 1));
                continue;
            }
            if (Math.Abs(Number(match, 3) - 0.8 * StaffSpace) < 0.01)
            {
                OctaveHooks.Add(Number(match, 1));
                continue;
            }
            bool isDash = Math.Abs(Number(match, 2) - DashLength) < 0.01
                && Math.Abs(Number(match, 3) - 0.11 * StaffSpace) < 0.01;
            if (isDash) Dashes.Add(Number(match, 1));
            if (Number(match, 3) <= Number(match, 2)) continue;
            Barlines.Add(Number(match, 1));
            BarlineWidths.Add(Number(match, 2));
            BarlineHeights.Add(Number(match, 3));
        }
        foreach (Match match in beamPath.Matches(svg))
        {
            BeamStarts.Add(Number(match, 1));
            Beams.Add(Number(match, 2));
            BeamEnds.Add(Number(match, 3));
        }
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

    /// <summary>The glyphs of the text fonts</summary>
    public List<Glyph> Letters()
    {
        List<Glyph> found = new List<Glyph>();
        foreach (Glyph glyph in glyphs)
        {
            // Those of the music font come later
            if (Convert.ToInt32(glyph.Code, 16) < 0xE000) found.Add(glyph);
        }
        return found;
    }

    public bool HasBoxOfHeight(double wanted)
    {
        foreach (double height in boxHeights)
        {
            if (Math.Abs(height - wanted) < 0.01) return true;
        }
        return false;
    }

    public double LongestBox()
    {
        double longest = 0;
        foreach (double height in boxHeights) longest = Math.Max(longest, height);
        return longest;
    }

    /// <summary>1062.5 -> 4.25, a height in staff spaces</summary>
    public static string Spaces(double height)
    {
        return (height / StaffSpace).ToString("0.##", CultureInfo.InvariantCulture);
    }

    public int Count(string thing)
    {
        if (thing == "tie") return Ties.Count;
        if (thing == "octave hook") return OctaveHooks.Count;
        if (thing == "pedal line") return PedalLines.Count;
        if (thing == "arpeggio") return Arpeggios.Count;
        if (thing == "slide") return Slides.Count;
        if (thing == "slur") return Slurs.Count;
        if (thing == "beam") return Beams.Count;
        if (thing == "barline") return Barlines.Count;
        if (thing == "hook") return Hooks.Count;
        return Glyphs(thing).Count;
    }

    /// <summary>The code points of the music font</summary>
    static string Code(string name)
    {
        if (name.StartsWith("letter ")) return ((int)name[7]).ToString("X");
        switch (name)
        {
            case "brace": return "E000";
            case "G clef": return "E050";
            case "C clef": return "E05C";
            case "F clef": return "E062";
            case "small G clef": return "E07A";
            case "small C clef": return "E07B";
            case "small F clef": return "E07C";
            case "clef 8": return "E07D";
            case "clef 15": return "E07E";
            case "digit 1": return "E081";
            case "digit 2": return "E082";
            case "digit 3": return "E083";
            case "digit 4": return "E084";
            case "digit 8": return "E088";
            case "common time": return "E08A";
            case "cut time": return "E08B";
            case "head": return "E0A4";
            case "double whole head": return "E0A0";
            case "whole head": return "E0A2";
            case "half head": return "E0A3";
            case "eighth flag up": return "E240";
            case "eighth flag down": return "E241";
            case "sixteenth flag up": return "E242";
            case "thirty-second flag up": return "E244";
            case "64th flag up": return "E246";
            case "64th flag down": return "E247";
            case "128th flag up": return "E248";
            case "128th flag down": return "E249";
            case "double whole": return "E1D0";
            case "whole": return "E1D2";
            case "half stem up": return "E1D3";
            case "half stem down": return "E1D4";
            case "quarter stem up": return "E1D5";
            case "quarter stem down": return "E1D6";
            case "eighth stem up": return "E1D7";
            case "eighth stem down": return "E1D8";
            case "thirty-second stem up": return "E1DB";
            case "64th stem down": return "E1DE";
            case "128th stem up": return "E1DF";
            case "128th stem down": return "E1E0";
            case "dot": return "E1E7";
            case "flat": return "E260";
            case "natural": return "E261";
            case "sharp": return "E262";
            case "left parenthesis": return "E26A";
            case "right parenthesis": return "E26B";
            case "double sharp": return "E263";
            case "double flat": return "E264";
            case "natural flat": return "E267";
            case "natural sharp": return "E268";
            case "whole rest": return "E4E3";
            case "quarter rest": return "E4E5";
            case "eighth rest": return "E4E6";
            case "sixteenth rest": return "E4E7";
            case "thirty-second rest": return "E4E8";
            case "64th rest": return "E4E9";
            case "128th rest": return "E4EA";
            case "double whole rest": return "E4E2";
            case "triplet": return "E883";
            case "tremolo 1": return "E220";
            case "tremolo 2": return "E221";
            case "tremolo 3": return "E222";
            case "tremolo 4": return "E223";
            case "tuplet 0": return "E880";
            case "tuplet 1": return "E881";
            case "tuplet 5": return "E885";
            case "tuplet 7": return "E887";
            case "small 0": return "E880";
            case "small 1": return "E881";
            case "small 2": return "E882";
            case "small 3": return "E883";
            case "small 4": return "E884";
            case "small 9": return "E889";
            case "tempo quarter": return "ECA5";
            case "tempo whole": return "ECA2";
            case "tempo sixteenth": return "ECA9";
            case "tempo eighth": return "ECA7";
            case "tempo thirty-second": return "ECAB";
            case "tempo dot": return "ECB7";
            case "accent above": return "E4A0";
            case "accent below": return "E4A1";
            case "staccato above": return "E4A2";
            case "staccato below": return "E4A3";
            case "tenuto above": return "E4A4";
            case "wedge below": return "E4A7";
            case "marcato above": return "E4AC";
            case "marcato below": return "E4AD";
            case "portato below": return "E4B3";
            case "fermata": return "E4C0";
            case "fermata below": return "E4C1";
            case "pedal": return "E650";
            case "segno": return "E047";
            case "chord diminished": return "E870";
            case "chord half diminished": return "E871";
            case "chord major seventh": return "E873";
            case "coda": return "E048";
            case "star": return "E655";
            case "long fermata": return "E4C8";
            case "down bow": return "E610";
            case "down bow below": return "E611";
            case "up bow below": return "E613";
            case "grace slash": return "E564";
            case "grace slash below": return "E565";
            case "trill": return "E566";
            case "trill wave": return "EAA4";
            case "mordent": return "E56D";
            case "turn": return "E567";
            case "open": return "E5E7";
            case "harmonic": return "E614";
            case "finger 0": return "ED10";
            case "finger 1": return "ED11";
            case "finger 2": return "ED12";
            case "finger 3": return "ED13";
            case "finger 4": return "ED14";
            case "up bow": return "E612";
            case "8": return "E510";
            case "15": return "E514";
            case "22": return "E517";
            case "breath": return "E4CE";
            case "caesura": return "E4D1";
            case "repeat dot": return "E044";
            case "p": return "E520";
            case "mf": return "E52D";
            case "sfz": return "E539";
            case "fff": return "E530";
            default: throw new ArgumentException("no glyph " + name);
        }
    }

    static double Number(Match match, int group)
    {
        // With a decimal point, whatever country the computer is set to
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }
}
