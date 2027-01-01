using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>What is drawn away from its place, such as "1 -0.5: 2 letter" for two letters that are
/// one staff space to the right and half of one down, in the order of the first sign of each
/// </summary>
public class MovedReader : IDrawingReader
{
    static readonly Regex moved =
        new Regex(@"<g transform=""translate\((\S+) (\S+)\)"">(<(?!g ).*?)</g>");

    public string Read(Drawing drawing)
    {
        List<string> places = new List<string>();
        Dictionary<string, List<string>> signs = new Dictionary<string, List<string>>();
        foreach (Match match in moved.Matches(drawing.Svg))
        {
            string place = Drawing.Spaces(Drawing.Number(match, 1)) + " "
                + Drawing.Spaces(Drawing.Number(match, 2));
            if (!signs.ContainsKey(place))
            {
                places.Add(place);
                signs.Add(place, new List<string>());
            }
            signs[place].Add(ColorReader.Name(match.Groups[3].Value));
        }
        List<string> all = new List<string>();
        foreach (string place in places)
        {
            all.Add(place + ": " + ColorReader.Counted(signs[place]));
        }
        return string.Join("; ", all);
    }
}
