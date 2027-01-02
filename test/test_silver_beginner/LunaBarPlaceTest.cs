using NUnit.Framework;

/// <summary>\set Timing.measurePosition: how much of a bar is over already</summary>
[TestFixture]
public class LunaBarPlaceTest : LunaTranslatorTest
{
    private const string Place = @"\set Timing.measurePosition = ";

    // The rest of the bar is what a \partial says
    [TestCase(@"c'2 " + Place + @"\musicLength 2. d'4 | e'1 |", @"c'2 \partial 4 d'4 | e'1 |")]
    [TestCase(
        @"c'1 | " + Place + @"\musicLength 4 d'2. | " + Place + @"\musicLength 4*3 r4 | e'1 |",
        @"c'1 | \partial 2. d'2. | \partial 4 r4 | e'1 |")]
    // The bar may also be longer than others then
    [TestCase(
        @"c'2. " + Place + @"\musicLength 2 d'2 | e'1 |",
        @"c'2. \partial 2 d'2 | e'1 |")]
    // The older ways to write it
    [TestCase(
        @"c'1 | \set Score.measurePosition = #(ly:make-moment 3/4) d'4 | e'1 |",
        @"c'1 | \partial 4 d'4 | e'1 |")]
    [TestCase(
        @"c'1 | " + Place + "#(ly:make-moment 1 8) d'2.. | e'1 |",
        @"c'1 | \partial 2.. d'2.. | e'1 |")]
    // The time signature here counts, also one right after it
    [TestCase(
        @"\time 3/4 c'2. | " + Place + @"\musicLength 2 d'4 | e'2. |",
        @"\time 3/4 c'2. | \partial 4 d'4 | e'2. |")]
    [TestCase(
        @"c'1 | " + Place + @"\musicLength 2 \time 3/4 d'4 | e'2. |",
        @"c'1 | \partial 4 \time 3/4 d'4 | e'2. |")]
    // It is for all voices, whichever has it
    [TestCase(
        @"<< { c''1 " + Place + @"\musicLength 4 c''2. d''1 } \\ { c'1 c'2. d'1 } >>",
        @"<< { c''1 \partial 2. c''2. d''1 } \\ { c'1 c'2. d'1 } >>")]
    public void RestOfTheBar(string music, string partial)
    {
        string[] both =
            TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { " + partial + " }");
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain(".with_partial("));
    }

    [Test]
    public void OtherStaffMayHaveAPartial()
    {
        const string Other = @" \new Staff { c'1 \partial 2. d'2. e'1 }";
        string[] both = TranslateTwo(
            @"\new Staff { c'1 " + Place + @"\musicLength 4 d'2. e'1 }" + Other,
            @"\new Staff { c'1 \partial 2. d'2. e'1 }" + Other);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain(".with_partial("));
    }

    // No note is as long as five eighths
    [Test]
    public void RestThatIsNoNote()
    {
        string music = @"\time 3/4 c'2. | " + Place + @"\musicLength 8 d'2 e'8 | f'2. |";
        string answer = TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { c'4 }")[0];
        Assert.That(
            answer,
            Does.Contain(".with_partial(Length::new(Duration::Whole, 0).multiplied(5, 8))"));
    }

    [TestCase(
        Place + @"\musicLength 4 c'2. d'1",
        "a \\set Timing.measurePosition is not supported at the start of the music: write how long"
            + " the first bar is, as in \\partial 2.")]
    [TestCase(
        @"\time 3/4 c'2. " + Place + @"\musicLength 2. d'2.",
        "nothing of a 3/4 bar is left here: this must be shorter than the bar, as in \\set"
            + " Timing.measurePosition = \\musicLength 4")]
    [TestCase(
        "c'1 " + Place + "#(ly:make-moment 1/0) d'1",
        "there is no such place in a bar: write a fraction of a whole note, such as 3/4")]
    [TestCase(
        @"c'2 " + Place + @"\musicLength 2. d'2 | e'1",
        "bar check failed: this | comes 1/4 into a 4/4 bar")]
    public void Mistakes(string music, string expected)
    {
        string answer = TranslateTwo(@"\new Staff { " + music + " }", @"\new Staff { c'4 }")[0];
        Assert.That(answer, Does.EndWith(expected));
    }
}
