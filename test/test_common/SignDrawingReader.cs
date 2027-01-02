using System;
using System.Collections.Generic;
using System.Globalization;

// The signs at a note, such as fingers, arpeggios and pedals

/// <summary>Whether marks are over both staves of a piano, between them, or under both</summary>
public class CrossingMarkReader : IDrawingReader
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
public class CrossingSignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return Math.Abs(sharps[0].X - sharps[1].X) < 0.1 ? "one column" : "two columns";
    }
}

/// <summary>How high the first arpeggio is, in staff spaces, how many waves it has, and whether it
/// is to the left of the heads and accidentals nearest to it, and to the right of the slide
/// </summary>
public class ArpeggioReader : IDrawingReader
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

/// <summary>How high the arrow, bracket or parenthesis in front of the first chord is with its wavy
/// line, and which way an arrow points</summary>
public class ArpeggioShapeReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        if (drawing.Brackets.Count > 0) return "bracket " + Height(drawing.Brackets[0]);
        if (drawing.Parentheses.Count > 0) return "parenthesis " + Height(drawing.Parentheses[0]);
        ArpeggioShape arrow = drawing.Arrows[0];
        Arpeggio wave = drawing.Arpeggios[0];
        bool isUp = arrow.FromY > arrow.ToY;
        // The line comes into the arrow from behind, right under or over its tip
        double end = isUp ? wave.High : wave.Low;
        bool isJoined = Math.Abs(wave.X - arrow.FromX) < 0.1
            && Math.Abs(end - arrow.FromY) < Math.Abs(arrow.ToY - arrow.FromY);
        double height = isUp ? arrow.FromY - wave.Low : wave.High - arrow.FromY;
        return (isUp ? "up " : "down ") + Drawing.Spaces(height)
            + (isJoined ? "" : ", not joined");
    }

    static string Height(ArpeggioShape shape)
    {
        return Drawing.Spaces(shape.ToY - shape.FromY);
    }
}

/// <summary>Where the second arpeggio is from the first one</summary>
public class ArpeggiosReader : IDrawingReader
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
public class PedalSignsReader : IDrawingReader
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

/// <summary>Whether the 1 and the 0 of a 10 are next to each other, in this order</summary>
public class TwoDigitReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph one = drawing.Glyphs("tuplet 1")[0];
        Glyph zero = drawing.Glyphs("tuplet 0")[0];
        string order = one.X < zero.X ? "1 before 0" : "0 before 1";
        return order + (Math.Abs(one.Y - zero.Y) < 1 ? ", in line" : ", not in line");
    }
}

/// <summary>
/// Whether each of these signs is over the heads of all quarters or under them, from the lowest
/// sign up
/// </summary>
public class AroundReader : IDrawingReader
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

/// <summary>How many different heights the whole notes of the tempo marks and the sixteenths have
/// </summary>
public class StackReader : IDrawingReader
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

/// <summary>What is drawn for a pedal with a line, and the quarters, from left to right</summary>
public class PedalReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (Glyph glyph in drawing.Glyphs("letter S")) parts[glyph.X] = "S";
        // What starts at the same place is a little apart here, so that nothing is lost
        foreach (Glyph glyph in drawing.Glyphs("pedal")) parts[glyph.X - 0.01] = "Ped";
        foreach (Glyph glyph in drawing.Glyphs("quarter stem down")) parts[glyph.X + 0.02] = "note";
        foreach (double line in drawing.PedalLines) parts[line + 0.01] = "line";
        foreach (double hook in drawing.OctaveHooks) parts[hook] = "hook";
        // Each peak is two lines, of which the first one goes up
        foreach (Slide slide in drawing.Slides)
        {
            if (slide.ToY > slide.FromY) parts[slide.FromX] = "peak";
        }
        return string.Join(" ", parts.Values);
    }
}

/// <summary>How far to the right of the whole note the Ped. starts</summary>
public class PedalPlaceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double distance = drawing.Glyphs("pedal")[0].X - drawing.Glyphs("whole")[0].X;
        return Math.Round(distance).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>Whether all mordents are equally high</summary>
public class MordentReader : IDrawingReader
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
public class FingerReader : IDrawingReader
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

