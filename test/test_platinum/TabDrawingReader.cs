using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>The numbers of a single staff for strings from left to right, and from the highest
/// string down, with a comma between two lines of music: the string and the fret, as in 5/3; small
/// ones are in ' ', and those on a line that is not cut for them have a ! after them</summary>
class TabReader : IDrawingReader
{
    /// <summary>Between two strings</summary>
    public const double Distance = 1.5 * Drawing.StaffSpace;

    /// <summary>How large the digits of usual notes are</summary>
    const double Scale = 0.4375;

    static readonly Regex box = new Regex(
        @"<rect x=""([-\d.]+)"" y=""([-\d.]+)"" width=""([-\d.]+)"" height=""([-\d.]+)""");

    readonly int stringCount;

    public TabReader(int stringCount)
    {
        this.stringCount = stringCount;
    }

    public string Read(Drawing drawing)
    {
        List<double> heights = new List<double>();
        foreach (Match match in box.Matches(drawing.Svg))
        {
            bool isLine = Number(match, 4) < Drawing.StaffSpace / 5;
            double middle = Math.Round(Number(match, 2) + Number(match, 4) / 2);
            if (isLine && !heights.Contains(middle)) heights.Add(middle);
        }
        heights.Sort();
        List<string> systems = new List<string>();
        foreach (double bottom in heights)
        {
            bool isBottom = !heights.Contains(bottom - Distance);
            for (int i = 1; i < stringCount; i++)
            {
                isBottom &= heights.Contains(bottom + i * Distance);
            }
            if (isBottom) systems.Insert(0, Staff(drawing, bottom));
        }
        return string.Join(", ", systems);
    }

    string Staff(Drawing drawing, double bottom)
    {
        // The middle of each number on its string, and what is written there
        SortedDictionary<double, SortedDictionary<int, string>> columns =
            new SortedDictionary<double, SortedDictionary<int, string>>();
        List<Glyph> letters = drawing.Letters();
        letters.Sort(ByPlace);
        for (int i = 0; i < letters.Count; i++)
        {
            Glyph letter = letters[i];
            double size = letter.Scale / Scale;
            double height = letter.Y + 150 * size - bottom;
            int line = (int)Math.Round(height / Distance);
            bool isNumber = Math.Abs(height - line * Distance) < 1 && line < stringCount;
            if (!isNumber || line < 0) continue;
            string text = "";
            double start = letter.X;
            double end = start;
            while (i < letters.Count && Math.Abs(letters[i].X - end) < 1
                && Math.Abs(letters[i].Y - letter.Y) < 1)
            {
                text += (char)Convert.ToInt32(letters[i].Code, 16);
                end = letters[i].X + 400 * letter.Scale;
                i++;
            }
            i--;
            text = stringCount - line + "/" + text;
            if (size < 0.9) text = "'" + text + "'";
            if (IsOnLine(drawing, (start + end) / 2, bottom + line * Distance)) text += "!";
            double middle = Math.Round((start + end) / 2);
            if (!columns.ContainsKey(middle)) columns[middle] = new SortedDictionary<int, string>();
            columns[middle][-line] = text;
        }
        List<string> all = new List<string>();
        foreach (SortedDictionary<int, string> column in columns.Values)
        {
            all.Add(string.Join("+", column.Values));
        }
        return string.Join(" ", all);
    }

    static bool IsOnLine(Drawing drawing, double x, double y)
    {
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double left = Number(match, 1);
            double low = Number(match, 2);
            bool isAtHeight = low < y && y < low + Number(match, 4);
            if (isAtHeight && left < x && x < left + Number(match, 3)) return true;
        }
        return false;
    }

    static double Number(Match match, int group)
    {
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }

    static int ByPlace(Glyph one, Glyph other)
    {
        bool isSameLine = Math.Abs(one.Y - other.Y) < 1;
        return isSameLine ? one.X.CompareTo(other.X) : other.Y.CompareTo(one.Y);
    }
}

/// <summary>How many stems there are on a staff for strings, and how many of them go through the
/// middle of a number</summary>
class TabStemReader : IDrawingReader
{
    static readonly Regex box = new Regex(
        @"<rect x=""([-\d.]+)"" y=""([-\d.]+)"" width=""([-\d.]+)"" height=""([-\d.]+)""");

    public string Read(Drawing drawing)
    {
        int stems = 0;
        int through = 0;
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double[] sides = new double[4];
            for (int i = 0; i < 4; i++)
            {
                sides[i] = double.Parse(match.Groups[i + 1].Value, CultureInfo.InvariantCulture);
            }
            // Lines are lower, and barlines are as high as the whole staff
            bool isStem = sides[2] < Drawing.StaffSpace / 5 && sides[3] > Drawing.StaffSpace
                && sides[3] < 5 * TabReader.Distance;
            if (!isStem) continue;
            stems++;
            foreach (Glyph letter in drawing.Letters())
            {
                double middle = letter.Y + 150;
                if (sides[1] < middle && middle < sides[1] + sides[3]) through++;
            }
        }
        return stems + " stems, " + through + " through numbers";
    }
}
