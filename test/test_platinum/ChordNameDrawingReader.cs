using System;
using System.Collections.Generic;

/// <summary>Where a letter of a chord name starts, from the head of the note under it</summary>
class ChordStartReader : IDrawingReader
{
    readonly string letter;
    readonly int note;

    public ChordStartReader(string letter, int note)
    {
        this.letter = letter;
        this.note = note;
    }

    public string Read(Drawing drawing)
    {
        Glyph name = drawing.Glyphs(letter)[0];
        List<Glyph> heads = drawing.Glyphs("quarter stem up");
        double distance = name.X - heads[note].X;
        if (Math.Abs(distance) < 0.01) return "at its note";
        return Math.Round(distance / Drawing.StaffSpace, 2) + " spaces off";
    }
}

/// <summary>How large and how high one glyph is, next to another</summary>
class RaisedReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    public RaisedReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    public string Read(Drawing drawing)
    {
        Glyph glyph = drawing.Glyphs(name)[0];
        Glyph root = drawing.Glyphs(other)[0];
        string size = glyph.Scale < root.Scale ? "smaller" : "not smaller";
        string height = glyph.Y > root.Y ? "higher" : "not higher";
        return size + ", " + height;
    }
}

/// <summary>How many staff spaces one glyph is over another</summary>
class LineOrderReader : IDrawingReader
{
    readonly string upper;
    readonly string lower;

    public LineOrderReader(string upper, string lower)
    {
        this.upper = upper;
        this.lower = lower;
    }

    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs(upper)[0].Y - drawing.Glyphs(lower)[0].Y;
        double spaces = Math.Round(Math.Abs(up) / Drawing.StaffSpace, 2);
        return spaces + (up > 0 ? " over" : " under");
    }
}
