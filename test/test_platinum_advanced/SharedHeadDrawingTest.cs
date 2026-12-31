using NUnit.Framework;

/// <summary>Different notes of two voices that share one head</summary>
[TestFixture]
public class SharedHeadDrawingTest : DrawingTest
{
    const string Heads = @"\mergeDifferentlyHeadedOn ";

    const string Dots = @"\mergeDifferentlyDottedOn ";

    // The voices have colors, so that it is clear whose head and dots are drawn
    static string Voices(string first, string second)
    {
        return @"<< { \override NoteHead.color = ""red"" \override Dots.color = ""red"" " + first
            + @" } \\ { \override NoteHead.color = ""blue"" \override Dots.color = ""blue"" "
            + second + " } >>";
    }

    string Colors(string before, string first, string second)
    {
        return Draw(new ColorReader(), CMajor, "4/4", before + Voices(first, second) + " r2");
    }

    [TestCase("", "f8 r r4", "f2", "ff0000: 1 head; 0000ff: 1 half head")]
    [TestCase(Heads, "f8 r r4", "f2", "0000ff: 1 half head")]
    [TestCase(Heads, "f2", "f8 r r4", "ff0000: 1 half head")]
    [TestCase(Heads, "f16 r r8 r4", "f2", "0000ff: 1 half head")]
    // They would look the same
    [TestCase(Heads, "f4 r", "f2", "ff0000: 1 head; 0000ff: 1 half head")]
    // Only notes at the same height share a head
    [TestCase(Heads, "g8 r r4", "f2", "ff0000: 1 head; 0000ff: 1 half head")]
    [TestCase("", "f4. r8", "f4 r", "ff0000: 1 head, 1 dot; 0000ff: 1 head")]
    [TestCase(Dots, "f4. r8", "f4 r", "ff0000: 1 head, 1 dot")]
    [TestCase(Dots, "f4 r", "f4. r8", "0000ff: 1 head, 1 dot")]
    [TestCase(Heads, "f8. r16 r4", "f2", "ff0000: 1 head, 1 dot; 0000ff: 1 half head")]
    [TestCase(Heads + Dots, "f8. r16 r4", "f2", "0000ff: 1 half head")]
    // The shared notes of a chord have one head, and its other notes their own
    [TestCase(Heads, "<f a>8 r r4", "<d f>2", "ff0000: 1 head; 0000ff: 2 half head")]
    [TestCase(Heads, "<f a>8 r r4", "<f a>2", "0000ff: 2 half head")]
    public void VoicesShareTheirHeads(string before, string first, string second, string expected)
    {
        Assert.That(Colors(before, first, second), Is.EqualTo(expected));
    }

    [TestCase(Heads, "0000ff: 2 half head")]
    [TestCase(@"\once " + Heads, "0000ff: 2 half head; ff0000: 1 head")]
    [TestCase(Heads + @"\once \mergeDifferentlyHeadedOff ", "ff0000: 1 head; 0000ff: 2 half head")]
    public void HowLongVoicesShareTheirHeads(string before, string expected)
    {
        string colors = Colors(before + Voices("f8 r r4", "f2") + " ", "f8 r r4", "f2");
        Assert.That(colors, Is.EqualTo(expected));
    }

    // The dot of an open head that is for both is over its line, and not under it as in a lower
    // voice; of two equal notes next to each other, the lower voice has its dot next to its head
    [TestCase(Heads + Dots + "<< { f8 r r4 r2 } \\\\ { f2. r4 } >>", "dot: 7")]
    [TestCase(Dots + "<< { f8 r r4 r2 } \\\\ { f4. r8 r2 } >>", "dot: 5")]
    [TestCase("<< { e4.. r16 r2 } \\\\ { e4. r8 r2 } >>", "dot: 7 7 5")]
    public void DotsOfSharedHeads(string notes, string expected)
    {
        Assert.That(
            Draw(new StepReader("dot"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
