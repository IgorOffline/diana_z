using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>The numbers and words of figured bass under a staff, row by row from the top down: each
/// with the note that it is at, counted from 1, and each line with the notes from and to which it
/// goes, as in 6(1) 1-2, 4(1) 3(2)</summary>
class FigureRowReader : IDrawingReader
{
    // Rows are at least one and a half staff spaces apart
    const double RowHeight = 1.5 * Drawing.StaffSpace;

    static readonly Regex box = new Regex(
        @"<rect x=""([-\d.]+)"" y=""([-\d.]+)"" width=""([-\d.]+)"" height=""([-\d.]+)""");

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("quarter stem down");
        SortedDictionary<double, List<KeyValuePair<double, string>>> rows =
            new SortedDictionary<double, List<KeyValuePair<double, string>>>();
        double top = double.NegativeInfinity;
        List<Glyph> letters = new List<Glyph>();
        foreach (Glyph letter in drawing.Letters())
        {
            if (letter.Y > -Drawing.StaffSpace) continue;
            letters.Add(letter);
            top = Math.Max(top, letter.Y);
        }
        foreach (Glyph letter in letters)
        {
            char name = (char)Convert.ToInt32(letter.Code, 16);
            string text = name + "(" + NoteAt(heads, letter.X) + ")";
            Add(rows, Row(top, letter.Y), letter.X, text);
        }
        foreach (Match match in box.Matches(drawing.Svg))
        {
            double x = Number(match, 1);
            double y = Number(match, 2);
            double width = Number(match, 3);
            // Neither one through a ledger line nor a part of a bracket
            bool isLine = width > 0.7 * Drawing.StaffSpace && Number(match, 4) < width / 4;
            if (!isLine || y > top + Drawing.StaffSpace) continue;
            string text = NoteAt(heads, x) + "-" + NoteAt(heads, x + width);
            Add(rows, Row(top, y - Drawing.StaffSpace / 2), x, text);
        }
        List<string> all = new List<string>();
        foreach (List<KeyValuePair<double, string>> row in rows.Values)
        {
            row.Sort(ByPlace);
            List<string> texts = new List<string>();
            foreach (KeyValuePair<double, string> each in row) texts.Add(each.Value);
            all.Add(string.Join(" ", texts));
        }
        return string.Join(", ", all);
    }

    static double Number(Match match, int group)
    {
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }

    static int ByPlace(KeyValuePair<double, string> one, KeyValuePair<double, string> other)
    {
        return one.Key.CompareTo(other.Key);
    }

    static double Row(double top, double y)
    {
        return Math.Round((top - y) / RowHeight);
    }

    static void Add(
        SortedDictionary<double, List<KeyValuePair<double, string>>> rows,
        double row, double x, string text)
    {
        if (!rows.ContainsKey(row)) rows[row] = new List<KeyValuePair<double, string>>();
        rows[row].Add(new KeyValuePair<double, string>(x, text));
    }

    /// <summary>The last note that starts at this place or before it</summary>
    static int NoteAt(List<Glyph> heads, double x)
    {
        int note = 0;
        foreach (Glyph head in heads)
        {
            if (head.X < x + Drawing.StaffSpace / 10) note++;
        }
        return note;
    }
}
