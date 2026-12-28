using System;
using System.Collections.Generic;

// The syllables of lyrics, their hyphens and the lines under the notes they are held for

/// <summary>How far the middle of the first letter a is from that of the first quarter</summary>
class SyllableReader : IDrawingReader
{
    // Each letter is 400 of the 1000 units of its font, which are 2.2 staff spaces, and each
    // glyph of the music font is 300 wide
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    public string Read(Drawing drawing)
    {
        Glyph letter = drawing.Glyphs("letter a")[0];
        Glyph note = drawing.Glyphs("quarter stem up")[0];
        double distance = letter.X + LetterWidth / 2 - (note.X + 150);
        if (Math.Abs(distance) < 0.01) return "centered";
        return Math.Round(distance / Drawing.StaffSpace, 2) + " spaces off";
    }
}

/// <summary>The hyphens and the lines under held notes, and where they are: each hyphen between
/// the letters around it, and each line from the letter before it to the end of a quarter</summary>
class LyricsLineReader : IDrawingReader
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
class ApartReader : IDrawingReader
{
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string first;
    readonly string second;

    public ApartReader(string first, string second)
    {
        this.first = first;
        this.second = second;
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
