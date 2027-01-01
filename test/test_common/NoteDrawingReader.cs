using System;
using System.Collections.Generic;
using System.Globalization;

// What is drawn for notes and rests themselves: heads, stems, beams, accidentals and tuplets

/// <summary>From left to right, which way the stem of each beamed note goes, and how many beams are
/// between the staves</summary>
public class CrossingBeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        heads.Sort((one, other) => one.X.CompareTo(other.X));
        string stems = "";
        foreach (Glyph head in heads)
        {
            // A stem that goes up is at the right edge of its head, which is 300 wide
            bool isUp = false;
            foreach (double x in drawing.Barlines)
            {
                if (Math.Abs(x - (head.X + 270)) < 0.1) isUp = true;
            }
            stems += isUp ? "up " : "down ";
        }
        int between = 0;
        foreach (double beam in drawing.Beams)
        {
            // The lower staff is nine spaces under the upper one
            if (beam < 0 && beam > -5 * Drawing.StaffSpace) between++;
        }
        return stems + "with " + between + " of " + drawing.Beams.Count + " beams between";
    }
}

/// <summary>How many of each glyph there are and how large, and how many stems, ledger lines,
/// beams, ties and hooks of brackets</summary>
public class LookReader : IDrawingReader
{
    static readonly string[] names =
    {
        "head", "half head", "whole head", "half stem down", "quarter stem up",
        "quarter stem down", "eighth stem up", "eighth stem down", "sharp", "dot",
        "eighth flag up", "eighth flag down", "whole rest", "half rest", "quarter rest",
        "eighth rest", "sixteenth rest", "p", "staccato above", "staccato below", "fermata",
        "triplet",
    };

    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (string name in names)
        {
            SortedDictionary<double, int> counts = new SortedDictionary<double, int>();
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double size = Math.Round(100 * glyph.Scale);
                if (!counts.ContainsKey(size)) counts.Add(size, 0);
                counts[size]++;
            }
            foreach (KeyValuePair<double, int> one in counts)
            {
                string size = one.Key == 100 ? "" : " at " + one.Key + "%";
                all.Add(one.Value + " " + name + size);
            }
        }
        int stems = 0;
        foreach (double width in drawing.BarlineWidths)
        {
            if (Math.Abs(width - 0.12 * Drawing.StaffSpace) < 0.1) stems++;
        }
        Add(all, stems, "stem");
        Add(all, drawing.LedgerLines.Count, "ledger line");
        Add(all, drawing.Beams.Count, "beam");
        Add(all, drawing.Ties.Count, "tie");
        Add(all, drawing.Hooks.Count, "hook");
        return string.Join(", ", all);
    }

    static void Add(List<string> all, int count, string name)
    {
        if (count > 0) all.Add(count + " " + name);
    }
}

/// <summary>Whether the bracket of the only tuplet goes up, down or neither</summary>
public class TiltReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        if (drawing.Tilts.Count == 0) return "flat";
        return drawing.Tilts[0] > 0 ? "up" : "down";
    }
}

/// <summary>How far the last two barlines are apart, in staff spaces</summary>
public class LastBarReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<double> all = new List<double>(drawing.Barlines);
        all.Sort();
        return Drawing.Spaces(all[all.Count - 1] - all[all.Count - 2]);
    }
}

/// <summary>How far the first small G clef is in front of the last glyph with some name, in staff
/// spaces</summary>
public class SmallClefReader : IDrawingReader
{
    readonly string name;

    public SmallClefReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>(drawing.Glyphs(name));
        double clef = new List<Glyph>(drawing.Glyphs("small G clef"))[0].X;
        return Drawing.Spaces(notes[notes.Count - 1].X - clef);
    }
}

/// <summary>How many different places from left to right the whole rests have</summary>
public class RestColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedSet<double> places = new SortedSet<double>();
        foreach (Glyph rest in drawing.Glyphs("whole rest")) places.Add(Math.Round(rest.X));
        return places.Count + " columns";
    }
}

