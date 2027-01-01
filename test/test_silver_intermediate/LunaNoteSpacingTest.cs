using NUnit.Framework;

/// <summary>How far apart the notes of a whole score are, by \override
/// Score.SpacingSpanner.spacing-increment and shortest-duration-space at its start</summary>
[TestFixture]
public class LunaNoteSpacingTest : LunaTranslatorTest
{
    const string Step = @"\override Score.SpacingSpanner.spacing-increment = ";
    const string Shortest = @"\override Score.SpacingSpanner.shortest-duration-space = ";

    const string WrongStep = "1:25: this is how much more room a note has for each time that it is"
        + " twice as long, in spaces between staff lines: usually 1.2, as in " + Step
        + "#1.5, and at most 100";

    const string WrongShortest = "1:25: this is how much room the shortest notes have, in steps of"
        + " the spacing-increment: usually 2, as in " + Shortest + "#3, and at most 100";

    const string SameEverywhere =
        "the spacing of a score is the same from its start to its end: write ";

    // In hundredths, as both are whole numbers in Rust
    [TestCase("", "NoteSpacing::USUAL")]
    [TestCase(Shortest + "#2 ", "NoteSpacing::USUAL")]
    [TestCase(Shortest + "#3.0 ", "NoteSpacing { shortest: 300, step: 120 }")]
    [TestCase(Step + "#1.55 ", "NoteSpacing { shortest: 200, step: 155 }")]
    [TestCase(Step + "#.5 " + Shortest + "#0 ", "NoteSpacing { shortest: 0, step: 50 }")]
    [TestCase(Step + "#5 " + Step + "#100 ", "NoteSpacing { shortest: 200, step: 10000 }")]
    [TestCase(@"\override Score.SpacingSpanner #'spacing-increment = #2 ",
        "NoteSpacing { shortest: 200, step: 200 }")]
    [TestCase(@"\partial 4 " + Step + "#2 ", "NoteSpacing { shortest: 200, step: 200 }")]
    public void SpacingOfAScore(string start, string expected)
    {
        string translated = TranslateFile(@"score s << \new Staff { " + start + "c'4 } >>");
        Assert.That(translated, Does.Contain("spacing: " + expected + ","));
    }

    // It can be in any staff or voice
    [TestCase(@"\new Staff { c'4 } \new Staff { " + Step + "#2 c'4 }")]
    [TestCase(@"\new Staff { << { " + Step + @"#2 e'4 } \\ { c'4 } >> }")]
    public void SpacingInAnyStaff(string staves)
    {
        Assert.That(
            TranslateFile("score s << " + staves + " >>"),
            Does.Contain("spacing: NoteSpacing { shortest: 200, step: 200 },"));
    }

    [TestCase(Step + "#-1 c'4", WrongStep)]
    [TestCase(Step + "#100.5 c'4", WrongStep)]
    [TestCase(Shortest + "##t c'4", WrongShortest)]
    [TestCase("c'4 " + Step + "#2 d'4", "1:29: " + SameEverywhere + "this before the first note")]
    [TestCase(@"\partial 4 c'4 " + Step + "#2 d'1",
        "1:40: " + SameEverywhere + "this before the first note")]
    [TestCase(@"\once " + Step + "#2 c'4",
        "1:25: " + SameEverywhere + @"only an \override, and that at the start")]
    [TestCase(@"\revert Score.SpacingSpanner.spacing-increment c'4",
        "1:25: " + SameEverywhere + @"only an \override, and that at the start")]
    [TestCase(@"\set skipBars = ##t R1",
        @"1:25: this is only supported for all staves together: write \set Score.skipBars = ##t or"
            + @" \compressEmptyMeasures")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }

    [Test]
    public void MusicAloneHasNoSpacing()
    {
        Assert.That(
            TranslateMusic(Step + "#2 c4"),
            Does.EndWith(": this is the spacing of a whole score: write it in a staff of a score"
                + " << >>, as music alone has none"));
    }
}
