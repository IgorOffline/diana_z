using NUnit.Framework;

/// <summary>Music that is only for some players: \tag, \keepWithTag and \removeWithTag</summary>
[TestFixture]
public class LunaTagTest : LunaTranslatorTest
{
    // Music without a tag stays, and without a \keepWithTag or \removeWithTag all of it does
    [TestCase(@"c4 \tag ""a"" d \tag ""b"" { e f }", "C3 D3 E3 F3")]
    [TestCase(@"\keepWithTag ""a"" { c4 \tag ""a"" d \tag ""b"" { e f } g }", "C3 D3 G3")]
    [TestCase(@"\removeWithTag ""a"" { c4 \tag ""a"" d \tag ""b"" { e f } g }", "C3 E3 F3 G3")]
    // Several tags at one note, and several to look for
    [TestCase(@"\keepWithTag ""a"" { \tag ""a"",""b"" c4 \tag ""a"" \tag ""b"" d }", "C3 D3")]
    [TestCase(@"\removeWithTag ""a"" { \tag ""a"",""b"" c4 \tag ""b"" \tag ""a"" d e }", "E3")]
    [TestCase(@"\keepWithTag ""a"",""b"" { \tag ""a"" c4 \tag ""b"" d \tag ""c"" e }", "C3 D3")]
    // In braces, each tag counts for itself
    [TestCase(@"\keepWithTag ""a"" { \tag ""a"" { c4 \tag ""b"" d } e }", "C3 E3")]
    [TestCase(@"\keepWithTag ""a"" \removeWithTag ""b"" { \tag ""a"" c4 \tag ""b"" d e }", "C3 E3")]
    [TestCase(@"\tuplet 3/2 { c8 d \keepWithTag ""a"" { \tag ""a"" e \tag ""b"" f } }", "C3 D3 E3")]
    // The octave goes on past what is left out, unless it is left out before the \relative
    [TestCase(@"\keepWithTag ""a"" \relative { c'4 \tag ""b"" g' d \tag ""a"" d }", "C4 D4 D4")]
    [TestCase(@"\keepWithTag ""a"" \relative { c'4 \tag ""b"" g'' d' }", "C4 D6")]
    [TestCase(@"\relative { \keepWithTag ""a"" { c'4 \tag ""b"" g'' d' } }", "C4 D5")]
    [TestCase(@"\relative { c'4 \octaveCheck c' g \octaveCheck g d' }", "C4 G3 D4")]
    // The octave that a note must have, after its name; in both ways to write octaves
    [TestCase(@"\relative { c'='4 g,=,! <c''='' e= ''> }", "C4 G2 <C5 E5>")]
    [TestCase(@"c=4 cis''=''!4", "C3 C#5")]
    public void TagsLeaveMusicOut(string music, string expected)
    {
        Assert.That(Pitches(@"\tag ""a"",""b"",""c"" { } " + music), Is.EqualTo(expected));
    }

    // A length alone repeats that of the last note, also of one that is left out
    [Test]
    public void TheLengthGoesOnPastWhatIsLeftOut()
    {
        Assert.That(
            TranslateMusic(@"\keepWithTag ""a"" { \tag ""a"" c4 \tag ""b"" d8 e }"),
            Is.EqualTo("C3 Quarter, E3 Eighth"));
    }

    [Test]
    public void TagsInMusicThatIsUsedByItsName()
    {
        Assert.That(
            TranslateLastBlock(
                @"music both { \tag ""high"" c''4 \tag ""low"" c4 }"
                    + @" score s << \new Staff { \keepWithTag ""high"" \both }"
                    + @" \new Staff { \removeWithTag ""high"" \both } >>"),
            Is.EqualTo(InC + "C5 Quarter\n" + InC + "C3 Quarter"));
    }

    // An \alternative goes with a \repeat that has a \tag
    [Test]
    public void EndingsGoWithTheirRepeat()
    {
        Assert.That(
            Pitches(
                @"\keepWithTag ""a"" {"
                    + @" \tag ""b"" \repeat unfold 2 { c1 } \alternative { { d } { e } }"
                    + @" \tag ""a"" \repeat unfold 2 { f1 } \alternative { { g } { a } } }"),
            Is.EqualTo("F3 G3 F3 A3"));
    }

    [TestCase(
        @"\tag a c4",
        @"1:16: a \tag needs the name of its tag in quotes, as in \tag ""part"" c4")]
    [TestCase(
        @"\keepWithTag { c4 }",
        @"1:24: a \keepWithTag needs the name of its tag in quotes, as in"
            + @" \keepWithTag ""part"" { c4 }")]
    [TestCase(
        @"\keepWithTag ""a"" { c4 }",
        @"1:24: no music in this file has this tag: write \tag ""a"" in front of what it is for, as"
            + @" in \tag ""a"" c4")]
    [TestCase(
        @"c4 \tag ""a"" \p",
        @"1:14: a \tag is for whole notes, chords, rests and { }, not for a sign: write the note"
            + @" twice, as in \tag ""part"" c4\p \tag ""score"" c4")]
    [TestCase(@"\octaveCheck c", @"1:11: an \octaveCheck is only for a \relative, where the octave"
        + " of a note depends on the one before it")]
    [TestCase(
        @"\relative { c'4 g' c \octaveCheck c' c }",
        @"1:32: the notes before this \octaveCheck c' have gone to another octave: they are 1"
            + " octave higher than it says")]
    [TestCase(
        @"\relative { c'4 \octaveCheck c''' c }",
        @"1:27: the notes before this \octaveCheck c''' have gone to another octave: they are 2"
            + " octaves lower than it says")]
    [TestCase(@"\relative { c'4 g=' }", "1:28: this g is 1 octave lower than the =' after it says")]
    [TestCase(@"c''=4", "1:14: this c is 2 octaves higher than the = after it says")]
    public void TagsAndChecksThatCannotBe(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private string Pitches(string music)
    {
        return LunaTurnTest.PitchesOf(TranslateMusic(music));
    }
}