/// <summary>What is after the note of a tempo, from left to right: =72-80</summary>
public class TempoReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        for (int digit = 0; digit <= 9; digit++)
        {
            foreach (Glyph glyph in drawing.Glyphs("small " + digit)) parts[glyph.X] = digit + "";
        }
        foreach (double[] line in drawing.TempoLines)
        {
            // The two lines of a = start at the same place
            parts[line[0]] = parts.ContainsKey(line[0]) ? "=" : "-";
        }
        return string.Join("", parts.Values);
    }
}

/// <summary>The strings and fingers of one note or chord, from the nearest to the farthest, with
/// the strings in parentheses: 1 (5) over</summary>
public class StringReader : IDrawingReader
{
    static readonly string[] names =
    {
        "finger 0", "finger 1", "finger 2", "finger 3", "finger 4", "finger 5", "finger 6",
        "finger 9", "fermata", "accent below"
    };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> over = new SortedDictionary<double, string>();
        SortedDictionary<double, string> under = new SortedDictionary<double, string>();
        List<Glyph> inCircles = new List<Glyph>();
        foreach (double[] circle in drawing.Circles)
        {
            double edge = circle[2] + 0.06 * Drawing.StaffSpace;
            if (circle[1] + edge > drawing.Top + 1 || circle[1] - edge < drawing.Bottom - 1)
            {
                return "a circle beyond the page";
            }
            SortedDictionary<double, string> digits = new SortedDictionary<double, string>();
            foreach (string name in names)
            {
                foreach (Glyph glyph in drawing.Glyphs(name))
                {
                    double x = glyph.X + 150 * glyph.Scale;
                    double y = glyph.Y + 125 * glyph.Scale;
                    if (Math.Abs(x - circle[0]) > circle[2]) continue;
                    if (Math.Abs(y - circle[1]) > 1) continue;
                    digits[x] = name.Substring(name.IndexOf(' ') + 1);
                    inCircles.Add(glyph);
                }
            }
            string number = "(" + string.Join("", digits.Values) + ")";
            if (circle[1] - edge >= 4 * Drawing.StaffSpace) over[circle[1]] = number;
            else if (circle[1] + edge <= 0) under[-circle[1]] = number;
            else return number + " in the staff";
        }
        foreach (string name in names)
        {
            string last = name.Substring(name.IndexOf(' ') + 1);
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                if (inCircles.Contains(glyph)) continue;
                if (glyph.Y >= 4 * Drawing.StaffSpace) over[glyph.Y + 125] = last;
                else under[-glyph.Y - 125] = last;
            }
        }
        List<string> all = new List<string>();
        if (over.Count > 0) all.Add(string.Join(" ", over.Values) + " over");
        if (under.Count > 0) all.Add(string.Join(" ", under.Values) + " under");
        return string.Join(", ", all);
    }
}

/// <summary>The signs that are not from the font, and a few that are, from left to right, and from
/// the bottom to the top at one note: U under, thumb over</summary>
public class DrawnSignReader : IDrawingReader
{
    static readonly string[] glyphs =
    {
        "segno", "coda", "square coda", "fermata", "finger 1"
    };

    public string Read(Drawing drawing)
    {
        List<KeyValuePair<string, double[]>> all =
            new List<KeyValuePair<string, double[]>>(drawing.DrawnSigns);
        foreach (Hairpin wedge in drawing.Hairpins)
        {
            // A swell is a wedge that opens and one that closes
            if (wedge.FromOpen > wedge.ToOpen) continue;
            double x = wedge.ToX + 0.15 * Drawing.StaffSpace;
            all.Add(new KeyValuePair<string, double[]>("swell", new double[] { x, wedge.Y }));
        }
        foreach (double[] circle in drawing.Circles)
        {
            string ring = circle[2] > 0.4 * Drawing.StaffSpace ? "ring" : "cut ring";
            all.Add(new KeyValuePair<string, double[]>(ring, circle));
        }
        foreach (string name in glyphs)
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double[] middle = new double[] { glyph.X + 150, glyph.Y + 125 };
                all.Add(new KeyValuePair<string, double[]>(name, middle));
            }
        }
        all.Sort(Compare);
        List<string> found = new List<string>();
        foreach (KeyValuePair<string, double[]> sign in all)
        {
            double y = sign.Value[1];
            bool isOver = y > 4 * Drawing.StaffSpace;
            if (!isOver && y > 0) return sign.Key + " in the staff";
            found.Add(sign.Key + (isOver ? " over" : " under"));
        }
        return string.Join(", ", found);
    }

    static int Compare(KeyValuePair<string, double[]> one, KeyValuePair<string, double[]> other)
    {
        bool isSameNote = Math.Abs(one.Value[0] - other.Value[0]) < 5;
        int place = isSameNote ? 1 : 0;
        return one.Value[place].CompareTo(other.Value[place]);
    }
}

