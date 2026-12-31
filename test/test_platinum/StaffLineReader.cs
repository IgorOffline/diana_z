using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>What is on each staff from left to right, from the top one down: ( and ) where its five
/// lines start and stop, | for each line of a barline, x for each note and 'clef' for a small clef,
/// as in (x x) x | (x |), (x x |)</summary>
class StaffLineReader : IDrawingReader
{
    static readonly Regex box = new Regex(
        @"<rect x=""([-\d.]+)"" y=""([-\d.]+)"" width=""([-\d.]+)"" height=""([-\d.]+)""");

    readonly Dictionary<string, string> signs = new Dictionary<string, string>();

    public StaffLineReader()
    {
        signs["quarter stem down"] = "x";
        signs["small G clef"] = "clef";
        signs["small F clef"] = "clef";
    }

    public string Read(Drawing drawing)
    {
        // The staff lines from left to right by how high they are, and the barlines
        SortedDictionary<double, List<double[]>> lines =
            new SortedDictionary<double, List<double[]>>();
        List<double[]> barlines = new List<double[]>();
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double[] sides = new double[4];
            for (int i = 0; i < 4; i++)
            {
                sides[i] = double.Parse(match.Groups[i + 1].Value, CultureInfo.InvariantCulture);
            }
            if (sides[3] >= 4 * Drawing.StaffSpace)
            {
                barlines.Add(sides);
            }
            else if (sides[2] > Drawing.StaffSpace && sides[3] < Drawing.StaffSpace / 5)
            {
                double y = Math.Round(sides[1]);
                if (!lines.ContainsKey(y)) lines[y] = new List<double[]>();
                lines[y].Add(sides);
            }
        }
        List<string> staves = new List<string>();
        foreach (double y in lines.Keys)
        {
            // Ledger lines have no four others over them
            bool isBottom = !lines.ContainsKey(y - Drawing.StaffSpace);
            for (int i = 1; i < 5; i++)
            {
                isBottom &= lines.ContainsKey(y + i * Drawing.StaffSpace);
            }
            if (isBottom) staves.Insert(0, Staff(drawing, y, lines[y], barlines));
        }
        return string.Join(", ", staves);
    }

    string Staff(Drawing drawing, double y, List<double[]> lines, List<double[]> barlines)
    {
        double middle = y + 2 * Drawing.StaffSpace;
        // What starts at the same place as the lines is after their start
        List<KeyValuePair<double, string>> all = new List<KeyValuePair<double, string>>();
        foreach (double[] line in lines)
        {
            all.Add(new KeyValuePair<double, string>(line[0] - 1, "("));
            all.Add(new KeyValuePair<double, string>(line[0] + line[2] + 1, ")"));
        }
        foreach (double[] barline in barlines)
        {
            bool isHere = barline[1] < middle && middle < barline[1] + barline[3];
            if (isHere) all.Add(new KeyValuePair<double, string>(barline[0], "|"));
        }
        foreach (KeyValuePair<string, string> sign in signs)
        {
            foreach (Glyph glyph in drawing.Glyphs(sign.Key))
            {
                if (Math.Abs(glyph.Y - middle) > 4 * Drawing.StaffSpace) continue;
                all.Add(new KeyValuePair<double, string>(glyph.X, sign.Value));
            }
        }
        all.Sort(ByPlace);
        List<string> texts = new List<string>();
        foreach (KeyValuePair<double, string> each in all) texts.Add(each.Value);
        return string.Join(" ", texts).Replace("( ", "(").Replace(" )", ")");
    }

    static int ByPlace(KeyValuePair<double, string> one, KeyValuePair<double, string> other)
    {
        return one.Key.CompareTo(other.Key);
    }
}