/// <summary>From left to right, which way the stems of the beamed notes go</summary>
public class HandStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        string all = new CrossingBeamReader().Read(drawing);
        return all.Substring(0, all.IndexOf(" with"));
    }
}

/// <summary>From the highest quarter to the lowest, its stem, and how far it is to the right of the
/// leftmost one, in hundredths of a head</summary>
public class BothStemsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem up");
        int upCount = notes.Count;
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        double left = double.MaxValue;
        foreach (Glyph note in notes) left = Math.Min(left, note.X);
        List<string> all = new List<string>();
        for (int i = 0; i < notes.Count; i++)
        {
            double right = Math.Round((notes[i].X - left) / 3);
            all.Add((i < upCount ? "up" : "down") + " at " + right);
        }
        return string.Join(", ", all);
    }
}

/// <summary>Whether a half note is right above the first or the second quarter</summary>
public class ColumnReader : IDrawingReader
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

/// <summary>Where a quarter with its stem down is from one with its stem up</summary>
public class BesideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs("quarter stem up")[0].X;
        double down = drawing.Glyphs("quarter stem down")[0].X;
        if (Math.Abs(up - down) < 0.01) return "same";
        return down > up ? "second right" : "second left";
    }
}

/// <summary>Where the heads are from the leftmost one, in heads: 0.5 for half a head to the right
/// of it; with the steps of those that are there</summary>
public class HeadColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        const double HeadWidth = 300;
        SortedDictionary<double, List<int>> columns = new SortedDictionary<double, List<int>>();
        List<Glyph> heads = new List<Glyph>();
        foreach (string name in new[] { "head", "quarter stem up", "quarter stem down", "whole" })
        {
            heads.AddRange(drawing.Glyphs(name));
        }
        double left = double.MaxValue;
        foreach (Glyph head in heads)
        {
            left = Math.Min(left, head.X);
        }
        foreach (Glyph head in heads)
        {
            double x = Math.Round((head.X - left) / HeadWidth, 1);
            if (!columns.ContainsKey(x)) columns[x] = new List<int>();
            columns[x].Add((int)Math.Round(head.Y / (Drawing.StaffSpace / 2)));
        }
        List<string> parts = new List<string>();
        foreach (KeyValuePair<double, List<int>> column in columns)
        {
            column.Value.Sort();
            parts.Add(column.Key.ToString(CultureInfo.InvariantCulture) + ": "
                + string.Join(" ", column.Value));
        }
        return string.Join(", ", parts);
    }
}

/// <summary>How many beams there are, and how many of them are over all heads</summary>
public class BeamsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int over = 0;
        foreach (double beam in drawing.Beams)
        {
            bool isOver = true;
            foreach (Glyph head in drawing.Glyphs("head"))
            {
                if (beam < head.Y) isOver = false;
            }
            if (isOver) over++;
        }
        return drawing.Beams.Count + " beams, " + over + " over all heads";
    }
}

/// <summary>Where each head of a chord is from the one below it</summary>
public class HeadReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        List<string> places = new List<string>();
        for (int i = 1; i < heads.Count; i++) places.Add(Place(heads[i - 1], heads[i]));
        return string.Join("; ", places);
    }

    static string Place(Glyph lower, Glyph upper)
    {
        string height = lower.Y < upper.Y ? "below" : "not below";
        if (upper.X > lower.X) return height + ", right";
        if (upper.X < lower.X) return height + ", left";
        return height + ", same";
    }
}

/// <summary>Whether there is a bracket: its hooks are the only boxes as high as 0.7 staff spaces
/// </summary>
public class BracketReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return drawing.HasBoxOfHeight(0.7 * Drawing.StaffSpace) ? "bracket" : "no bracket";
    }
}

