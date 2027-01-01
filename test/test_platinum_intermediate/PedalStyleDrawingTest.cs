using NUnit.Framework;

/// <summary>The right pedal of a piano as a bracket, or as a Ped. and a line</summary>
[TestFixture]
public class PedalStyleDrawingTest : DrawingTest
{
    const string Mixed = @"\set Staff.pedalSustainStyle = #'mixed ";
    const string Bracket = @"\set Staff.pedalSustainStyle = #'bracket ";

    [TestCase(Mixed + @"d'4\sustainOn d'\sustainOff d' r", "Ped note line hook note note")]
    [TestCase(Bracket + @"d'4\sustainOn d'\sustainOff d' r", "hook line note hook note note")]
    [TestCase(Mixed + @"d'4\sustainOn d' d'\sustainOff\sustainOn d'\sustainOff",
        "Ped note line note peak note line hook note")]
    [TestCase(Bracket + @"d'4\sustainOn d' d'\sustainOff\sustainOn d'\sustainOff",
        "hook line note note peak note line hook note")]
    [TestCase(Mixed + @"d'4 d' d'\sustainOn r",
        "note note Ped note line hook", Description = "without an end")]
    [TestCase(Mixed + @"d'4\sustainOn d'\sustainOff \unset Staff.pedalSustainStyle d'\sustainOn r",
        "Ped note line hook note Ped note")]
    public void LineForTheRightPedal(string notes, string expected)
    {
        Assert.That(Draw(new PedalReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(Mixed + @"c'1\sustainOn \break c'\sustainOff c'",
        "1 pedal, 2 pedal line, 1 octave hook")]
    [TestCase(Bracket + @"c'1\sustainOn \break c' \break c'\sustainOff",
        "0 pedal, 3 pedal line, 2 octave hook")]
    public void LineGoesOnInTheNextLine(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
