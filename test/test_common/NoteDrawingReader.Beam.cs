using System;
using System.Collections.Generic;
using System.Globalization;

// Rests, sharps, beams, grace notes, stems, flags, the dots of rests, and heads in parentheses

/// <summary>On which barline the first double percent sign is, counted from 1 in its line of music
/// </summary>
public class DoublePercentReader : IDrawingReader
{
    const double Width = 300;

    public string Read(Drawing drawing)
    {
        double middle = drawing.Glyphs("double percent")[0].X + Width / 2;
        List<double> barlines = drawing.Barlines.FindAll(x => x > 0);
        for (int i = 0; i < barlines.Count; i++)
            if (Math.Abs(barlines[i] - middle) < 25) return "on barline " + (i + 1);
        return "on no barline";
    }
}

/// <summary>What is at the first eighth rest: a p, or else the end of a hairpin</summary>
public class RestReader : IDrawingReader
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
public class SharpReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return sharps[0].X == sharps[1].X ? "in line" : "apart";
    }
}

/// <summary>Whether the outer beams of the first group and the last one start equally high
/// </summary>
public class BeamHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int count = drawing.Beams.Count;
        double away = Math.Abs(drawing.Beams[0] - drawing.Beams[count / 2]);
        return count + " beams, " + (away < 0.01 ? "" : "not ") + "equally high";
    }
}

/// <summary>Whether each beam starts and ends at a head or at a rest, or else at nothing</summary>
public class BeamEndReader : IDrawingReader
{
    static readonly string[] rests = { "eighth rest", "sixteenth rest", "thirty-second rest" };

    public string Read(Drawing drawing)
    {
        List<string> beams = new List<string>();
        for (int i = 0; i < drawing.Beams.Count; i++)
        {
            string start = At(drawing, drawing.BeamStarts[i]);
            beams.Add(start + " to " + At(drawing, drawing.BeamEnds[i]));
        }
        return string.Join(", ", beams);
    }

    static string At(Drawing drawing, double x)
    {
        foreach (Glyph head in drawing.Glyphs("head"))
        {
            if (IsAt(head, x)) return "head";
        }
        foreach (string name in rests)
        {
            foreach (Glyph rest in drawing.Glyphs(name))
            {
                if (IsAt(rest, x)) return "rest";
            }
        }
        return "nothing";
    }

    // Every glyph of the test's font is 300 wide
    static bool IsAt(Glyph glyph, double x)
    {
        return x > glyph.X - 1 && x < glyph.X + 301;
    }
}

/// <summary>On which side of the heads the first beam is</summary>
public class BeamReader : IDrawingReader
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
public class GraceReader : IDrawingReader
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
public class GraceColumnReader : IDrawingReader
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
public class RestBeamReader : IDrawingReader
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
public class ShortBeamReader : IDrawingReader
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
public class LongestStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return Drawing.Spaces(drawing.LongestBox()) + " spaces";
    }
}

/// <summary>How far a flag is over the highest head, counted from where the stem starts beside
/// that head</summary>
public class FlagReader : IDrawingReader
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
public class RestDotReader : IDrawingReader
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

/// <summary>Whether the first two heads of two voices are at the same place</summary>
public class TwoHeadsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<double> places = new List<double>();
        foreach (string name in new[] { "quarter stem up", "cross", "diamond" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name)) places.Add(glyph.X);
        }
        return Math.Abs(places[0] - places[1]) < 0.1 ? "same place" : "beside";
    }
}

