using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Says in words what is in a drawing</summary>
public interface IDrawingReader
{
    string Read(Drawing drawing);
}

/// <summary>Counts the things named in a text such as "1 tie, 2 sharp"</summary>
public class CountReader : IDrawingReader
{
    readonly string counts;

    public CountReader(string counts)
    {
        this.counts = counts;
    }

    public string Read(Drawing drawing)
    {
        List<string> counted = new List<string>();
        foreach (string count in counts.Split(", "))
        {
            // What comes after the number, which may be more than one word
            string thing = count.Substring(count.IndexOf(' ') + 1);
            counted.Add(drawing.Count(thing) + " " + thing);
        }
        return string.Join(", ", counted);
    }
}

/// <summary>How many steps above the bottom line of the first staff the named glyphs are</summary>
public class StepReader : IDrawingReader
{
    readonly string[] names;

    public StepReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (string name in names)
        {
            string steps = name + ":";
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double step = glyph.Y / (Drawing.StaffSpace / 2);
                steps += " " + step.ToString(CultureInfo.InvariantCulture);
            }
            all.Add(steps);
        }
        return string.Join(", ", all);
    }
}

/// <summary>How many steps above the bottom line the named rests and their ledger lines are
/// </summary>
public class RestHeightReader : IDrawingReader
{
    readonly string name;

    public RestHeightReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        string rests = new StepReader(name).Read(drawing);
        List<string> lines = new List<string>();
        foreach (double line in drawing.LedgerLines)
        {
            double step = Math.Round(line / (Drawing.StaffSpace / 2), 2);
            lines.Add(step.ToString(CultureInfo.InvariantCulture));
        }
        return rests + (lines.Count == 0 ? "" : " with lines at " + string.Join(" ", lines));
    }
}

/// <summary>How long the barlines are, from left to right, in staff spaces</summary>
public class BarlineLengthReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> lengths = new List<string>();
        foreach (double height in drawing.BarlineHeights)
        {
            lengths.Add(Drawing.Spaces(height));
        }
        return string.Join(", ", lengths);
    }
}

/// <summary>Whether a glyph is under everything else that is drawn at the same place, and under
/// the staff</summary>
public class UnderReader : IDrawingReader
{
    static readonly string[] others =
    {
        "head", "quarter stem up", "quarter stem down", "eighth stem down", "triplet",
        "accent below"
    };

    readonly string name;

    public UnderReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        Glyph glyph = drawing.Glyphs(name)[0];
        // Every glyph of the test's font is 300 wide and 250 high
        double top = glyph.Y + 250;
        if (top > 0) return "in the staff";
        foreach (string other in others)
        {
            if (other == name) continue;
            foreach (Glyph one in drawing.Glyphs(other))
            {
                bool isOver = one.X < glyph.X + 300 && one.X + 300 > glyph.X;
                if (isOver && top > one.Y) return "not under the " + other;
            }
        }
        foreach (Slur slur in drawing.Slurs)
        {
            double x = glyph.X + 150;
            if (x > slur.FromX && x < slur.ToX && top > slur.HeightAt(x)) return "in the slur";
        }
        return "under all";
    }
}

/// <summary>Whether a glyph is over everything else that is drawn at the same place, and over
/// the staff</summary>
public class OverReader : IDrawingReader
{
    static readonly string[] others =
    {
        "head", "quarter stem up", "quarter stem down", "triplet", "accent above", "sharp",
        "tempo quarter", "letter A", "letter l",
        "fermata", "down bow", "repeat dot"
    };

    readonly string name;

    public OverReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        foreach (Glyph glyph in drawing.Glyphs(name))
        {
            // The top line of the staff is 4 spaces above the bottom one, where Y is 0
            if (glyph.Y < 4 * Drawing.StaffSpace) return "in the staff";
            foreach (string other in others)
            {
                if (other == name) continue;
                foreach (Glyph one in drawing.Glyphs(other))
                {
                    bool isUnder = one.X < glyph.X + 300 && one.X + 300 > glyph.X;
                    // The Y of a note is the middle of its head, which is a space high
                    bool isNote = other.StartsWith("quarter") || other == "head";
                    double top = one.Y + (isNote ? Drawing.StaffSpace / 2 : 250);
                    if (isUnder && glyph.Y < top) return "not over the " + other;
                }
            }
            foreach (Glyph one in drawing.Glyphs(name))
            {
                bool isAbove = Math.Abs(one.Y - glyph.Y) >= 250;
                if (one != glyph && !isAbove && Math.Abs(one.X - glyph.X) < 300) return "touching";
            }
            foreach (Slur slur in drawing.Slurs)
            {
                double x = glyph.X + 150;
                bool isUnder = x > slur.FromX && x < slur.ToX;
                if (isUnder && glyph.Y < slur.HeightAt(x)) return "in the slur";
            }
        }
        return "over all";
    }
}

