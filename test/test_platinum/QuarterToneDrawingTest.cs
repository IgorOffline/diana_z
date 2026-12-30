using NUnit.Framework;

/// <summary>Notes between two keys of a piano have accidentals of their own</summary>
[TestFixture]
public class QuarterToneDrawingTest : DrawingTest
{
    [TestCase("cih4 dih eih fih", "4 half sharp, 0 sharp, 0 natural")]
    [TestCase("ceh4 deseh eisih f", "1 half flat, 1 flat and a half, 1 sharp and a half")]
    // They hold to the barline, as the others do
    [TestCase("cih4 cih c c", "1 half sharp, 1 natural")]
    [TestCase("cih2 cih cih1", "2 half sharp")]
    [TestCase("cih1~ cih2 cih", "2 half sharp")]
    [TestCase("cih?4 cih!4", "2 half sharp, 1 left parenthesis")]
    // Less of the same needs a natural first, and more of it or the opposite does not
    [TestCase("cis4 cih", "1 sharp, 1 natural, 1 half sharp")]
    [TestCase("cisih4 cih", "1 sharp and a half, 1 natural, 1 half sharp")]
    [TestCase("cisih4 cis", "1 sharp and a half, 1 natural sharp, 0 natural, 0 sharp")]
    [TestCase("cisis4 cisih", "1 double sharp, 1 natural, 1 sharp and a half")]
    [TestCase("ces4 ceh", "1 flat, 1 natural, 1 half flat")]
    [TestCase("ceseh4 ces", "1 flat and a half, 1 natural flat, 0 natural, 0 flat")]
    [TestCase("cih4 cis cisih cisis", "0 natural, 1 half sharp, 1 sharp, 1 double sharp")]
    [TestCase("cis4 ceh cih ces", "0 natural, 1 half flat, 1 half sharp, 1 flat")]
    [TestCase(@"\accidentalStyle modern cis4 cih", "1 sharp, 1 half sharp, 0 natural")]
    [TestCase("<c cih>1", "1 half sharp, 2 whole head")]
    public void SignsOfQuarterTones(string notes, string expected)
    {
        Assert.That(Draw(new CountReader(expected), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The sharp of the key is there already, so half of it needs a natural
    [TestCase("fih4", "2 sharp, 1 natural, 1 half sharp")]
    [TestCase("fisih4", "2 sharp, 0 natural, 1 sharp and a half")]
    [TestCase(@"\accidentalStyle forget fih4 fih", "2 sharp, 2 natural, 2 half sharp")]
    public void SignsOfQuarterTonesInAKey(string notes, string expected)
    {
        Assert.That(Draw(new CountReader(expected), DMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("natural", "half sharp")]
    [TestCase("half sharp", "quarter stem down")]
    public void NaturalIsInFrontOfTheOtherSign(string left, string right)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name(left)
                .Other(right)
                .Build(), DMajor, "4/4", "fih4"), Is.EqualTo("farther left"));
    }

    [TestCase(@"\chords { cih1:m } \new Staff { c'1 }", "1 half sharp")]
    [TestCase(@"\chords { c1/eeh } \new Staff { c'1 }", "1 half flat")]
    public void ChordNamesWithQuarterTones(string staves, string expected)
    {
        Assert.That(DrawScore(new CountReader(expected), staves), Is.EqualTo(expected));
    }
}
