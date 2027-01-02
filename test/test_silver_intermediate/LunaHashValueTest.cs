using NUnit.Framework;

/// <summary>Values with a #, such as \ottava #1 for \ottava 1, and the numbers of bars that a
/// \barNumberCheck expects</summary>
[TestFixture]
public class LunaHashValueTest : LunaTranslatorTest
{
    private const string Misplaced = " is not supported: in music a # is only for a value after a"
        + @" command that takes one, as in \tag #'part c4, \ottava #1 or \scaleDurations"
        + " #'(2 . 3) { c4 d }";

    private const string NoProgram = "a program after a # is not supported, except for the words of"
        + " a dynamic, as in c4#(make-dynamic-script \"ffz\"): write out the music that it makes, or"
        + " leave it out";

    [TestCase(@"\ottava #1 c'''4 \ottava #0 c''", @"\ottava 1 c'''4 \ottava 0 c''")]
    [TestCase(@"\ottava #-1 c4 \ottava #0 c'", @"\ottava -1 c4 \ottava 0 c'")]
    [TestCase(@"\repeat volta #2 { c'1 }", @"\repeat volta 2 { c'1 }")]
    [TestCase(@"\repeat unfold #3 { c'1 }", @"\repeat unfold 3 { c'1 }")]
    [TestCase(@"c'1 \mark #3 d'", @"c'1 \mark 3 d'")]
    [TestCase(@"\scaleDurations #'(2 . 3) { c'8 d' e' }", @"\scaleDurations 2/3 { c'8 d' e' }")]
    [TestCase(@"\scaleDurations #'( 3 . 2 ) { c'4 d' }", @"\scaleDurations 3/2 { c'4 d' }")]
    [TestCase(@"\tag #'part c'1", @"\tag ""part"" c'1")]
    [TestCase(
        @"\keepWithTag #'a { \tag #'a c'1 \tag #'b d' }",
        @"\keepWithTag ""a"" { \tag ""a"" c'1 \tag ""b"" d' }")]
    [TestCase(
        @"\removeWithTag #'(a b) { c'1 \tag #'(a c) d' \tag #'b e' \tag #'c f' }",
        @"\removeWithTag ""a"",""b"" { c'1 \tag ""a"",""c"" d' \tag ""b"" e' \tag ""c"" f' }")]
    // A right number of a bar leaves nothing behind
    [TestCase(@"c'1 \barNumberCheck #2 d'", "c'1 d'")]
    public void ValuesWithAHash(string longer, string shorter)
    {
        string[] both = TranslateTwo(
            @"\new Staff { " + longer + " }", @"\new Staff { " + shorter + " }");
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [Test]
    public void TagsOfVariables()
    {
        string rust = TranslateFile(
            @"both = { \tag #'high c''4 \tag #'low c4 }" + "\n"
                + @"top = \keepWithTag #'high \both" + "\n"
                + @"score s << \new Staff { \top } >>");
        Assert.That(rust, Does.Contain("Letter::C, Accidental::Natural, 5"));
        Assert.That(rust, Does.Not.Contain("Letter::C, Accidental::Natural, 3"));
    }

    // Each ? is the number of its bar: a pickup and a cadenza are not counted, but the bar of each
    // later \partial is
    [TestCase(@"\partial 4 c4 ? c1 ? c2 ? c", "1 2 2")]
    [TestCase(@"\partial 1 c1 ? c1 ?", "1 2")]
    [TestCase(@"c1 \partial 4 c4 ? c1 ?", "3 4")]
    [TestCase(@"c2 \partial 4 c4 ? c1 ?", "2 3")]
    [TestCase(@"c1 c4 \partial 2 c2 ? c1 ?", "3 4")]
    [TestCase(@"\partial 4 c4 \partial 2 c2 ? c1 ?", "2 3")]
    [TestCase(@"c1 \cadenzaOn c1 c1 c4 \cadenzaOff ? c1 ?", "2 3")]
    [TestCase(@"\cadenzaOn c1 \cadenzaOff ? c1 ?", "1 2")]
    [TestCase(@"c2 \cadenzaOn c1 \cadenzaOff ? c2 ? c1 ?", "1 2 3")]
    [TestCase(@"\time 3/4 c2. ? \time 4/4 c1 ? R1*3 ?", "2 3 6")]
    [TestCase(@"c1 \time 3/4 \partial 4 c4 ? c2. ?", "3 4")]
    [TestCase(@"c1 \grace d8 ? c1 ? \time 2/4 c2 ?", "2 3 4")]
    // Repeats with signs are counted as they are written, others as they are played
    [TestCase(
        @"\repeat volta 2 { c1 ? c } \alternative { { d1 } { e1 ? } } c1 ?", "2 5 6")]
    [TestCase(@"\repeat unfold 2 { c1 } ? c", "3")]
    [TestCase(@"\repeat volta 2 { \partial 4 c4 c1 c2. } ? c", "2")]
    public void NumbersOfBars(string music, string numbers)
    {
        string right = music;
        foreach (string number in numbers.Split(' '))
        {
            int place = right.IndexOf('?');
            right = right.Substring(0, place) + @"\barNumberCheck " + number
                + right.Substring(place + 1);
        }
        Assert.That(TranslateMusic(right), Does.Not.Contain("bar number"));
    }

    [TestCase(@"\barNumberCheck #2 c1", "1:27: bar number check failed: this is in bar 1, not 2")]
    [TestCase(
        @"c1 c \barNumberCheck 2 c", "1:32: bar number check failed: this is in bar 3, not 2")]
    [TestCase(
        @"\barNumberCheck c1",
        @"1:27: a \barNumberCheck needs the number of the bar that it is in, as in"
            + @" \barNumberCheck 20")]
    [TestCase(@"c4 #(define x 1) d", "1:14: " + NoProgram)]
    [TestCase(@"c4 ##(#t #t #t) d", "1:14: " + NoProgram)]
    [TestCase(@"c4 #'foo d", "1:14: this #'foo" + Misplaced)]
    [TestCase(@"c4 #5 d", "1:14: this #5" + Misplaced)]
    [TestCase(@"\ottava #'x c4", "1:19: this #'x" + Misplaced)]
    [TestCase(@"\tag #'(3  4) c4", "1:16: this #'(3 4)" + Misplaced)]
    [TestCase(
        @"c4\shape #'((0 . 0) (0 . 1)) Slur ( d)",
        @"1:13: a \shape needs four points and the name of a curve, as in"
            + @" \shape #'((0 . 0) (0 . 1) (0 . 1) (0 . 0)) Slur: how far to the right and up its"
            + " start, the two points that pull it away from the notes and its end move, in spaces"
            + " between staff lines")]
    [TestCase(
        @"\keepWithTag #'(a b) { \tag #'a c4 }",
        @"1:24: no music in this file has this tag: write \tag ""b"" in front of what it is for,"
            + @" as in \tag ""b"" c4")]
    public void MistakesAfterAHash(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
