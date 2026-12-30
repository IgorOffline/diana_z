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

    private Glyph(string code, double x, double y, double scale)
    {
        Code = code;
        X = x;
        Y = y;
        Scale = scale;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? code;
        double? x;
        double? y;
        double? scale;

        public Builder Code(string code)
        {
            this.code = code;
            return this;
        }

        public Builder X(double x)
        {
            this.x = x;
            return this;
        }

        public Builder Y(double y)
        {
            this.y = y;
            return this;
        }

        public Builder Scale(double scale)
        {
            this.scale = scale;
            return this;
        }

        public Glyph Build()
        {
            if (code is null || x is null || y is null || scale is null)
            {
                throw new InvalidOperationException("a Glyph needs its code, x, y and scale");
            }
            return new Glyph(code, x.Value, y.Value, scale.Value);
        }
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

    private Tie(double fromX, double toX, double start, double control)
    {
        FromX = fromX;
        ToX = toX;
        Start = start;
        Control = control;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? fromX;
        double? toX;
        double? start;
        double? control;

        public Builder FromX(double fromX)
        {
            this.fromX = fromX;
            return this;
        }

        public Builder ToX(double toX)
        {
            this.toX = toX;
            return this;
        }

        public Builder Start(double start)
        {
            this.start = start;
            return this;
        }

        public Builder Control(double control)
        {
            this.control = control;
            return this;
        }

        public Tie Build()
        {
            if (fromX is null || toX is null || start is null || control is null)
            {
                throw new InvalidOperationException(
                    "a Tie needs its fromX, toX, start and control");
            }
            return new Tie(fromX.Value, toX.Value, start.Value, control.Value);
        }
    }
}

/// <summary>The outer edge of a slur: where it starts and ends, and the heights that it is pulled
/// to at one and at two thirds of the way</summary>
public class Slur
{
    public readonly double FromX;
    public readonly double ToX;
    readonly double[] heights;

    private Slur(double fromX, double toX, double[] heights)
    {
        FromX = fromX;
        ToX = toX;
        this.heights = heights;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? fromX;
        double? toX;
        double[]? heights;

        public Builder FromX(double fromX)
        {
            this.fromX = fromX;
            return this;
        }

        public Builder ToX(double toX)
        {
            this.toX = toX;
            return this;
        }

        public Builder Heights(double[] heights)
        {
            this.heights = heights;
            return this;
        }

        public Slur Build()
        {
            if (fromX is null || toX is null || heights is null)
            {
                throw new InvalidOperationException("a Slur needs its fromX, toX and heights");
            }
            return new Slur(fromX.Value, toX.Value, heights);
        }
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

    private Arpeggio(double x, double low, double high, int waves)
    {
        X = x;
        Low = low;
        High = high;
        Waves = waves;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? x;
        double? low;
        double? high;
        int? waves;

        public Builder X(double x)
        {
            this.x = x;
            return this;
        }

        public Builder Low(double low)
        {
            this.low = low;
            return this;
        }

        public Builder High(double high)
        {
            this.high = high;
            return this;
        }

        public Builder Waves(int waves)
        {
            this.waves = waves;
            return this;
        }

        public Arpeggio Build()
        {
            if (x is null || low is null || high is null || waves is null)
            {
                throw new InvalidOperationException("an Arpeggio needs its x, low, high and waves");
            }
            return new Arpeggio(x.Value, low.Value, high.Value, waves.Value);
        }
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

    private ArpeggioShape(double fromX, double fromY, double toX, double toY)
    {
        FromX = fromX;
        FromY = fromY;
        ToX = toX;
        ToY = toY;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? fromX;
        double? fromY;
        double? toX;
        double? toY;

        public Builder FromX(double fromX)
        {
            this.fromX = fromX;
            return this;
        }

        public Builder FromY(double fromY)
        {
            this.fromY = fromY;
            return this;
        }

        public Builder ToX(double toX)
        {
            this.toX = toX;
            return this;
        }

        public Builder ToY(double toY)
        {
            this.toY = toY;
            return this;
        }

        public ArpeggioShape Build()
        {
            if (fromX is null || fromY is null || toX is null || toY is null)
            {
                throw new InvalidOperationException(
                    "an ArpeggioShape needs its fromX, fromY, toX and toY");
            }
            return new ArpeggioShape(fromX.Value, fromY.Value, toX.Value, toY.Value);
        }
    }
}

/// <summary>A straight line from one note to the next</summary>
public class Slide
{
    public readonly double FromX;
    public readonly double FromY;
    public readonly double ToX;
    public readonly double ToY;

    private Slide(double fromX, double fromY, double toX, double toY)
    {
        FromX = fromX;
        FromY = fromY;
        ToX = toX;
        ToY = toY;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? fromX;
        double? fromY;
        double? toX;
        double? toY;

        public Builder FromX(double fromX)
        {
            this.fromX = fromX;
            return this;
        }

        public Builder FromY(double fromY)
        {
            this.fromY = fromY;
            return this;
        }

        public Builder ToX(double toX)
        {
            this.toX = toX;
            return this;
        }

        public Builder ToY(double toY)
        {
            this.toY = toY;
            return this;
        }

        public Slide Build()
        {
            if (fromX is null || fromY is null || toX is null || toY is null)
            {
                throw new InvalidOperationException("a Slide needs its fromX, fromY, toX and toY");
            }
            return new Slide(fromX.Value, fromY.Value, toX.Value, toY.Value);
        }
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

    private Hairpin(double fromX, double toX, double fromOpen, double toOpen, double y)
    {
        Y = y;
        FromX = fromX;
        ToX = toX;
        FromOpen = fromOpen;
        ToOpen = toOpen;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        double? fromX;
        double? toX;
        double? fromOpen;
        double? toOpen;
        double? y;

        public Builder FromX(double fromX)
        {
            this.fromX = fromX;
            return this;
        }

        public Builder ToX(double toX)
        {
            this.toX = toX;
            return this;
        }

        public Builder FromOpen(double fromOpen)
        {
            this.fromOpen = fromOpen;
            return this;
        }

        public Builder ToOpen(double toOpen)
        {
            this.toOpen = toOpen;
            return this;
        }

        public Builder Y(double y)
        {
            this.y = y;
            return this;
        }

        public Hairpin Build()
        {
            if (fromX is null
                || toX is null
                || fromOpen is null
                || toOpen is null
                || y is null)
            {
                throw new InvalidOperationException(
                    "a Hairpin needs its fromX, toX, fromOpen, toOpen and y");
            }
            return new Hairpin(fromX.Value, toX.Value, fromOpen.Value, toOpen.Value, y.Value);
        }
    }
}