/// <summary>Where the 3 of a triplet is from its notes</summary>
public class TripletReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double digit = drawing.Glyphs("triplet")[0].Y;
        foreach (string name in new string[] { "head", "quarter stem up", "quarter stem down" })
        {
            foreach (Glyph note in drawing.Glyphs(name)) return digit > note.Y ? "above" : "below";
        }
        return "no notes";
    }
}

/// <summary>How far the first quarter note is above the bottom line</summary>
public class HighReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        return Math.Round(notes[0].Y / (Drawing.StaffSpace / 2)) + " steps up";
    }
}

/// <summary>Where each beam starts, when the stems go down from the left of their heads</summary>
public class TremoloBeamReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    readonly string head;

    public TremoloBeamReader(string head)
    {
        this.head = head;
    }

    public string Read(Drawing drawing)
    {
        double left = drawing.Glyphs(head)[0].X;
        List<string> places = new List<string>();
        foreach (double start in drawing.BeamStarts)
        {
            if (Math.Abs(start - left) < 1) places.Add("at the stem");
            else places.Add(start > left + Width ? "after the head" : "apart");
        }
        return string.Join(", ", places);
    }
}

/// <summary>Whether the lines of a tremolo are above or below the head of their note</summary>
public class TremoloReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double head = 0;
        foreach (string name in new string[] { "head", "whole head" })
        {
            foreach (Glyph note in drawing.Glyphs(name)) head = note.Y;
        }
        double lines = drawing.Glyphs("tremolo 2")[0].Y;
        return lines > head ? "above" : "below";
    }
}

/// <summary>Where the first whole rest, or another glyph, is in the second bar</summary>
public class BarRestReader : IDrawingReader
{
    readonly string name;

    public BarRestReader(string name = "whole rest")
    {
        this.name = name;
    }

    const double Width = 300;

    public string Read(Drawing drawing)
    {
        List<double> barlines = drawing.Barlines.FindAll(x => x > 0);
        double first = barlines[0];
        double second = barlines.Find(x => x > first);
        double middle = (first + second) / 2;
        double distance = drawing.Glyphs(name)[0].X + Width / 2 - middle;
        if (Math.Abs(distance) < 25) return "in the middle of bar 2";
        return distance < 0 ? "left of the middle" : "right of the middle";
    }
}

/// <summary>The rests in each bar of the first line of music on its top staff, with the number over
/// them: W is a whole rest, D a double whole one, L and M those of four and eight whole ones, and
/// = a thick line; - is a bar without any</summary>
public class ManyRestReader : IDrawingReader
{
    const string Signs = "MLDW";

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> numbers = new SortedDictionary<double, string>();
        SortedDictionary<double, string> rests = new SortedDictionary<double, string>();
        for (int digit = 0; digit <= 9; digit++)
        {
            foreach (Glyph glyph in drawing.Glyphs("time " + digit))
            {
                if (glyph.Y > 4 * Drawing.StaffSpace) numbers[glyph.X] = digit + "";
            }
        }
        for (int i = 0; i < Signs.Length; i++)
        {
            foreach (Glyph glyph in drawing.Glyphs("rest sign " + i))
            {
                if (glyph.Y > 0) rests[glyph.X] = Signs[i] + "";
            }
        }
        foreach (double[] line in drawing.RestLines) if (line[1] > 0) rests[line[0]] = "=";
        List<string> bars = new List<string>();
        double start = 0;
        foreach (double barline in new SortedSet<double>(drawing.Barlines))
        {
            if (barline - start < 2 * Drawing.StaffSpace) continue;
            string number = Between(numbers, start, barline);
            string signs = Between(rests, start, barline);
            bars.Add(number + (signs == "" ? "-" : signs));
            start = barline;
        }
        return string.Join(" | ", bars);
    }

    static string Between(SortedDictionary<double, string> parts, double start, double end)
    {
        string all = "";
        foreach (KeyValuePair<double, string> part in parts)
        {
            if (part.Key > start && part.Key < end) all += part.Value;
        }
        return all;
    }
}