/// <summary>For each pair of small parentheses: how far the first one is in front of a glyph, how
/// far the second one is behind the end of another, and how much higher than the first glyph they
/// are, in staff spaces</summary>
public class ParenthesesReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    readonly string first;
    readonly string last;

    private ParenthesesReader(string first, string last)
    {
        this.first = first;
        this.last = last;
    }

    public class Builder
    {
        string? first;
        string? last;

        public Builder First(string first)
        {
            this.first = first;
            return this;
        }

        public Builder Last(string last)
        {
            this.last = last;
            return this;
        }

        public ParenthesesReader Build()
        {
            if (first is null || last is null)
            {
                throw new InvalidOperationException("a ParenthesesReader needs its first and last");
            }
            return new ParenthesesReader(first, last);
        }
    }

    public string Read(Drawing drawing)
    {
        Glyph start = drawing.Glyphs(first)[0];
        Glyph end = drawing.Glyphs(last)[0];
        List<Glyph> left = drawing.Glyphs("left parenthesis");
        List<Glyph> right = drawing.Glyphs("right parenthesis");
        List<string> pairs = new List<string>();
        for (int i = 0; i < left.Count; i++)
        {
            double before = start.X - (left[i].X + Width * left[i].Scale);
            double after = right[i].X - (end.X + Width * end.Scale);
            double over = left[i].Y - start.Y;
            pairs.Add(
                Spaces(before) + " before, " + Spaces(after) + " after, " + Spaces(over) + " over");
        }
        return string.Join("; ", pairs);
    }

    static double Spaces(double distance)
    {
        return Math.Round(distance / Drawing.StaffSpace, 2);
    }
}

/// <summary>Each second note of a trill, which is a small head: its accidental, how many steps it
/// is above the bottom line, the number of the note that it comes after, and whether it is in
/// parentheses and does not touch what is next to it</summary>
public class TrillHeadReader : IDrawingReader
{
    const double Width = 300;
    const double Small = 0.63;

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        List<Glyph> small = new List<Glyph>();
        string[] names = {
            "quarter stem up", "quarter stem down", "half stem up", "half stem down", "whole",
            "head", "eighth stem up"
        };
        foreach (string name in names)
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                bool isSmall = Math.Abs(glyph.Scale - Small) < 0.01;
                if (isSmall) small.Add(glyph);
                else notes.Add(glyph);
            }
        }
        List<string> found = new List<string>();
        foreach (Glyph head in small)
        {
            double from = head.X;
            string sign = "";
            foreach (string name in new[] { "sharp", "flat", "natural", "double sharp" })
            {
                foreach (Glyph glyph in drawing.Glyphs(name))
                {
                    double before = head.X - glyph.X;
                    bool isIts = Math.Abs(glyph.Y - head.Y) < 0.1 && before > 0 && before < Width;
                    if (!isIts || Math.Abs(glyph.Scale - Small) > 0.01) continue;
                    sign = name + " ";
                    from = glyph.X;
                }
            }
            double step = Math.Round(head.Y / (Drawing.StaffSpace / 2));
            int note = 0;
            bool isClear = IsBetweenParentheses(drawing, from, head);
            foreach (Glyph other in notes)
            {
                if (other.X < head.X) note++;
                bool isBefore = other.X + Width < from;
                bool isAfter = other.X > head.X + Small * Width;
                if (!isBefore && !isAfter) isClear = false;
            }
            found.Add(sign + step + " after " + note + (isClear ? "" : ", not clear"));
        }
        return found.Count == 0 ? "none" : string.Join("; ", found);
    }

    static bool IsBetweenParentheses(Drawing drawing, double from, Glyph head)
    {
        bool hasLeft = false;
        bool hasRight = false;
        foreach (Glyph glyph in drawing.Glyphs("left parenthesis"))
        {
            double gap = from - (glyph.X + Width * glyph.Scale);
            if (Math.Abs(glyph.Y - head.Y) < 0.1 && gap > 0 && gap < Width / 2) hasLeft = true;
        }
        foreach (Glyph glyph in drawing.Glyphs("right parenthesis"))
        {
            double gap = glyph.X - (head.X + Small * Width);
            if (Math.Abs(glyph.Y - head.Y) < 0.1 && gap > 0 && gap < Width / 2) hasRight = true;
        }
        return hasLeft && hasRight;
    }
}
