using System;
using System.Collections.Generic;
using System.Globalization;

// What goes from one note to another: ties, slides, slurs, hairpins and other lines

/// <summary>Which way each tie curves</summary>
public class TieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> ways = new List<string>();
        foreach (Tie tie in drawing.Ties) ways.Add(Way(tie));
        return string.Join(", ", ways);
    }

    // Up is larger, as in a font
    public static string Way(Tie tie)
    {
        if (tie.Control > tie.Start) return "up";
        if (tie.Control < tie.Start) return "down";
        return "straight";
    }
}

/// <summary>How high each tie starts over the lowest line of the staff, in staff spaces, and
/// whether it starts and ends over or under a head, and not beside one</summary>
public class ChordTieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> ties = new List<string>();
        foreach (Tie tie in drawing.Ties)
        {
            string start = IsAtHead(drawing, tie.FromX) ? "at" : "beside";
            string end = IsAtHead(drawing, tie.ToX) ? "at" : "beside";
            ties.Add(Drawing.Spaces(tie.Start) + " " + start + " to " + end);
        }
        return string.Join(", ", ties);
    }

    // A head is 300 wide in the test's font
    static bool IsAtHead(Drawing drawing, double x)
    {
        List<Glyph> heads = new List<Glyph>(drawing.Glyphs("head"));
        heads.AddRange(drawing.Glyphs("whole head"));
        foreach (Glyph head in heads)
        {
            if (x > head.X && x < head.X + 300) return true;
        }
        return false;
    }
}

/// <summary>How long each dash of each dashed or dotted tie or slur is in staff spaces, from left
/// to right, and which way the curve goes</summary>
public class CurveDashReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> curves = new List<string>();
        foreach (DashedCurve curve in drawing.DashedCurves)
        {
            List<string> lengths = new List<string>();
            foreach (Tie dash in curve.Dashes)
            {
                double length = (dash.ToX - dash.FromX) / Drawing.StaffSpace;
                lengths.Add(Math.Round(length, 1).ToString(CultureInfo.InvariantCulture));
            }
            curves.Add(Way(curve.Dashes) + " " + string.Join(" ", lengths));
        }
        string solid = drawing.Slurs.Count + drawing.Ties.Count + " solid";
        return string.Join(", ", curves) + (curves.Count > 0 ? ", " : "") + solid;
    }

    // By the second dash, which starts above or below the line from the first one to the last
    static string Way(List<Tie> dashes)
    {
        if (dashes.Count < 3) return TieReader.Way(dashes[0]);
        Tie first = dashes[0];
        Tie last = dashes[dashes.Count - 1];
        double slant = (last.Start - first.Start) / (last.FromX - first.FromX);
        double line = first.Start + slant * (dashes[1].FromX - first.FromX);
        return dashes[1].Start < line ? "down" : "up";
    }
}

/// <summary>The notes that each slur goes from and to, counted from 1, whether it is over or under
/// them, and whether some slurs touch each other where they are both</summary>
public class OverlappingSlurReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = SlurReader.Notes(drawing);
        notes.Sort((one, other) => one.X.CompareTo(other.X));
        List<string> slurs = new List<string>();
        foreach (Slur slur in drawing.Slurs)
        {
            int first = Nearest(notes, slur.FromX);
            int last = Nearest(notes, slur.ToX);
            bool isOver = slur.HeightAt(slur.FromX) > notes[first].Y;
            slurs.Add((first + 1) + " to " + (last + 1) + (isOver ? " over" : " under"));
        }
        slurs.Sort(string.CompareOrdinal);
        return string.Join(", ", slurs) + (Touch(drawing.Slurs) ? ", touching" : ", clear");
    }

    static int Nearest(List<Glyph> notes, double x)
    {
        int nearest = 0;
        for (int i = 1; i < notes.Count; i++)
        {
            // The middle of a head, which is 300 wide in the test's font
            double distance = Math.Abs(notes[i].X + 150 - x);
            if (distance < Math.Abs(notes[nearest].X + 150 - x)) nearest = i;
        }
        return nearest;
    }

    static bool Touch(List<Slur> slurs)
    {
        for (int i = 0; i < slurs.Count; i++)
        {
            for (int j = i + 1; j < slurs.Count; j++)
            {
                double from = Math.Max(slurs[i].FromX, slurs[j].FromX);
                double to = Math.Min(slurs[i].ToX, slurs[j].ToX);
                if (from >= to) continue;
                for (int step = 0; step <= 40; step++)
                {
                    double x = from + (to - from) * step / 40;
                    double gap = Math.Abs(slurs[i].HeightAt(x) - slurs[j].HeightAt(x));
                    if (gap < 0.2 * Drawing.StaffSpace) return true;
                }
            }
        }
        return false;
    }
}

