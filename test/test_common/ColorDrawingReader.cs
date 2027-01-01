using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>What is drawn in each color, such as "ff0000: 2 head, 1 stem", in the order of the
/// first sign of each</summary>
public class ColorReader : IDrawingReader
{
    static readonly Regex colored = new Regex(@"<g fill=""#(\w+)"">(.*?)</g>");

    static readonly string[] names =
    {
        "quarter stem up", "quarter stem down", "head", "half head", "stem", "eighth flag up",
        "eighth flag down", "half rest", "quarter rest", "eighth rest", "dot", "sharp", "flat",
        "triplet", "staccato above", "fermata", "p", "f", "breath",
    };

    /// <summary>The same without its colors, as if all of it were black</summary>
    public static string WithoutColors(string svg)
    {
        Match one = colored.Match(svg);
        while (one.Success)
        {
            string black = one.Groups[2].Value.Replace("#" + one.Groups[1].Value, "currentColor");
            svg = svg.Substring(0, one.Index) + black + svg.Substring(one.Index + one.Length);
            one = colored.Match(svg, one.Index);
        }
        return svg;
    }

    public string Read(Drawing drawing)
    {
        List<string> colors = new List<string>();
        Dictionary<string, List<string>> signs = new Dictionary<string, List<string>>();
        foreach (Match match in colored.Matches(drawing.Svg))
        {
            string color = match.Groups[1].Value;
            if (!signs.ContainsKey(color))
            {
                colors.Add(color);
                signs.Add(color, new List<string>());
            }
            signs[color].Add(Name(match.Groups[2].Value));
        }
        List<string> all = new List<string>();
        foreach (string color in colors) all.Add(color + ": " + Counted(signs[color]));
        return string.Join("; ", all);
    }

    internal static string Counted(List<string> signs)
    {
        List<string> all = new List<string>();
        foreach (string sign in signs)
        {
            int count = 0;
            foreach (string other in signs)
            {
                if (other == sign) count++;
            }
            string counted = count + " " + sign;
            if (!all.Contains(counted)) all.Add(counted);
        }
        return string.Join(", ", all);
    }

    internal static string Name(string path)
    {
        foreach (string name in names)
        {
            if (name != "stem" && path.Contains("glyph-" + Drawing.Code(name))) return name;
        }
        if (path.StartsWith("<rect")) return "stem";
        return path.Contains("glyph-") ? "letter" : "line";
    }
}

/// <summary>The heads of shape notes from left to right, such as "do re*", where a * is for a
/// hollow one; fa has its stem on its upright side, so it is fa up or fa down</summary>
public class ShapeNoteReader : IDrawingReader
{
    static readonly Regex shape = new Regex(
        @"<path fill=""(\w+)"" stroke=""currentColor"" stroke-linejoin=""round"""
        + @" stroke-width=""\S+"" d=""M (\S+) (\S+) (L [^""]*)Z""/>");

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> heads = new SortedDictionary<double, string>();
        foreach (Match match in shape.Matches(ColorReader.WithoutColors(drawing.Svg)))
        {
            double x = Number(match.Groups[2].Value);
            string hollow = match.Groups[1].Value == "none" ? "*" : "";
            heads.Add(x, Name(match, x) + hollow);
        }
        return string.Join(" ", heads.Values);
    }

    internal static string Name(Match match, double x)
    {
        string[] points = match.Groups[4].Value.Trim().Split(' ');
        int lines = match.Groups[4].Value.Split('L').Length - 1;
        if (match.Groups[4].Value.Contains("C")) return lines == 2 ? "re" : "ti";
        double y = Number(match.Groups[3].Value);
        bool isLevel = Number(points[2]) == y;
        if (lines == 3) return Number(points[1]) == x ? "la" : "mi";
        double lastX = Number(points[4]);
        double nextX = Number(points[1]);
        if (!isLevel) return "?";
        if (Math.Abs(lastX - (x + nextX) / 2) < 1) return "do";
        return lastX == nextX && nextX > x ? "fa up" : "fa down";
    }

    static double Number(string text)
    {
        return double.Parse(text, CultureInfo.InvariantCulture);
    }
}
