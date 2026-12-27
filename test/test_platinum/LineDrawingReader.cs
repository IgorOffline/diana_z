using System;
using System.Collections.Generic;

// What goes from one note to another: ties, slides, slurs, hairpins and other lines

/// <summary>Which way each tie curves</summary>
class TieReader : IDrawingReader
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

/// <summary>How many heads each open tie is to the right of, which way it curves, and whether all
/// glyphs start clear of it</summary>
class OpenTieReader : IDrawingReader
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
class OttavaReader : IDrawingReader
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
class SlideReader : IDrawingReader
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
                // Every glyph of the test's font is 300 wide
                if (slide.ToX > note.X && slide.FromX < note.X + 300) isClear = false;
            }
        }
        return Math.Abs(steps) + " steps " + (steps < 0 ? "down" : "up")
            + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>On which side of the notes the slurs are, and how many notes they stay clear of
/// </summary>
class SlurReader : IDrawingReader
{
    readonly string[] notes = { "head", "quarter stem up", "quarter stem down" };

    public SlurReader()
    {
    }

    // Looks at these instead of all notes
    public SlurReader(params string[] names)
    {
        notes = names;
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

/// <summary>Whether all of the first slur is inside the picture</summary>
class SlurInPictureReader : IDrawingReader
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

/// <summary>How many of a word's first letter there are, and where the dashes are: after it, in the
/// line after it, and whether they end soon before what ends them</summary>
class DashReader : IDrawingReader
{
    readonly string letter;
    readonly string end;

    public DashReader(string letter, string end = "")
    {
        this.letter = letter;
        this.end = end;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Glyphs(letter);
        double word = letters[0].X;
        bool isAfter = false;
        bool isBefore = false;
        double last = 0;
        foreach (double dash in drawing.Dashes)
        {
            if (dash > word) isAfter = true;
            else isBefore = true;
            last = Math.Max(last, dash + Drawing.DashLength);
        }
        string found = letters.Count + " words";
        if (!isAfter && !isBefore) return found + ", no dashes";
        if (isAfter) found += ", dashes after them";
        if (isBefore) found += ", dashes in front of them";
        if (end == "") return found;
        double gap = drawing.Glyphs(end)[0].X - last;
        // One dash and the two gaps around it are 2.6 spaces, and 0.4 are always free
        bool isUpToEnd = gap > 0 && gap < 3 * Drawing.StaffSpace;
        return found + (isUpToEnd ? ", up to " : ", not up to ") + end;
    }
}

/// <summary>Whether each hairpin opens or closes, and that there is enough of it to see</summary>
class HairpinReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (Hairpin hairpin in drawing.Hairpins)
        {
            string shape = "goes both ways";
            if (hairpin.FromOpen == 0) shape = "opens";
            else if (hairpin.ToOpen == 0) shape = "closes";
            else if (hairpin.ToOpen > hairpin.FromOpen) shape = "stays open";
            // The last part of one that opens starts a third open
            bool isLastPart = hairpin.FromOpen > 0 && hairpin.ToOpen > 2.5 * hairpin.FromOpen;
            if (isLastPart) shape = "opens";
            if (hairpin.ToX - hairpin.FromX < Drawing.StaffSpace) shape += " too soon";
            all.Add(shape);
        }
        return string.Join(", ", all);
    }
}

/// <summary>Whether the first hairpin ends in front of a barline, or at a note</summary>
class HairpinEndReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double end = drawing.Hairpins[0].ToX;
        foreach (double x in drawing.Barlines)
            if (Math.Abs(x - end - 0.75 * Drawing.StaffSpace) < 1) return "at a barline";
        foreach (Glyph dot in drawing.Glyphs("repeat dot"))
            if (Math.Abs(dot.X - end - 0.75 * Drawing.StaffSpace) < 1) return "at a barline";
        return "at a note";
    }
}

/// <summary>Whether the longest slur is above all others; of two that are just as long, the higher
/// one counts as longer</summary>
class SlurAroundReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Slur> slurs = new List<Slur>(drawing.Slurs);
        slurs.Sort((a, b) =>
        {
            double difference = (b.ToX - b.FromX) - (a.ToX - a.FromX);
            if (Math.Abs(difference) > 1) return Math.Sign(difference);
            double middle = (a.FromX + a.ToX) / 2;
            return b.HeightAt(middle).CompareTo(a.HeightAt(middle));
        });
        Slur outer = slurs[0];
        for (int i = 1; i < slurs.Count; i++)
        {
            for (int step = 0; step <= 10; step++)
            {
                double x = slurs[i].FromX + (slurs[i].ToX - slurs[i].FromX) * step / 10;
                if (x < outer.FromX || x > outer.ToX) return "starts or ends outside";
                bool isAround = outer.HeightAt(x) > slurs[i].HeightAt(x);
                if (!isAround) return "not over slur " + (i + 1);
            }
        }
        return "over " + (slurs.Count - 1);
    }
}

/// <summary>Of every tr from left to right: whether it is over or under the staff, the note it
/// starts at, and the last note that its wavy line goes over</summary>
class TrillLineReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        foreach (string name in new[] { "quarter stem up", "quarter stem down", "whole", "head" })
        {
            notes.AddRange(drawing.Glyphs(name));
        }
        notes.Sort((a, b) => a.X.CompareTo(b.X));
        List<string> found = new List<string>();
        foreach (Glyph trill in drawing.Glyphs("trill"))
        {
            // The waves are in one row with it, each 400 of the test's font after the one before
            double end = trill.X + 300;
            foreach (Glyph wave in drawing.Glyphs("trill wave"))
            {
                bool isNext = Math.Abs(wave.X - end) < 0.1 && Math.Abs(wave.Y - trill.Y) < 0.1;
                if (isNext) end = wave.X + 400;
            }
            int first = 0;
            int last = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (Math.Abs(notes[i].X - trill.X) < 1) first = i + 1;
                if (notes[i].X < end) last = i + 1;
            }
            string side = trill.Y > 4 * Drawing.StaffSpace ? "over"
                : trill.Y + 250 < 0 ? "under" : "in";
            found.Add(side + " " + first + " to " + last);
        }
        return string.Join(", ", found);
    }
}

/// <summary>Whether the slur is over all of the beams of the grace notes under it</summary>
class GraceSlurReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        for (int i = 0; i < drawing.Beams.Count; i++)
        {
            if (slur.HeightAt(drawing.BeamStarts[i]) < drawing.Beams[i]) return "through a beam";
        }
        return "over all";
    }
}

/// <summary>Whether the first slur ends next to the head of the last such note, and not at the end
/// of its stem</summary>
class SmallSlurReader : IDrawingReader
{
    readonly string name;

    public SmallSlurReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs(name);
        Glyph note = notes[notes.Count - 1];
        Slur slur = drawing.Slurs[0];
        bool isBefore = slur.ToX < note.X;
        bool isNear = Math.Abs(slur.HeightAt(slur.ToX) - note.Y) < 2 * Drawing.StaffSpace;
        return isBefore && isNear ? "ends beside the head" : "ends elsewhere";
    }
}
