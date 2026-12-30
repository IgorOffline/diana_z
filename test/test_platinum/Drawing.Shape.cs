using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// What a drawing is made of: glyphs, ties, slurs, arpeggios, slides and hairpins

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

/// <summary>A tie or slur of dashes or dots: the outer edge of each one, from left to right
/// </summary>
public class DashedCurve
{
    public readonly List<Tie> Dashes = new List<Tie>();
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

/// <summary>An arrow, a bracket or a parenthesis in front of a chord: its first point, and its
/// second one or the one it is bent by</summary>
public class ArpeggioShape
{
    public readonly double FromX;
    public readonly double FromY;
    public readonly double ToX;
    public readonly double ToY;

    public ArpeggioShape(double fromX, double fromY, double toX, double toY)
    {
        FromX = fromX;
        FromY = fromY;
        ToX = toX;
        ToY = toY;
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
    public readonly double Y;

    public Hairpin(double fromX, double toX, double fromOpen, double toOpen, double y)
    {
        Y = y;
        FromX = fromX;
        ToX = toX;
        FromOpen = fromOpen;
        ToOpen = toOpen;
    }
}
