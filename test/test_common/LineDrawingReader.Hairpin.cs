using System;
using System.Collections.Generic;
using System.Globalization;

// Dashes, hairpins, trill lines, the slurs of grace and small notes, bends, and words at slurs

/// <summary>How many of a word's first letter there are, and where the dashes are: after it, in the
/// line after it, and whether they end soon before what ends them</summary>
public class DashReader : IDrawingReader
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
public class HairpinReader : IDrawingReader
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
public class HairpinEndReader : IDrawingReader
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
public class SlurAroundReader : IDrawingReader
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
public class TrillLineReader : IDrawingReader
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
public class GraceSlurReader : IDrawingReader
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
public class SmallSlurReader : IDrawingReader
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

/// <summary>The dynamics and hairpins in their order from left to right, and whether each is over
/// or under the notes of its line of music</summary>
public class DynamicSideReader : IDrawingReader
{
    static readonly string[] notes = { "head", "quarter stem up", "quarter stem down", "whole" };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> found = new SortedDictionary<double, string>();
        foreach (string name in new[] { "p", "mf", "fff" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                found[glyph.X] = name + Side(drawing, glyph.Y);
            }
        }
        foreach (Hairpin hairpin in drawing.Hairpins)
        {
            found[hairpin.FromX] = "hairpin" + Side(drawing, hairpin.Y);
        }
        return string.Join(", ", found.Values);
    }

    static string Side(Drawing drawing, double y)
    {
        double nearest = double.PositiveInfinity;
        foreach (string name in notes)
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                if (Math.Abs(y - note.Y) < Math.Abs(nearest)) nearest = y - note.Y;
            }
        }
        return nearest > 0 ? " over" : " under";
    }
}

/// <summary>For each curve after a note: how far it is from the end of the first glyph with some
/// name, how far it goes up or down, and how far it ends in front of the glyph after it</summary>
public class BendReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    readonly string name;
    readonly string next;

    private BendReader(string name, string next)
    {
        this.name = name;
        this.next = next;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? name;
        string? next;

        public Builder Name(string name)
        {
            this.name = name;
            return this;
        }

        public Builder Next(string next)
        {
            this.next = next;
            return this;
        }

        public BendReader Build()
        {
            if (name is null || next is null)
            {
                throw new InvalidOperationException("a BendReader needs its name and next");
            }
            return new BendReader(name, next);
        }
    }

    public string Read(Drawing drawing)
    {
        double end = drawing.Glyphs(name)[0].X + Width;
        double after = drawing.Glyphs(next)[0].X;
        List<string> bends = new List<string>();
        foreach (Slide bend in drawing.Bends)
        {
            string room = bend.ToX < after ? "clear" : "touching";
            bends.Add(Spaces(bend.FromX - end) + " by " + Spaces(bend.ToY - bend.FromY) + " " + room);
        }
        return string.Join(", ", bends);
    }

    static double Spaces(double distance)
    {
        return Math.Round(distance / Drawing.StaffSpace, 2);
    }
}

/// <summary>The notes, rests, dynamics and hairpins in their order from left to right: how far each
/// dynamic is from the note or rest before it, and each hairpin from there at both of its ends
/// </summary>
public class LaterReader : IDrawingReader
{
    static readonly string[] notes =
    {
        "head", "quarter stem up", "quarter stem down", "whole", "half stem down", "half head",
        "quarter rest"
    };

    public string Read(Drawing drawing)
    {
        List<Glyph> all = new List<Glyph>();
        SortedDictionary<double, string> found = new SortedDictionary<double, string>();
        foreach (string name in notes)
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                all.Add(note);
                found[note.X] = "note";
            }
        }
        foreach (string name in new[] { "p", "f", "mf" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                found[glyph.X + 1] = name + After(all, glyph.X);
            }
        }
        foreach (Hairpin hairpin in drawing.Hairpins)
        {
            found[hairpin.FromX + 2] =
                "hairpin" + After(all, hairpin.FromX) + " to" + After(all, hairpin.ToX);
        }
        return string.Join(", ", found.Values);
    }

    // Such as " +1.8" for 1.8 spaces after the start of the last note before this place
    static string After(List<Glyph> all, double x)
    {
        double nearest = double.PositiveInfinity;
        foreach (Glyph note in all)
        {
            if (note.X <= x + 1) nearest = Math.Min(nearest, x - note.X);
        }
        return " +" + Math.Round(nearest / Drawing.StaffSpace, 2);
    }
}

/// <summary>Whether the first p is over or under each slur and each number of a triplet, or touches
/// it</summary>
public class LaterHeightReader : IDrawingReader
{
    // Every glyph of the test's font is that wide and high
    const double Width = 300;
    const double Height = 250;

    public string Read(Drawing drawing)
    {
        Glyph letter = drawing.Glyphs("p")[0];
        List<string> found = new List<string>();
        foreach (Slur slur in drawing.Slurs)
        {
            double low = Math.Min(slur.HeightAt(letter.X), slur.HeightAt(letter.X + Width));
            double high = Math.Max(slur.HeightAt(letter.X), slur.HeightAt(letter.X + Width));
            found.Add(Place(letter, low, high) + " a slur");
        }
        foreach (Glyph number in drawing.Glyphs("triplet"))
        {
            found.Add(Place(letter, number.Y, number.Y + Height) + " a triplet");
        }
        return found.Count == 0 ? "alone" : string.Join(", ", found);
    }

    static string Place(Glyph letter, double low, double high)
    {
        if (letter.Y > high) return "over";
        if (letter.Y + Height < low) return "under";
        return "touching";
    }
}

/// <summary>Whether a slur runs through one of the letters, or near enough to touch it</summary>
public class WordsAtSlurReader : IDrawingReader
{
    private const int Steps = 40;

    public string Read(Drawing drawing)
    {
        if (drawing.Slurs.Count == 0) return "no slur";
        if (drawing.Letters().Count == 0) return "no letters";
        foreach (Slur slur in drawing.Slurs)
        {
            foreach (Glyph letter in drawing.Letters())
            {
                for (int i = 0; i <= Steps; i++)
                {
                    double x = slur.FromX + (slur.ToX - slur.FromX) * i / Steps;
                    double height = slur.HeightAt(x) - letter.Y;
                    bool isBeside = x < letter.X || x > letter.X + 300 * letter.Scale;
                    // Each letter of the test font is 250 high
                    bool isBeyond = height < 0 || height > 250 * letter.Scale;
                    if (!isBeside && !isBeyond) return "touched";
                }
            }
        }
        return "clear";
    }
}
