using NUnit.Framework;

/// <summary>How far the brackets of octaves are from the staff and its notes</summary>
[TestFixture]
public class OttavaDrawingTest : DrawingTest
{
    const string Padding = @"\override Staff.OttavaBracket.padding = ";

    // In staff spaces from the bottom line to the foot of each 8, which is half a space under the
    // line of its bracket
    [TestCase(@"\ottava 1 c'''4 d''' \ottava 0 c''2", "5.5")]
    [TestCase(@"\ottava -1 c'4 d' \ottava 0 c''2", "-2.8")]
    [TestCase(Padding + @"#0 \ottava 1 c'''4 d''' \ottava 0 c''2", "5.5")]
    [TestCase(Padding + @"#4 \ottava 1 c'''4 d''' \ottava 0 c''2", "8.3")]
    [TestCase(Padding + @"#4 \ottava -1 c'4 d' \ottava 0 c''2", "-6.3")]
    [TestCase(@"\once " + Padding + @"#4 \ottava 1 c'''1 \break c''' \ottava 0 c''", "8.3, -2.7",
        Description = "the rest of the bracket too")]
    public void BracketIsAwayFromTheStaff(string notes, string expected)
    {
        string staff = @"\new Staff { " + notes + " }";
        Assert.That(DrawScore(new BracketHeightReader(), staff), Is.EqualTo(expected));
    }
}

/// <summary>How high the number of each bracket is</summary>
class BracketHeightReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        string found = "";
        foreach (Glyph number in drawing.Glyphs("8"))
        {
            found += (found == "" ? "" : ", ") + Drawing.Spaces(number.Y);
        }
        return found;
    }
}