/// <summary>How far each of some glyphs is from the only note, or that it is outside the staff
/// </summary>
public class NearReader : IDrawingReader
{
    readonly string[] names;

    public NearReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem up");
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        // Those of a chord have no stem of their own
        notes.AddRange(drawing.Glyphs("head"));
        List<string> all = new List<string>();
        foreach (string name in names)
        {
            // Every glyph of the test's font is 250 high, so this is the middle of it
            double middle = drawing.Glyphs(name)[0].Y + 125;
            double steps = Math.Round((middle - notes[0].Y) / (Drawing.StaffSpace / 2));
            string side = steps > 0 ? "above" : "below";
            bool isOutside = middle < 0 || middle > 4 * Drawing.StaffSpace;
            bool isFar = isOutside && Math.Abs(steps) > 3;
            all.Add(isFar ? "outside" : Math.Abs(steps) + " steps " + side);
        }
        return string.Join(", ", all);
    }
}

/// <summary>How high the first of these glyphs is from the bottom line, in staff spaces</summary>
public class GlyphHeightReader : IDrawingReader
{
    readonly string name;

    public GlyphHeightReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        return Math.Round(drawing.Glyphs(name)[0].Y / Drawing.StaffSpace, 2) + " staff spaces";
    }
}

/// <summary>Whether the first two named glyphs start at the same place from left to right</summary>
public class LeftReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    private LeftReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? name;
        string? other;

        public Builder Name(string name)
        {
            this.name = name;
            return this;
        }

        public Builder Other(string other)
        {
            this.other = other;
            return this;
        }

        public LeftReader Build()
        {
            if (name is null || other is null)
            {
                throw new InvalidOperationException("a LeftReader needs its name and other");
            }
            return new LeftReader(name, other);
        }
    }

    public string Read(Drawing drawing)
    {
        double distance = drawing.Glyphs(name)[0].X - drawing.Glyphs(other)[0].X;
        if (Math.Abs(distance) < 1) return "same place";
        return distance < 0 ? "farther left" : "farther right";
    }
}

/// <summary>From the first quarter to the second one</summary>
public class DistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem down");
        return Math.Round((notes[1].X - notes[0].X) / Drawing.StaffSpace, 2) + " spaces";
    }
}

/// <summary>Whether one thing is over or under another one; both are there once</summary>
public class HeightReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    private HeightReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? name;
        string? other;

        public Builder Name(string name)
        {
            this.name = name;
            return this;
        }

        public Builder Other(string other)
        {
            this.other = other;
            return this;
        }

        public HeightReader Build()
        {
            if (name is null || other is null)
            {
                throw new InvalidOperationException("a HeightReader needs its name and other");
            }
            return new HeightReader(name, other);
        }
    }

    public string Read(Drawing drawing)
    {
        double height = drawing.Glyphs(name)[0].Y;
        double otherHeight = drawing.Glyphs(other)[0].Y;
        if (Math.Abs(height - otherHeight) < 0.01) return "same height";
        return height < otherHeight ? "under" : "over";
    }
}

/// <summary>Whether things that are there once are next to each other, from left to right, and
/// how far apart two letters are</summary>
public class OrderReader : IDrawingReader
{
    // Each is 400 of the 1000 units of its font, which are 2.2 staff spaces
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string[] names;

    public OrderReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        double last = double.NegativeInfinity;
        double distance = 0;
        foreach (string name in names)
        {
            List<Glyph> glyphs = drawing.Glyphs(name);
            if (glyphs.Count != 1) return glyphs.Count + " " + name;
            if (glyphs[0].X <= last) return name + " is too far left";
            distance = glyphs[0].X - last;
            last = glyphs[0].X;
        }
        if (names.Length > 2) return "in order";
        return "in order, " + Math.Round(distance / LetterWidth, 2) + " letters apart";
    }
}

/// <summary>How far the last glyph with some name is from the first one</summary>
public class NoteRoomReader : IDrawingReader
{
    readonly string name;

    public NoteRoomReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> glyphs = new List<Glyph>(drawing.Glyphs(name));
        double distance = glyphs[glyphs.Count - 1].X - glyphs[0].X;
        return Math.Round(distance).ToString();
    }
}

/// <summary>How high the first slash of a rhythm is, and whether a sign is over it
/// </summary>
public class SlashReader : IDrawingReader
{
    readonly string sign;

    public SlashReader(string sign)
    {
        this.sign = sign;
    }

    public string Read(Drawing drawing)
    {
        Slide slash = drawing.Slashes[0];
        string height = Drawing.Spaces(slash.ToY - slash.FromY) + " high, ";
        return height + sign + (drawing.Glyphs(sign)[0].Y > slash.ToY ? " over it" : " touches it");
    }
}