/// <summary>Whether all ties are between the middle of the first head and that of the last one, and
/// go to the right</summary>
public class SmallTieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = SlurReader.Notes(drawing);
        heads.Sort((one, other) => one.X.CompareTo(other.X));
        // A head is 300 wide in the test's font
        double left = heads[0].X + 150 * heads[0].Scale;
        double right = heads[heads.Count - 1].X + 150;
        foreach (Tie tie in drawing.Ties)
        {
            if (tie.FromX < left || tie.ToX > right) return "not between";
            if (tie.ToX - tie.FromX < Drawing.StaffSpace / 2) return "too short";
        }
        return "between";
    }
}

/// <summary>How many heads each open tie is to the right of, which way it curves, and whether all
/// glyphs start clear of it</summary>
public class OpenTieReader : IDrawingReader
{
    static readonly string[] things = { "head", "sharp", "eighth rest" };

    public string Read(Drawing drawing)
    {
        List<string> ties = new List<string>();
        foreach (Tie tie in drawing.Ties)
        {
            int heads = 0;
            bool isClear = true;
            foreach (string thing in things)
            {
                foreach (Glyph glyph in drawing.Glyphs(thing))
                {
                    if (glyph.X > tie.FromX && glyph.X < tie.ToX) isClear = false;
                    if (thing == "head" && glyph.X < tie.FromX) heads++;
                }
            }
            ties.Add("after " + heads + " " + TieReader.Way(tie) + (isClear ? "" : " not clear"));
        }
        return string.Join(", ", ties);
    }
}

/// <summary>Where the first octave bracket is: over or under every note under it, or not, and which
/// notes it starts at and ends after, counted from 1</summary>
public class OttavaReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph number = drawing.Glyphs("8")[0];
        double end = drawing.OctaveHooks[0];
        List<Glyph> notes = new List<Glyph>();
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        notes.Sort((a, b) => a.X.CompareTo(b.X));
        int first = 0;
        int last = 0;
        bool isOver = true;
        bool isUnder = true;
        for (int i = 0; i < notes.Count; i++)
        {
            if (notes[i].X < number.X - 0.01 || notes[i].X > end) continue;
            if (first == 0) first = i + 1;
            last = i + 1;
            if (number.Y <= notes[i].Y) isOver = false;
            if (number.Y >= notes[i].Y) isUnder = false;
        }
        string side = isOver ? "over all" : isUnder ? "under all" : "in between";
        return side + ", from note " + first + " to " + last;
    }
}

/// <summary>How far the first slide goes up or down, and whether it is long enough to see and stays
/// clear of the accidentals after it</summary>
public class SlideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slide slide = drawing.Slides[0];
        double steps = Math.Round((slide.ToY - slide.FromY) / (Drawing.StaffSpace / 2), 2);
        bool isClear = slide.ToX - slide.FromX > Drawing.StaffSpace;
        foreach (Glyph sharp in drawing.Glyphs("sharp"))
        {
            if (slide.ToX > sharp.X) isClear = false;
        }
        foreach (string name in new string[] { "head", "quarter stem up", "quarter stem down" })
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                if (slide.ToX > note.X && slide.FromX < note.X + 300 * note.Scale) isClear = false;
            }
        }
        return Math.Abs(steps) + " steps " + (steps < 0 ? "down" : "up")
            + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>On which side of the notes the slurs are, and how many notes they stay clear of
/// </summary>
public class SlurReader : IDrawingReader
{
    static readonly string[] all = { "head", "quarter stem up", "quarter stem down" };

