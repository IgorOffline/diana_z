using NUnit.Framework;

/// <summary>Two parts that share a staff, and stems wherever they can</summary>
[TestFixture]
public class PartCombineDrawingTest : DrawingTest
{
    string Read(IDrawingReader reader, string parts)
    {
        return Draw(reader, CMajor, "4/4", @"\clef treble " + parts);
    }

    // On one stem, which goes down for high notes, or each on its own
    [TestCase(
        @"\partCombine { c''4 r2. } { a'4 r2. }",
        "2 head, 1 half rest, 1 quarter rest, 1 stem")]
    [TestCase(
        @"\partCombine { e''4 r2. } { c'4 r2. }",
        "1 quarter stem up, 1 quarter stem down, 1 half rest, 1 quarter rest, 1 ledger line")]
    [TestCase(
        @"\partCombine { c''4 r2. } { c''4 r2. }",
        "1 quarter stem down, 1 half rest, 1 quarter rest")]
    // The rests of the second part are not drawn during a solo
    [TestCase(@"\partCombine { c''4 d'' e'' f'' } { R1 }", "4 quarter stem down")]
    // One note has a stem like that of the only voice, also while the next one is in two
    [TestCase(
        @"\partCombine { c''2 d'' } { r4 e' d'2 }",
        "2 half head, 1 half stem down, 1 quarter stem down, 1 stem")]
    // No beam goes from the notes of both to a solo
    [TestCase(
        @"\partCombine { c''8 d'' e'' f'' r2 } { a'8 b' r4 r2 }",
        "6 head, 1 half rest, 4 stem, 2 beam")]
    [TestCase(
        @"\partCombine { c''8 d'' e'' f'' r2 } { a'8 b' c'' d'' r2 }",
        "8 head, 1 half rest, 4 stem, 1 beam")]
    public void StemsAndRestsOfTwoParts(string parts, string expected)
    {
        Assert.That(Read(new LookReader(), parts), Is.EqualTo(expected));
    }

    // The rest of the lower part stays where it is, although the stem before it goes down
    [TestCase(@"\partCombine { e''2. r4 } { r4 a r r }", "quarter rest: 0 4 with lines at -4 -2")]
    public void HeightsOfTheirRests(string parts, string expected)
    {
        Assert.That(Read(new RestHeightReader("quarter rest"), parts), Is.EqualTo(expected));
    }

    // A solo has them under the staff like the only voice, and the upper part over it
    [TestCase(@"\partCombine { c''2\p c'' } { r4 e' c''2 }", "p under")]
    [TestCase(@"\partCombine { e''4\p( d'') r2 } { c'4 b r2 }", "p over")]
    [TestCase(@"\partCombine { e''4( d'') r2 } { c'4\p b r2 }", "p under")]
    public void SidesOfTheirDynamics(string parts, string expected)
    {
        Assert.That(Read(new DynamicSideReader(), parts), Is.EqualTo(expected));
    }
}
