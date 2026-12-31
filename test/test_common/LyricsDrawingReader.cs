using System;
using System.Collections.Generic;

// The syllables of lyrics, their hyphens and the lines under the notes they are held for

/// <summary>How far the middle of the first letter a is from that of one of the quarters</summary>
public class SyllableReader : IDrawingReader
{
    // Each letter is 400 of the 1000 units of its font, which are 2.2 staff spaces, and each
    // glyph of the music font is 300 wide
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string quarter;
    readonly int place;

    public SyllableReader(string quarter, int place)
    {
        this.quarter = quarter;
        this.place = place;
    }

    public string Read(Drawing drawing)
    {
        Glyph letter = drawing.Glyphs("letter a")[0];
        Glyph note = drawing.Glyphs(quarter)[place];
        double distance = letter.X + LetterWidth / 2 - (note.X + 150);
        if (Math.Abs(distance) < 0.01) return "centered";
        return Math.Round(distance / Drawing.StaffSpace, 2) + " spaces off";
    }
}

/// <summary>The hyphens and the lines under held notes, and where they are: each hyphen between
/// the letters around it, and each line from the letter before it to the end of a quarter</summary>
public class LyricsLineReader : IDrawingReader
{
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        List<Glyph> notes = drawing.Glyphs("quarter stem up");
        List<string> all = new List<string>();
        foreach (double[] hyphen in drawing.Hyphens)
        {
            bool isBetween = HasLetter(letters, hyphen[0], -1) && HasLetter(letters, hyphen[1], 1);
            all.Add(isBetween ? "hyphen" : "hyphen at the end");
        }
        foreach (double[] line in drawing.HeldLines)
        {
            bool endsAtNote = false;
            foreach (Glyph note in notes)
            {
                if (Math.Abs(note.X + 300 - line[1]) < 0.01) endsAtNote = true;
            }
            all.Add(endsAtNote ? "line to a note" : "line to the end");
        }
        return all.Count == 0 ? "none" : string.Join(", ", all);
    }

    // Whether a letter ends a little before x, for side -1, or starts a little after it
    static bool HasLetter(List<Glyph> letters, double x, int side)
    {
        foreach (Glyph letter in letters)
        {
            double edge = side < 0 ? letter.X + LetterWidth : letter.X;
            double gap = side * (edge - x);
            if (gap > 0 && gap < 2 * Drawing.StaffSpace) return true;
        }
        return false;
    }
}

/// <summary>Whether all the letters with one name end before any with another one starts
/// </summary>
public class ApartReader : IDrawingReader
{
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string first;
    readonly string second;

    private ApartReader(string first, string second)
    {
        this.first = first;
        this.second = second;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? first;
        string? second;

        public Builder First(string first)
        {
            this.first = first;
            return this;
        }

        public Builder Second(string second)
        {
            this.second = second;
            return this;
        }

        public ApartReader Build()
        {
            if (first is null || second is null)
            {
                throw new InvalidOperationException("an ApartReader needs its first and second");
            }
            return new ApartReader(first, second);
        }
    }

    public string Read(Drawing drawing)
    {
        double end = double.NegativeInfinity;
        foreach (Glyph letter in drawing.Glyphs(first)) end = Math.Max(end, letter.X + LetterWidth);
        double start = double.PositiveInfinity;
        foreach (Glyph letter in drawing.Glyphs(second)) start = Math.Min(start, letter.X);
        return end < start ? "apart" : "overlapping";
    }
}

/// <summary>Where the letters b of the number of a verse are: how far the first one is
/// from the start of the staff, how far the last one is in front of the first a or quarter, and
/// where that quarter is</summary>
public class VerseNumberReader : IDrawingReader
{
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string after;

    public VerseNumberReader(string after)
    {
        this.after = after;
    }

    public string Read(Drawing drawing)
    {
        string note = "note at " + Spaces(drawing.Glyphs("quarter stem down")[0].X);
        List<Glyph> number = drawing.Glyphs("letter b");
        if (number.Count == 0) return note;
        double start = double.PositiveInfinity;
        double end = double.NegativeInfinity;
        foreach (Glyph letter in number)
        {
            start = Math.Min(start, letter.X);
            end = Math.Max(end, letter.X + LetterWidth);
        }
        double gap = drawing.Glyphs(after)[0].X - end;
        return "from " + Spaces(start) + ", " + Spaces(gap) + " in front, " + note;
    }

    static string Spaces(double distance)
    {
        return Math.Round(distance / Drawing.StaffSpace, 2) + "";
    }
}
