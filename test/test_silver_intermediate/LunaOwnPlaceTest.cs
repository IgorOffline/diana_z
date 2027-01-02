using NUnit.Framework;

namespace Diana.Test;

/// Numbers of tuplets, rests for whole bars, and marks that are not as usual, and a \bar after all
/// staves of a score
[TestFixture]
public class LunaOwnPlaceTest : LunaTranslatorTest
{
    private const string Triplet = @"\tuplet 3/2 { c8 d e } ";

    [TestCase(@"\override TupletNumber.text = """" " + Triplet, @"\omit TupletNumber " + Triplet)]
    [TestCase(@"\override TupletNumber.text = #""3"" " + Triplet, Triplet)]
    [TestCase(
        @"\override TupletNumber.text = """" \once \override TupletNumber.text = ""3"" c4 "
            + @"\revert TupletNumber.text " + Triplet,
        "c4 " + Triplet)]
    public void TextOfATuplet(string music, string same)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + music + " }", @"\new Staff { " + same + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(@"\override TupletNumber.text = ""5"" " + Triplet,
        "1:11: the text of a tuplet can only be its own number, which is 3 here, or \"\" for"
            + " none")]
    [TestCase(@"\override TupletNumber.text = ##f " + Triplet,
        @"1:11: the text of a tuplet is between quotes, as in \override TupletNumber.text = """""
            + " for no number")]
    [TestCase(@"\override MultiMeasureRest.staff-position = #UP R1",
        "1:11: the staff-position of an R counts lines and the spaces between them from the middle"
            + @" of the staff up, as in \override MultiMeasureRest.staff-position = #4, and at most"
            + " 99 of them")]
    [TestCase(@"c1 \override Score.RehearsalMark.direction = #LEFT \mark ""a"" c1",
        "1:14: a mark is over the staves with #UP, or under them with #DOWN, as in \\once"
            + @" \override Score.RehearsalMark.direction = #DOWN")]
    [TestCase(@"c1 \override Score.RehearsalMark.extra-spacing-width = #'(0 . 1) \mark ""a"" c1",
        "1:14: a rehearsal mark takes no room among the notes, as with #'(+inf.0 . -inf.0): other"
            + " widths are not supported")]
    public void ValueThatIsNotRight(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"\once \override MultiMeasureRest.staff-position = #-4 R1 R1",
        "with_rest_place(-4)")]
    [TestCase(
        @"c'1 \once \override Score.RehearsalMark.direction = #DOWN \mark ""a"" d'1"
            + @" \mark ""b"" d'1",
        "with_mark_under()")]
    [TestCase(@"c'1 \once \override Score.RehearsalMark.direction = #-1 \mark ""a""", ".under()")]
    // These two do nothing
    [TestCase(@"c'1 \override Score.RehearsalMark.break-align-symbol = #'time-signature"
            + @" \override Score.RehearsalMark.extra-spacing-width = #'(+inf.0 . -inf.0)"
            + @" \once \override Score.RehearsalMark.direction = #-1 \mark ""a""", ".under()")]
    public void OnlyTheFirstOne(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(
            TranslateTwo(staff, staff)[0].Split(expected).Length, Is.EqualTo(2));
    }

    [TestCase("|.")]
    [TestCase("||")]
    public void BarlineAfterTheStaves(string barline)
    {
        Assert.That(
            TranslateScore(@"\new Staff { c'1 } \bar """ + barline + @""""),
            Is.EqualTo(InC + "C4 Whole"));
    }

    [Test]
    public void RepeatSignAfterTheStaves()
    {
        Assert.That(
            TranslateScore(@"\new Staff { c'1 } \bar "":|."""),
            Does.EndWith("this barline is at the start of the music, as the staves before it are:"
                + " write it inside a staff, after the last note there"));
    }
}