/// <summary>The letters of the fingers that pluck, from left to right and from the bottom to the
/// top: whether each is over the staff, under it or after a head, and whether it is in the way of
/// something</summary>
public class PluckReader : IDrawingReader
{
    static readonly string[] heads = { "quarter stem up", "quarter stem down", "eighth stem up", "head" };

    public string Read(Drawing drawing)
    {
        List<Glyph> letters = new List<Glyph>();
        foreach (string name in new string[] { "p", "i", "m", "a", "x" })
        {
            letters.AddRange(drawing.Glyphs("letter " + name));
        }
        letters.Sort(Compare);
        List<string> found = new List<string>();
        foreach (Glyph letter in letters)
        {
            string name = ((char)Convert.ToInt32(letter.Code, 16)).ToString();
            double right = letter.X + 300 * letter.Scale;
            double top = letter.Y + 250 * letter.Scale;
            foreach (Glyph other in letters)
            {
                bool isBeside = other.X >= right || other.X + 300 * other.Scale <= letter.X;
                bool isOver = other.Y >= top || other.Y + 250 * other.Scale <= letter.Y;
                if (other != letter && !isBeside && !isOver) return name + " on another letter";
            }
            string place = "away from the notes";
            foreach (string head in heads)
            {
                foreach (Glyph glyph in drawing.Glyphs(head))
                {
                    bool isBeside = glyph.X >= right || glyph.X + 300 <= letter.X;
                    bool isLevel = glyph.Y + 125 > letter.Y && glyph.Y - 125 < top;
                    if (!isBeside && isLevel) return name + " on a head";
                    bool isNext = letter.X > glyph.X && letter.X < glyph.X + 900;
                    if (isNext && isLevel && isBeside) place = "after";
                }
            }
            if (place != "after" && letter.Y >= 4 * Drawing.StaffSpace) place = "over";
            if (place != "after" && top <= 0) place = "under";
            foreach (Slide slide in drawing.Slides)
            {
                if (slide.FromX < right && slide.ToX > letter.X) return name + " on a slide";
            }
            foreach (Slide bend in drawing.Bends)
            {
                if (bend.FromX < right && bend.ToX > letter.X) return name + " on a bend";
            }
            found.Add(name + " " + place);
        }
        return string.Join(", ", found);
    }

    static int Compare(Glyph one, Glyph other)
    {
        bool isSameColumn = Math.Abs(one.X - other.X) < 5;
        return isSameColumn ? one.Y.CompareTo(other.Y) : one.X.CompareTo(other.X);
    }
}

/// <summary>The fingers, thumbs, letters and strings of small notes, from left to right, and
/// whether each is over the stems or under the heads</summary>
public class SmallMarkReader : IDrawingReader
{
    static readonly string[] names =
    {
        "finger 1", "finger 2", "finger 3", "letter p", "letter i"
    };

    public string Read(Drawing drawing)
    {
        double stems = double.NegativeInfinity;
        // Each finger is over its own part of a slanting beam
        bool isBeamed = drawing.Beams.Count > 0;
        foreach (Glyph flag in drawing.Glyphs("eighth flag up")) stems = Math.Max(stems, flag.Y);
        SortedDictionary<double, string> found = new SortedDictionary<double, string>();
        foreach (string name in names)
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double[]? circle = CircleAround(drawing, glyph);
                bool isSmall = circle is not null
                    ? circle[2] < 0.7 * Drawing.StaffSpace : glyph.Scale < 0.8;
                string place = "beside";
                bool isOverStem = !isSmall || glyph.Y > stems || isBeamed;
                if (isOverStem && glyph.Y >= 4 * Drawing.StaffSpace) place = "over";
                if (glyph.Y + 250 * glyph.Scale <= 0) place = "under";
                // From left to right, and from the bottom to the top
                found[glyph.X + glyph.Y / 10000] = (isSmall ? "" : "large ")
                    + (circle is not null ? "string " : "") + name.Substring(name.IndexOf(' ') + 1)
                    + " " + place;
            }
        }
        return string.Join(", ", found.Values);
    }

    // The circle of a string number, around the middle of the glyph, if it has one
    static double[]? CircleAround(Drawing drawing, Glyph glyph)
    {
        foreach (double[] circle in drawing.Circles)
        {
            bool isAroundX = Math.Abs(circle[0] - glyph.X - 150 * glyph.Scale) < circle[2];
            bool isAroundY = Math.Abs(circle[1] - glyph.Y - 125 * glyph.Scale) < circle[2];
            if (isAroundX && isAroundY) return circle;
        }
        return null;
    }
}

