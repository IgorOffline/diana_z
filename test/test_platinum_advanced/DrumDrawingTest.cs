using NUnit.Framework;

/// <summary>Where drums are on their staff, and the heads and signs that they have</summary>
[TestFixture]
public class DrumDrawingTest : DrawingTest
{
    // In steps over the bottom line, from low to high
    [TestCase("tomfl1 bd tomfh toml", "whole", "whole: 0 1 2 3")]
    [TestCase("tomml1 sn tommh tomh", "whole", "whole: 4 5 6 8")]
    [TestCase("hhp4 ss hh cymr", "cross", "cross: -1 5 7 9")]
    public void EveryDrumHasAPlace(string drums, string glyph, string expected)
    {
        Assert.That(DrawDrums(new StepReader(glyph), drums), Is.EqualTo(expected));
    }

    // A drum has the head of its own at every length, but some are hollow for long notes
    [TestCase("sn4 hh hh2", "1 quarter stem down, 1 cross, 1 hollow cross")]
    [TestCase("cymc4 r hhho2 cymc1", "3 circled cross, 0 cross")]
    [TestCase("cb4 hc cb2 cb1", "2 triangle, 2 hollow triangle")]
    [TestCase("vibs4 r vibs2 cyms1", "1 filled diamond, 1 diamond, 1 whole diamond")]
    public void HeadsOfDrums(string drums, string expected)
    {
        Assert.That(DrawDrums(new CountReader(expected), drums), Is.EqualTo(expected));
    }

    // A sign that belongs to the drum has its side, also when the drum is in a chord
    [TestCase("hho4", "open", "open: 8.9")]
    [TestCase("hhs4", "open", "open: -4.9")]
    [TestCase("<bd hho>4", "open", "open: 8.9")]
    [TestCase("hhc4", "stopped", "stopped: 8.9")]
    public void SignsOfDrums(string drums, string glyph, string expected)
    {
        Assert.That(DrawDrums(new StepReader(glyph), drums), Is.EqualTo(expected));
    }

    // A drum staff starts with the percussion clef, and has no key
    [TestCase(@"\clef percussion", "1 percussion clef, 0 percussion box clef")]
    [TestCase(@"\clef varpercussion", "0 percussion clef, 1 percussion box clef")]
    [TestCase("", "1 percussion clef, 0 sharp")]
    public void ClefsOfDrums(string clef, string expected)
    {
        Assert.That(
            DrawDrums(new CountReader(expected), clef + " sn4 bd"), Is.EqualTo(expected));
    }

    // One voice for the hands with its stems up, and one for the feet
    [Test]
    public void HandsAndFeet()
    {
        const string Expected = "2 cross, 1 quarter stem down, 1 beam";
        Assert.That(
            DrawDrums(new CountReader(Expected), @"<< { hh8[ hh] } \\ { bd4 } >>"),
            Is.EqualTo(Expected));
    }

    // The same drum may have another place and head in each style; all of these are on five lines
    [TestCase("timbales", "timl1 timh", "whole", "whole: 3 5")]
    [TestCase("timbales", "ssl4 ssh r2", "cross", "cross: 3 5")]
    [TestCase("timbales", "cb4", "triangle", "triangle: 6")]
    [TestCase("congas", "cgl1 cglo cgho cgh", "whole", "whole: 3 3 5 5")]
    [TestCase("bongos", "bolm1 bol boh bohm", "whole", "whole: 3 3 5 5")]
    [TestCase("percussion", "tamb1 guis cl hc", "whole", "whole: 4 4 4 4")]
    [TestCase("percussion", "tri4 trio trim cab", "cross", "cross: 4 4 4 4")]
    // No style knows a whistle
    [TestCase("congas", "whs1", "whole", "whole: 4")]
    public void DrumsOfAStyle(string style, string drums, string glyph, string expected)
    {
        Assert.That(
            DrawDrums(new StepReader(glyph), drums, "drumStyleTable = #" + style + "-style"),
            Is.EqualTo(expected));
    }

    // Those that are open or stopped, and the short and long guiro, have their sign already
    [TestCase("congas", "cgho4 cglm cgh", "1 open, 1 stopped")]
    [TestCase("bongos", "bolo4 bohm bol", "1 open, 1 stopped")]
    [TestCase("percussion", "trio4 trim tri", "1 open, 1 stopped")]
    [TestCase("percussion", "guis4 guil gui", "1 staccato above, 1 tenuto above")]
    public void SignsOfAStyle(string style, string drums, string expected)
    {
        Assert.That(
            DrawDrums(
                new CountReader(expected), drums, "drumStyleTable = #" + style + "-style"),
            Is.EqualTo(expected));
    }

    // From the bottom line: the middle of the staff stays where it is, however many lines there are
    [TestCase(1, "whole: 1 -1")]
    [TestCase(2, "whole: 2 0")]
    [TestCase(3, "whole: 3 1")]
    [TestCase(4, "whole: 4 2")]
    [TestCase(5, "whole: 5 3")]
    public void DrumsOnFewerLines(int count, string expected)
    {
        Assert.That(
            DrawDrums(new StepReader("whole"), "boh1 bol", Bongos(count)), Is.EqualTo(expected));
    }

    // Whole rests hang from a line, and half rests lie on one
    [TestCase(1, "r1", "whole rest", "whole rest: 0")]
    [TestCase(2, "r1", "whole rest", "whole rest: 2")]
    [TestCase(3, "r1", "whole rest", "whole rest: 4")]
    [TestCase(4, "r1", "whole rest", "whole rest: 4")]
    [TestCase(1, "r2", "half rest", "half rest: 0")]
    [TestCase(2, "r2", "half rest", "half rest: 0")]
    [TestCase(3, "r2", "half rest", "half rest: 2")]
    [TestCase(4, "r2", "half rest", "half rest: 2")]
    [TestCase(2, "r4", "quarter rest", "quarter rest: 1")]
    [TestCase(1, @"<< { r1 } \\ { r1 } >>", "whole rest", "whole rest: 4 -4 with lines at 4 -4")]
    [TestCase(2, @"<< { r1 } \\ { r1 } >>", "whole rest", "whole rest: 6 0 with lines at 6")]
    [TestCase(3, @"<< { r1 } \\ { r1 } >>", "whole rest", "whole rest: 8 0 with lines at 8")]
    [TestCase(4, @"<< { r1 } \\ { r1 } >>", "whole rest", "whole rest: 6 0")]
    [TestCase(2, @"<< { r2 } \\ { r2 } >>", "half rest", "half rest: 2 -4 with lines at -4")]
    [TestCase(3, @"<< { r2 } \\ { r2 } >>", "half rest", "half rest: 4 0")]
    public void RestsOnFewerLines(int count, string rests, string glyph, string expected)
    {
        Assert.That(
            DrawDrums(new RestHeightReader(glyph), rests, Bongos(count)), Is.EqualTo(expected));
    }

    private static string Bongos(int lineCount)
    {
        return @"drumStyleTable = #bongos-style \override StaffSymbol.line-count = #" + lineCount;
    }

    private string DrawDrums(IDrawingReader reader, string drums, string options)
    {
        return DrawScore(
            reader, @"\new DrumStaff \with { " + options + @" } \drummode { " + drums + " }");
    }

    private string DrawDrums(IDrawingReader reader, string drums)
    {
        return DrawScore(reader, @"\new DrumStaff \drummode { " + drums + " }");
    }
}
