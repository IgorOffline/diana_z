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
            DrawDrums(new CountReader(Expected), @"<< { hh8 hh } \\ { bd4 } >>"),
            Is.EqualTo(Expected));
    }

    private string DrawDrums(IDrawingReader reader, string drums)
    {
        return DrawScore(reader, @"\new DrumStaff \drummode { " + drums + " }");
    }
}
