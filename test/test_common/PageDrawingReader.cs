using System;
using System.Collections.Generic;
using System.Globalization;

// What is around the notes: staves, barlines, words and pages

/// <summary>The barline that the middle of a glyph is at, which is as wide as this</summary>
public class MarkReader : IDrawingReader
{
    readonly string name;
    readonly double width;

    // Each letter is 400 of the 1000 units of its font, which are 2.2 staff spaces, and those of a
    // mark are 1.25 times as large
    public MarkReader(string name, double width)
    {
        this.name = name;
        this.width = width;
    }

    public string Read(Drawing drawing)
    {
        double middle = drawing.Glyphs(name)[0].X + width / 2;
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            double barline = drawing.Barlines[i] + drawing.BarlineWidths[i] / 2;
            if (Math.Abs(barline - middle) < 1) return "at barline " + (i + 1);
        }
        return "at no barline";
    }
}

/// <summary>How many barlines are to the right of the first glyph with this name</summary>
public class BarlineReader : IDrawingReader
{
    readonly string name;

    public BarlineReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        int after = 0;
        foreach (double x in drawing.Barlines)
        {
            if (x > drawing.Glyphs(name)[0].X) after++;
        }
        return "barlines after it: " + after;
    }
}

/// <summary>How wide the second and the third bar are, in staff spaces</summary>
public class BarWidthReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return Width(drawing, 1) + " and " + Width(drawing, 2) + " spaces";
    }

    private static string Width(Drawing drawing, int bar)
    {
        double width = drawing.Barlines[bar] - drawing.Barlines[bar - 1];
        return Math.Round(width / Drawing.StaffSpace, 1).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>How many staves a page has, which it calls lines, and how far in front of its right
/// margin or behind it, in staff spaces, they end</summary>
public class PageReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        if (drawing.LineEnds.Count == 0) return "no page";
        SortedSet<double> ends = new SortedSet<double>();
        foreach (double end in drawing.LineEnds)
        {
            double fromMargin = (end - drawing.RightMargin) / Drawing.StaffSpace;
            // A line that ends within a tenth of a space is at the margin
            ends.Add(Math.Abs(fromMargin) < 0.1 ? 0 : Math.Round(fromMargin));
        }
        return drawing.LineEnds.Count / 5 + " lines, " + string.Join(" and ", ends)
            + " from the margin";
    }
}

/// <summary>How many glyphs with this name each line of a page has, from the top down, when all of
/// them are at the same height in their line</summary>
public class PerLineReader : IDrawingReader
{
    readonly string name;

    public PerLineReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, int> counts = new SortedDictionary<double, int>();
        foreach (Glyph glyph in drawing.Glyphs(name))
        {
            // The highest one first
            double place = -Math.Round(glyph.Y);
            counts.TryGetValue(place, out int count);
            counts[place] = count + 1;
        }
        return string.Join(" ", counts.Values);
    }
}

/// <summary>The number of a page, its highest letter, and its side of the page</summary>
public class PageNumberReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        if (letters.Count == 0) return "no number";
        Glyph highest = letters[0];
        foreach (Glyph letter in letters)
        {
            if (letter.Y > highest.Y) highest = letter;
        }
        string number = ((char)Convert.ToInt32(highest.Code, 16)).ToString();
        return number + " at the " + (highest.X < drawing.RightMargin / 2 ? "left" : "right");
    }
}

/// <summary>All words made of letters and digits, from the top down: in front of the staves, with
/// the height of their middle over the bottom line of the first staff in staff spaces, or over the
/// music, and whether they are over its middle or up to its right end</summary>
public class WordsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        letters.Sort((a, b) =>
        {
            bool isSameLine = Math.Abs(a.Y - b.Y) < 1;
            return isSameLine ? a.X.CompareTo(b.X) : b.Y.CompareTo(a.Y);
        });
        double musicEnd = 0;
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            musicEnd = Math.Max(musicEnd, drawing.Barlines[i] + drawing.BarlineWidths[i]);
        }
        List<string> found = new List<string>();
        int first = 0;
        for (int i = 1; i <= letters.Count; i++)
        {
            Glyph last = letters[i - 1];
            // Each letter is 400 wide with the room after it, in its own size
            bool goesOn = i < letters.Count && Math.Abs(letters[i].Y - last.Y) < 1
                && Math.Abs(letters[i].X - last.X - 400 * last.Scale) < 1;
            if (goesOn) continue;
            string word = "";
            for (int j = first; j < i; j++)
            {
                word += (char)Convert.ToInt32(letters[j].Code, 16);
            }
            double start = letters[first].X;
            double end = last.X + 400 * last.Scale;
            string place = "somewhere";
            if (end <= 0) place = "at " + Drawing.Spaces(last.Y + 125 * last.Scale);
            else if (Math.Abs((start + end) / 2 - musicEnd / 2) < 1) place = "over the middle";
            else if (Math.Abs(end - musicEnd) < 1) place = "up to the right end";
            else if (Math.Abs(start) < 1) place = "from the left end";
            found.Add(word + " " + place);
            first = i;
        }
        return string.Join(", ", found);
    }
}

