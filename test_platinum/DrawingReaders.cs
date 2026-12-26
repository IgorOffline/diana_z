using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>Says in words what is in a drawing</summary>
interface IDrawingReader
{
    string Read(Drawing drawing);
}

/// <summary>Counts the things named in a text such as "1 tie, 2 sharp"</summary>
class CountReader : IDrawingReader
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
class StepReader : IDrawingReader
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

/// <summary>Whether a glyph is under everything else that is drawn at the same place, and under
/// the staff</summary>
class UnderReader : IDrawingReader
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
class OverReader : IDrawingReader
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
                    // Every glyph of the test's font is 300 wide and 250 high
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

/// <summary>How far each of some glyphs is from the only note, or that it is outside the staff
/// </summary>
class NearReader : IDrawingReader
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

/// <summary>Whether the first two named glyphs start at the same place from left to right</summary>
class LeftReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    public LeftReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    public string Read(Drawing drawing)
    {
        double distance = drawing.Glyphs(name)[0].X - drawing.Glyphs(other)[0].X;
        if (Math.Abs(distance) < 1) return "same place";
        return distance < 0 ? "farther left" : "farther right";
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

/// <summary>The barline that the middle of a glyph is at, which is as wide as this</summary>
class MarkReader : IDrawingReader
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

/// <summary>From the first quarter to the second one</summary>
class DistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem down");
        return Math.Round((notes[1].X - notes[0].X) / Drawing.StaffSpace, 2) + " spaces";
    }
}

/// <summary>How many barlines are to the right of the first glyph with this name</summary>
class BarlineReader : IDrawingReader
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

/// <summary>How many staves a page has, which it calls lines, and how far in front of its right
/// margin or behind it, in staff spaces, they end</summary>
class PageReader : IDrawingReader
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
        // Each staff has five lines
        return drawing.LineEnds.Count / 5 + " lines, " + string.Join(" and ", ends)
            + " from the margin";
    }
}

/// <summary>The number of a page, which is the highest letter on it, and which side of the page
/// it is on</summary>
class PageNumberReader : IDrawingReader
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
class WordsReader : IDrawingReader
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

/// <summary>The barlines and repeat signs of one line of music, from left to right</summary>
class SignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            bool isThick = drawing.BarlineWidths[i] > Drawing.StaffSpace / 3;
            parts[drawing.Barlines[i]] = isThick ? "#" : "|";
        }
        // One of the two dots is above the other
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
class EndingReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (double hook in drawing.Hooks) parts[hook] = "[";
        for (int digit = 1; digit <= 4; digit++)
        {
            foreach (Glyph glyph in drawing.Glyphs("small " + digit)) parts[glyph.X] = digit + "";
        }
        foreach (Glyph dot in drawing.Glyphs("tempo dot")) parts[dot.X] = ".";
        string all = string.Join("", parts.Values);
        return all.Replace("[[", "[ [");
    }
}

/// <summary>How high the first line, every brace and every thin line at the end is, in staff
/// spaces, and how far the staves are apart</summary>
class JoinReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        if (clefs.Count == 0) return "nothing is drawn";
        List<string> starts = new List<string>();
        List<string> ends = new List<string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            string height = Rounded(drawing.BarlineHeights[i]);
            if (drawing.Barlines[i] == 0) starts.Add(height);
            else if (drawing.BarlineWidths[i] < Drawing.StaffSpace / 3) ends.Add(height);
        }
        List<string> braces = new List<string>();
        foreach (Glyph brace in drawing.Glyphs("brace"))
        {
            // The glyph is one staff space high before it is stretched
            braces.Add(Rounded(brace.Scale * Drawing.StaffSpace) + (brace.X < 0 ? "" : " inside"));
        }
        List<string> distances = new List<string>();
        for (int i = 1; i < clefs.Count; i++) distances.Add(Rounded(clefs[i - 1].Y - clefs[i].Y));
        return "start " + string.Join(" ", starts) + "; brace " + string.Join(" ", braces)
            + "; end " + string.Join(" ", ends) + "; apart " + string.Join(" ", distances);
    }

    static string Rounded(double height)
    {
        return Drawing.Spaces(Math.Round(height / Drawing.StaffSpace * 2) / 2 * Drawing.StaffSpace);
    }
}

/// <summary>How far two staves are apart, by their clefs</summary>
class StaffDistanceReader : IDrawingReader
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

/// <summary>Whether one thing is over or under another one; both are there once</summary>
class HeightReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    public HeightReader(string name, string other)
    {
        this.name = name;
        this.other = other;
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
class OrderReader : IDrawingReader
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
