using System;
using System.Collections.Generic;
using System.Globalization;

// What is drawn for notes and rests themselves: heads, stems, beams, accidentals and tuplets

/// <summary>From left to right, which way the stem of each beamed note goes, and how many beams are
/// between the staves</summary>
class CrossingBeamReader : IDrawingReader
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

/// <summary>From left to right, which way the stems of the beamed notes go</summary>
class HandStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        string all = new CrossingBeamReader().Read(drawing);
        return all.Substring(0, all.IndexOf(" with"));
    }
}

/// <summary>From the highest quarter to the lowest, its stem, and how far it is to the right of the
/// leftmost one, in hundredths of a head</summary>
class BothStemsReader : IDrawingReader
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
class ColumnReader : IDrawingReader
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
class BesideReader : IDrawingReader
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
class HeadColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        const double HeadWidth = 300;
        SortedDictionary<double, List<int>> columns = new SortedDictionary<double, List<int>>();
        List<Glyph> heads = new List<Glyph>();
        foreach (string name in new[] { "head", "quarter stem up", "quarter stem down" })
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
class BeamsReader : IDrawingReader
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
class HeadReader : IDrawingReader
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
class BracketReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return drawing.HasBoxOfHeight(0.7 * Drawing.StaffSpace) ? "bracket" : "no bracket";
    }
}

/// <summary>Where the 3 of a triplet is from its notes</summary>
class TripletReader : IDrawingReader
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
class HighReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        return Math.Round(notes[0].Y / (Drawing.StaffSpace / 2)) + " steps up";
    }
}

/// <summary>Whether the lines of a tremolo are above or below the head of their note</summary>
class TremoloReader : IDrawingReader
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

/// <summary>Where the first whole rest is in the second bar</summary>
class BarRestReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    public string Read(Drawing drawing)
    {
        // Every staff has the same ones
        List<double> barlines = drawing.Barlines.FindAll(x => x > 0);
        double first = barlines[0];
        double second = barlines.Find(x => x > first);
        double middle = (first + second) / 2;
        double distance = drawing.Glyphs("whole rest")[0].X + Width / 2 - middle;
        // The barline has a thickness too
        if (Math.Abs(distance) < 25) return "in the middle of bar 2";
        return distance < 0 ? "left of the middle" : "right of the middle";
    }
}

/// <summary>What is at the first eighth rest: a p, or else the end of a hairpin</summary>
class RestReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph rest = drawing.Glyphs("eighth rest")[0];
        // Every glyph of the test's font is 300 wide, so equal left sides are equal middles
        foreach (Glyph p in drawing.Glyphs("p"))
            return Math.Abs(p.X - rest.X) < 1 ? "p is under it" : "p is beside it";
        foreach (Hairpin hairpin in drawing.Hairpins)
            if (Math.Abs(hairpin.ToX - rest.X) < 1) return "a hairpin ends at it";
        return "nothing";
    }
}

/// <summary>Whether two sharps are above each other</summary>
class SharpReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return sharps[0].X == sharps[1].X ? "in line" : "apart";
    }
}

/// <summary>On which side of the heads the first beam is</summary>
class BeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double beam = drawing.Beams[0];
        List<Glyph> heads = drawing.Glyphs("head");
        int over = 0;
        int under = 0;
        foreach (Glyph head in heads)
        {
            if (beam > head.Y) over++;
            if (beam < head.Y) under++;
        }
        string side = "among";
        if (over == heads.Count) side = "above";
        else if (under == heads.Count) side = "below";
        return side + " " + heads.Count + " heads";
    }
}

/// <summary>From left to right, what notes and their grace notes are drawn with</summary>
class GraceReader : IDrawingReader
{
    static readonly string[] things = { "sharp", "head", "half stem down" };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (string thing in things)
        {
            foreach (Glyph glyph in drawing.Glyphs(thing))
            {
                bool isShared = parts.ContainsKey(glyph.X);
                parts[glyph.X] = isShared ? parts[glyph.X] + " and " + thing : thing;
            }
        }
        return string.Join(", ", parts.Values);
    }
}

/// <summary>The steps of the noteheads that are at each place, from left to right</summary>
class GraceColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, List<int>> columns = new SortedDictionary<double, List<int>>();
        foreach (Glyph head in drawing.Glyphs("head"))
        {
            if (!columns.ContainsKey(head.X)) columns[head.X] = new List<int>();
            columns[head.X].Add((int)Math.Round(head.Y / (Drawing.StaffSpace / 2)));
        }
        List<string> parts = new List<string>();
        foreach (List<int> steps in columns.Values)
        {
            steps.Sort();
            parts.Add(string.Join(" ", steps));
        }
        return string.Join(", ", parts);
    }
}

/// <summary>Whether two beams on one side of the first sixteenth rest leave room for it</summary>
class RestBeamReader : IDrawingReader
{
    // Every glyph of the test's font reaches this far up from its place
    const double Height = 250;

    public string Read(Drawing drawing)
    {
        Glyph rest = drawing.Glyphs("sixteenth rest")[0];
        double inner = drawing.Beams[1];
        bool isClear = inner > rest.Y + Height || inner < rest.Y;
        return isClear ? "clear of the rest" : "over the rest";
    }
}

/// <summary>Where the short second beam is that a lone sixteenth has; it is drawn last</summary>
class ShortBeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double from = drawing.BeamStarts[drawing.BeamStarts.Count - 1];
        double to = drawing.BeamEnds[drawing.BeamEnds.Count - 1];
        // Stems are upright boxes as well, and each is where its left edge is
        foreach (double stem in drawing.Barlines)
        {
            if (Math.Abs(from - stem) < 1) return "after its stem";
            if (to > stem && to - stem < Drawing.StaffSpace / 4) return "before its stem";
        }
        return "at no stem";
    }
}

/// <summary>How long the longest upright box is: a stem, when it is longer than a barline</summary>
class LongestStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return Drawing.Spaces(drawing.LongestBox()) + " spaces";
    }
}

/// <summary>How far a flag is over the highest head, counted from where the stem starts beside
/// that head</summary>
class FlagReader : IDrawingReader
{
    const double StemFromHead = 0.17 * Drawing.StaffSpace;

    readonly string flag;

    public FlagReader(string flag)
    {
        this.flag = flag;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        double stem = drawing.Glyphs(flag)[0].Y - heads[heads.Count - 1].Y - StemFromHead;
        return Drawing.Spaces(stem) + " spaces over the head";
    }
}

/// <summary>How far the dot of a rest is over the middle of the staff, where the rest is</summary>
class RestDotReader : IDrawingReader
{
    readonly string rest;

    public RestDotReader(string rest)
    {
        this.rest = rest;
    }

    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs("dot")[0].Y - drawing.Glyphs(rest)[0].Y;
        return Drawing.Spaces(up) + " spaces up";
    }
}
