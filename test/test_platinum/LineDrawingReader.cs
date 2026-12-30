using System;
using System.Collections.Generic;
using System.Globalization;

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

/// <summary>How long each dash of each dashed or dotted tie or slur is in staff spaces, from left
/// to right, and which way the curve goes</summary>
class CurveDashReader : IDrawingReader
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
class OverlappingSlurReader : IDrawingReader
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
class SmallTieReader : IDrawingReader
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
                if (slide.ToX > note.X && slide.FromX < note.X + 300 * note.Scale) isClear = false;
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
class SlurEndReader : IDrawingReader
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
class SlurredHeadsReader : IDrawingReader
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
class SlurAroundHeadsReader : IDrawingReader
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

/// <summary>The dynamics and hairpins in their order from left to right, and whether each is over
/// or under the notes of its line of music</summary>
class DynamicSideReader : IDrawingReader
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
class BendReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    readonly string name;
    readonly string next;

    public BendReader(string name, string next)
    {
        this.name = name;
        this.next = next;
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
class LaterReader : IDrawingReader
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
class LaterHeightReader : IDrawingReader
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
class WordsAtSlurReader : IDrawingReader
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