/// <summary>Whether each finger is under the only slur, wherever that is</summary>
public class FingerUnderSlurReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        if (drawing.Slurs.Count != 1) return drawing.Slurs.Count + " slurs";
        foreach (Glyph glyph in drawing.Glyphs("finger 1"))
        {
            double middle = glyph.X + 150 * glyph.Scale;
            bool isBesideSlur = middle < drawing.Slurs[0].FromX || middle > drawing.Slurs[0].ToX;
            double height = isBesideSlur ? 0 : drawing.Slurs[0].HeightAt(middle);
            if (glyph.Y + 250 * glyph.Scale > height) return "in the way of the slur";
        }
        return "under the slur";
    }
}

/// <summary>The articulations and ornaments of small notes, from left to right: whether each is
/// over the staff, under it or in it, and whether it is in the way of the slur</summary>
public class SmallSignReader : IDrawingReader
{
    static readonly string[] names =
    {
        "staccato above", "staccato below", "accent above", "accent below", "trill", "turn",
        "up bow", "fermata", "fermata below"
    };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> found = new SortedDictionary<double, string>();
        foreach (string name in names)
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double top = glyph.Y + 250 * glyph.Scale;
                string place = "in";
                if (glyph.Y >= 4 * Drawing.StaffSpace) place = "over";
                if (top <= 0) place = "under";
                double middle = glyph.X + 150 * glyph.Scale;
                foreach (Slur slur in drawing.Slurs)
                {
                    if (middle < slur.FromX || middle > slur.ToX) continue;
                    place += glyph.Y > slur.HeightAt(middle) ? ", over the slur" : "";
                    place += top < slur.HeightAt(middle) ? ", under the slur" : "";
                }
                found[glyph.X + glyph.Y / 10000] =
                    (glyph.Scale < 0.8 ? "" : "large ") + name.Split(' ')[0] + " " + place;
            }
        }
        return string.Join("; ", found.Values);
    }
}

/// <summary>Whether the hairpins, two for each swell, touch</summary>
public class FarApartReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        drawing.Hairpins.Sort((one, other) => one.FromX.CompareTo(other.FromX));
        for (int index = 1; index < drawing.Hairpins.Count; index++)
        {
            if (drawing.Hairpins[index].FromX < drawing.Hairpins[index - 1].ToX) return "touching";
        }
        return drawing.Hairpins.Count == 4 ? "apart" : drawing.Hairpins.Count + " hairpins";
    }
}

/// <summary>How many hairpins there are, and whether the last one ends before some glyph</summary>
public class HairpinBeforeReader : IDrawingReader
{
    readonly string name;

    public HairpinBeforeReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        int count = drawing.Hairpins.Count;
        if (count == 0) return "0 hairpin";
        foreach (Hairpin wedge in drawing.Hairpins)
        {
            if (wedge.ToX - wedge.FromX < Drawing.StaffSpace) return "too short";
        }
        bool isBefore = drawing.Hairpins[count - 1].ToX < drawing.Glyphs(name)[0].X;
        return count + " hairpin, " + (isBefore ? "before " : "not before ") + name;
    }
}

/// <summary>How high the arpeggios are, in staff spaces, from left to right, and whether each is
/// clear of the one before it</summary>
public class SmallArpeggioReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        drawing.Arpeggios.Sort((one, other) => one.X.CompareTo(other.X));
        List<string> found = new List<string>();
        for (int index = 0; index < drawing.Arpeggios.Count; index++)
        {
            Arpeggio wave = drawing.Arpeggios[index];
            string height = Math.Round((wave.High - wave.Low) / Drawing.StaffSpace, 2) + " high";
            if (index > 0)
            {
                Arpeggio before = drawing.Arpeggios[index - 1];
                bool isBeside = wave.X - before.X > 0.3 * Drawing.StaffSpace;
                bool isOver = wave.Low > before.High || before.Low > wave.High;
                if (!isBeside && !isOver) height += " on the one before";
            }
            found.Add(height);
        }
        return string.Join(", ", found);
    }
}
