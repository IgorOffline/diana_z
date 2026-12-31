using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>What the grids of a drawing show, from left to right: how many strings and frets they
/// have, their dots as a string and a fret counted from the top line, such as 5/3, with the finger
/// under the string or in the dot after a -, then x and o with their strings, a barre, and words
/// at the right</summary>
class FretDiagramReader : IDrawingReader
{
    /// <summary>How thick a string is, as a part of the way to the next one</summary>
    const double Thickness = 0.05;

    const string Number = @"(-?[\d.]+)";

    static readonly Regex box = new Regex(
        $@"<rect x=""{Number}"" y=""{Number}"" width=""{Number}"" height=""{Number}""");
    static readonly Regex dot = new Regex($@"<circle cx=""{Number}"" cy=""{Number}"" r=");
    static readonly Regex arch = new Regex(
        $@"stroke-linejoin=""round"" stroke-width=""[\d.]+"" d=""M {Number} {Number} C"
            + $@"(?: {Number}){{4}} {Number} {Number} C");

    /// <summary>One grid, and where it is</summary>
    class Grid
    {
        public double Left;
        public double Right;
        public double Top;
        public double Bottom;
        public double Step;

        public int StringCount()
        {
            return (int)Math.Round((Right - Left) / Step) + 1;
        }

        public int StringAt(double x)
        {
            return StringCount() - (int)Math.Round((x - Left) / Step);
        }

        public int FretAt(double y)
        {
            return (int)Math.Floor((Top - y) / Step) + 1;
        }

        public bool HasAcross(double x)
        {
            return x > Left - Step && x < Right + Step / 2;
        }

        public bool Has(double x, double y)
        {
            return HasAcross(x) && y < Top && y > Bottom;
        }
    }

    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (Grid grid in Grids(drawing))
        {
            all.Add(Describe(drawing, grid));
        }
        return string.Join(", ", all);
    }

    static List<Grid> Grids(Drawing drawing)
    {
        List<Grid> grids = new List<Grid>();
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double step = Value(match, 3) / Thickness;
            double steps = Value(match, 4) / step;
            // A string is as long as all frets and one more; a barline or stem is not
            double quarters = step / Drawing.StaffSpace * 4;
            bool isString = steps > 1.5 && IsWhole(steps) && IsWhole(quarters);
            if (!isString) continue;
            double x = Value(match, 1) + Value(match, 3) / 2;
            double bottom = Value(match, 2);
            double top = bottom + Value(match, 4);
            Grid? found = null;
            foreach (Grid grid in grids)
            {
                bool isNext = Math.Abs(grid.Left - x - step) < 1;
                if (isNext && Math.Abs(grid.Top - top) < 1) found = grid;
            }
            // They are drawn from string 1 on, which is the last one
            if (found is null)
            {
                found = new Grid();
                found.Right = x;
                grids.Add(found);
            }
            found.Left = x;
            found.Top = top;
            found.Bottom = bottom;
            found.Step = step;
        }
        grids.Sort(ByLeft);
        return grids;
    }

    static bool IsWhole(double number)
    {
        return Math.Abs(number - Math.Round(number)) < 0.001;
    }

    static int ByLeft(Grid one, Grid other)
    {
        return one.Left.CompareTo(other.Left);
    }

    static string Describe(Drawing drawing, Grid grid)
    {
        double frets = Math.Round((grid.Top - grid.Bottom) / grid.Step) - 1;
        string text = grid.StringCount() + " strings " + frets + " frets:";
        string signs = "";
        string label = "";
        Dictionary<int, string> fingers = new Dictionary<int, string>();
        foreach (Glyph letter in drawing.Letters())
        {
            // A letter starts about a third of the way before its string
            double middle = letter.X + grid.Step / 3;
            string name = ((char)Convert.ToInt32(letter.Code, 16)).ToString();
            bool isRight = letter.X > grid.Right + grid.Step / 2
                && letter.X < grid.Right + 3 * grid.Step;
            if (isRight && letter.Y < grid.Top && letter.Y > grid.Top - grid.Step) label += name;
            if (!grid.HasAcross(middle)) continue;
            int at = grid.StringAt(middle);
            bool isOver = letter.Y > grid.Top && letter.Y < grid.Top + grid.Step / 2;
            if (isOver) signs += " " + name.ToLower() + at;
            bool isUnder = letter.Y < grid.Bottom && letter.Y > grid.Bottom - 2 * grid.Step;
            if (isUnder || grid.Has(middle, letter.Y)) fingers[at] = name;
        }
        foreach (Match match in dot.Matches(drawing.Svg))
        {
            if (!grid.Has(Value(match, 1), Value(match, 2))) continue;
            int at = grid.StringAt(Value(match, 1));
            text += " " + at + "/" + grid.FretAt(Value(match, 2));
            if (fingers.ContainsKey(at)) text += "-" + fingers[at];
        }
        text += signs;
        foreach (Match match in arch.Matches(drawing.Svg))
        {
            if (!grid.Has(Value(match, 1), Value(match, 2))) continue;
            text += " barre " + grid.StringAt(Value(match, 1)) + "-"
                + grid.StringAt(Value(match, 4)) + "/" + grid.FretAt(Value(match, 2));
        }
        return label == "" ? text : text + " " + label;
    }

    static double Value(Match match, int group)
    {
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }
}
