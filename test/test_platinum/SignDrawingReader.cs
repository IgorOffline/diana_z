using System;
using System.Collections.Generic;

// The signs at a note, such as fingers, arpeggios and pedals

/// <summary>Whether marks are over both staves of a piano, between them, or under both</summary>
class CrossingMarkReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (string name in new string[] { "fermata", "p", "triplet" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                string where = "between";
                if (glyph.Y > 4 * Drawing.StaffSpace) where = "over";
                else if (glyph.Y < -9 * Drawing.StaffSpace) where = "under";
                all.Add(name + " " + where);
            }
        }
        return string.Join(", ", all);
    }
}

/// <summary>Where the first of two sharps is from the second one</summary>
class CrossingSignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return Math.Abs(sharps[0].X - sharps[1].X) < 0.1 ? "one column" : "two columns";
    }
}

/// <summary>How high the first arpeggio is, in staff spaces, how many waves it has, and whether it
/// is to the left of the heads and accidentals nearest to it, and to the right of the slide
/// </summary>
class ArpeggioReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Arpeggio arpeggio = drawing.Arpeggios[0];
        double height = Math.Round((arpeggio.High - arpeggio.Low) / Drawing.StaffSpace, 2);
        bool isClear = true;
        foreach (string name in new string[] { "head", "sharp" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                if (Math.Abs(glyph.X - arpeggio.X) < Drawing.StaffSpace / 2) isClear = false;
            }
        }
        foreach (Slide slide in drawing.Slides)
        {
            if (slide.ToX > arpeggio.X - Drawing.StaffSpace / 4) isClear = false;
        }
        return height + " high, " + arpeggio.Waves + " waves"
            + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>Where the second arpeggio is from the first one</summary>
class ArpeggiosReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double distance = drawing.Arpeggios[1].X - drawing.Arpeggios[0].X;
        if (Math.Abs(distance) < 0.01) return "same place";
        return distance < 0 ? "second left" : "second right";
    }
}

/// <summary>The signs of the right pedal from left to right, and whether each one ends before the
/// next one</summary>
class PedalSignsReader : IDrawingReader
{
    // Of every glyph in the test's font
    const double Width = 300;

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> signs = new SortedDictionary<double, string>();
        foreach (string name in new string[] { "pedal", "star" })
        {
            foreach (Glyph sign in drawing.Glyphs(name)) signs[sign.X] = name;
        }
        bool isClear = true;
        double end = double.MinValue;
        foreach (double x in signs.Keys)
        {
            if (x < end) isClear = false;
            end = x + Width;
        }
        return string.Join(" ", signs.Values) + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>Whether the 1 and the 0 of a 10 are next to each other, in this order</summary>
class TwoDigitReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph one = drawing.Glyphs("tuplet 1")[0];
        Glyph zero = drawing.Glyphs("tuplet 0")[0];
        string order = one.X < zero.X ? "1 before 0" : "0 before 1";
        return order + (Math.Abs(one.Y - zero.Y) < 1 ? ", in line" : ", not in line");
    }
}

/// <summary>
/// Whether each of these signs is over the heads of all quarters or under them, from the lowest
/// sign up
/// </summary>
class AroundReader : IDrawingReader
{
    readonly string name;

    public AroundReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("quarter stem up");
        heads.AddRange(drawing.Glyphs("quarter stem down"));
        SortedDictionary<double, string> places = new SortedDictionary<double, string>();
        foreach (Glyph sign in drawing.Glyphs(name))
        {
            int under = 0;
            foreach (Glyph head in heads)
            {
                if (sign.Y < head.Y) under++;
            }
            string place = under == 0 ? "over all" : under == heads.Count ? "under all" : "between";
            places[sign.Y] = place;
        }
        return string.Join(", ", places.Values);
    }
}

/// <summary>How many different heights the whole notes of the tempo marks and the sixteenths have
/// </summary>
class StackReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("tempo whole");
        notes.AddRange(drawing.Glyphs("tempo sixteenth"));
        HashSet<double> heights = new HashSet<double>();
        foreach (Glyph note in notes) heights.Add(note.Y);
        return heights.Count + " heights";
    }
}

/// <summary>What is drawn for the middle pedal, and the quarters, from left to right</summary>
class PedalReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (Glyph glyph in drawing.Glyphs("letter S")) parts[glyph.X] = "S";
        foreach (Glyph glyph in drawing.Glyphs("quarter stem down")) parts[glyph.X] = "note";
        foreach (double line in drawing.PedalLines) parts[line] = "line";
        foreach (double hook in drawing.OctaveHooks) parts[hook] = "hook";
        // Each peak is two lines, of which the first one goes up
        foreach (Slide slide in drawing.Slides)
        {
            if (slide.ToY > slide.FromY) parts[slide.FromX] = "peak";
        }
        return string.Join(" ", parts.Values);
    }
}

/// <summary>Whether all mordents are equally high</summary>
class MordentReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> mordents = drawing.Glyphs("mordent");
        foreach (Glyph mordent in mordents)
        {
            if (Math.Abs(mordent.Y - mordents[0].Y) > 1) return "at different heights";
        }
        return "equally high";
    }
}

/// <summary>The fingers, ornaments, fermatas and bow strokes, first those over the staff
/// and then those under it, each time from the nearest to the farthest</summary>
class FingerReader : IDrawingReader
{
    static readonly string[] names =
    {
        "finger 0", "finger 1", "finger 2", "finger 3", "finger 4", "fermata", "down bow",
        "trill", "turn", "open", "harmonic"
    };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> over = new SortedDictionary<double, string>();
        SortedDictionary<double, string> under = new SortedDictionary<double, string>();
        foreach (string name in names)
        {
            string last = name.Substring(name.IndexOf(' ') + 1);
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                bool isOver = glyph.Y >= 4 * Drawing.StaffSpace;
                if (isOver) over[glyph.Y] = last;
                else if (glyph.Y <= -250) under[-glyph.Y] = last;
                else return name + " in the staff";
            }
        }
        List<string> all = new List<string>();
        if (over.Count > 0) all.Add(string.Join(" ", over.Values) + " over");
        if (under.Count > 0) all.Add(string.Join(" ", under.Values) + " under");
        return string.Join(", ", all);
    }
}