    readonly string[] notes = all;

    public SlurReader()
    {
    }

    // Looks at these instead of all notes
    public SlurReader(params string[] names)
    {
        notes = names;
    }

    /// <summary>All notes, also those that have their stem in one glyph with the head</summary>
    public static List<Glyph> Notes(Drawing drawing)
    {
        List<Glyph> found = new List<Glyph>();
        foreach (string name in all)
        {
            found.AddRange(drawing.Glyphs(name));
        }
        return found;
    }

    public string Read(Drawing drawing)
    {
        int above = 0;
        int below = 0;
        foreach (string name in notes)
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                foreach (Slur slur in drawing.Slurs)
                {
                    // The middle of a note, which is 300 wide in the test's font
                    double x = note.X + 150;
                    if (x < slur.FromX - 1 || x > slur.ToX + 1) continue;
                    double distance = slur.HeightAt(x) - note.Y;
                    if (distance > Drawing.StaffSpace / 2) above++;
                    if (distance < -Drawing.StaffSpace / 2) below++;
                }
            }
        }
        if (below == 0) return "above all " + above;
        if (above == 0) return "below all " + below;
        return "above " + above + " and below " + below;
    }
}

/// <summary>How far the ends of the first slur are over the bottom line, in staff spaces, and how
/// far its middle is over the line between them</summary>
public class SlurEndReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        double from = slur.HeightAt(slur.FromX) / Drawing.StaffSpace;
        double to = slur.HeightAt(slur.ToX) / Drawing.StaffSpace;
        double middle = slur.HeightAt((slur.FromX + slur.ToX) / 2) / Drawing.StaffSpace;
        return "from " + Math.Round(from, 2) + " to " + Math.Round(to, 2) + ", "
            + Math.Round(middle - (from + to) / 2, 1);
    }
}

/// <summary>How many slurs there are, how many heads of each size the first one goes over, and on
/// which side of them it is if asked</summary>
public class SlurredHeadsReader : IDrawingReader
{
    readonly bool hasSide;

    public SlurredHeadsReader()
    {
    }

    public SlurredHeadsReader(bool hasSide)
    {
        this.hasSide = hasSide;
    }

    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        int small = 0;
        int others = 0;
        foreach (Glyph head in SlurReader.Notes(drawing))
        {
            // The middle of a head, which is 300 wide in the test's font
            double x = head.X + 150 * head.Scale;
            // One may end a bit in front of the last head, beside its stem
            if (x < slur.FromX - 50 || x > slur.ToX + Drawing.StaffSpace) continue;
            if (head.Scale < 1) small++;
            else others++;
        }
        string found = drawing.Slurs.Count + " slur, over " + small + " small and " + others
            + " others";
        if (!hasSide) return found;
        double middle = slur.HeightAt((slur.FromX + slur.ToX) / 2);
        double ends = (slur.HeightAt(slur.FromX) + slur.HeightAt(slur.ToX)) / 2;
        return found + (middle > ends ? ", above" : ", below");
    }
}

/// <summary>Whether the first slur, which is below, touches no head</summary>
public class SlurAroundHeadsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        foreach (Glyph head in SlurReader.Notes(drawing))
        {
            // A head is 300 wide in the test's font
            for (double x = head.X; x <= head.X + 300 * head.Scale; x += 10)
            {
                if (x < slur.FromX || x > slur.ToX) continue;
                if (slur.HeightAt(x) > head.Y - Drawing.StaffSpace / 4)
                {
                    return "through a head of size " + head.Scale;
                }
            }
        }
        return "around all";
    }
}

/// <summary>Whether all of the first slur is inside the picture</summary>
public class SlurInPictureReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        double highest = 0;
        for (int i = 0; i <= 100; i++)
        {
            double x = slur.FromX + (slur.ToX - slur.FromX) * i / 100;
            highest = Math.Max(highest, slur.HeightAt(x));
        }
        // It is measured at 101 points, so it may be off by less than the line is thick
        return highest < drawing.Top + 10 ? "inside" : "outside by " + (highest - drawing.Top);
    }
}