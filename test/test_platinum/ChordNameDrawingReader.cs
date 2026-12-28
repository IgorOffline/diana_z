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