/// <summary>How far the lowest words stand over the bottom of the page, in staff spaces</summary>
public class FootReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double lowest = double.PositiveInfinity;
        foreach (Glyph letter in drawing.Letters()) lowest = Math.Min(lowest, letter.Y);
        return Drawing.Spaces(lowest - drawing.Bottom);
    }
}

/// <summary>The barlines and repeat signs of one line of music, from left to right</summary>
public class SignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            bool isThick = drawing.BarlineWidths[i] > Drawing.StaffSpace / 3;
            parts[drawing.Barlines[i]] = isThick ? "#" : "|";
        }
        foreach (Glyph dot in drawing.Glyphs("repeat dot")) parts[dot.X] = ":";
        string signs = "";
        double last = double.NegativeInfinity;
        foreach (KeyValuePair<double, string> part in parts)
        {
            if (signs != "" && part.Key - last > 2 * Drawing.StaffSpace) signs += " ";
            signs += part.Value;
            last = part.Key;
        }
        return signs;
    }
}

/// <summary>The hooks and numbers over the endings of a repeat, from left to right</summary>
public class EndingReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (double hook in drawing.Hooks) parts[hook] = "[";
        for (int digit = 1; digit <= 4; digit++)
        {
            foreach (Glyph glyph in drawing.Glyphs("small " + digit)) parts[glyph.X] = digit + "";
        }
        foreach (Glyph dot in drawing.Glyphs("letter ."))
        {
            // Those of D.S. are under the staff
            if (dot.Y > 0) parts[dot.X] = ".";
        }
        string all = string.Join("", parts.Values);
        return all.Replace("[[", "[ [");
    }
}

/// <summary>How high the first line, every brace and every thin line at the end is, in staff
/// spaces, and how far the staves are apart</summary>
public class JoinReader : IDrawingReader
{
    // 0.45 staff spaces wide, and 0.8 in front of the staves
    const double BracketLeft = -1.25 * Drawing.StaffSpace;

    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        if (clefs.Count == 0) return "nothing is drawn";
        List<string> starts = new List<string>();
        List<string> ends = new List<string>();
        List<string> brackets = new List<string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            string height = Rounded(drawing.BarlineHeights[i]);
            if (drawing.Barlines[i] == 0) starts.Add(height);
            else if (drawing.Barlines[i] < 0) brackets.Add(Bracket(drawing, i));
            else if (drawing.BarlineWidths[i] < Drawing.StaffSpace / 3) ends.Add(height);
        }
        List<string> braces = new List<string>();
        foreach (Glyph brace in drawing.Glyphs("brace"))
        {
            // The glyph is one staff space high before it is stretched
            string place = brace.X < 0 ? "" : " inside";
            // Each glyph is 300 wide
            if (brace.X + 300 * brace.Scale < BracketLeft) place = " outside of a bracket";
            braces.Add(Rounded(brace.Scale * Drawing.StaffSpace) + place);
        }
        List<string> distances = new List<string>();
        for (int i = 1; i < clefs.Count; i++) distances.Add(Rounded(clefs[i - 1].Y - clefs[i].Y));
        string bracket = brackets.Count == 0 ? "" : "; bracket " + string.Join(" ", brackets);
        return "start " + string.Join(" ", starts) + "; brace " + string.Join(" ", braces) + bracket
            + "; end " + string.Join(" ", ends) + "; apart " + string.Join(" ", distances);
    }

    /// <summary>How high it is without the 0.2 staff spaces that it goes over and under its staves
    /// </summary>
    static string Bracket(Drawing drawing, int box)
    {
        int ends = 0;
        foreach (string end in new[] { "bracket top", "bracket bottom" })
        {
            foreach (Glyph glyph in drawing.Glyphs(end)) if (glyph.X == BracketLeft) ends++;
        }
        bool isBracket = drawing.Barlines[box] == BracketLeft && ends >= 2;
        double height = drawing.BarlineHeights[box] - 0.4 * Drawing.StaffSpace;
        return Rounded(height) + (isBracket ? "" : " without ends");
    }

    static string Rounded(double height)
    {
        return Drawing.Spaces(Math.Round(height / Drawing.StaffSpace * 2) / 2 * Drawing.StaffSpace);
    }
}

/// <summary>How far two staves are apart, by their clefs</summary>
public class StaffDistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        double distance;
        // The G clef of a piano is on the second line, and an F clef on the fourth
        if (clefs.Count > 1) distance = clefs[0].Y - clefs[1].Y;
        else distance = drawing.Glyphs("G clef")[0].Y - clefs[0].Y + 2 * Drawing.StaffSpace;
        double spaces = distance / Drawing.StaffSpace;
        return spaces > 9.01 ? "more than 9 spaces" : Math.Round(spaces) + " spaces";
    }
}
