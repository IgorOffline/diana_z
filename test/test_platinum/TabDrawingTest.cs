using NUnit.Framework;

/// <summary>Staves with the numbers of frets on lines for strings</summary>
[TestFixture]
public class TabDrawingTest : DrawingTest
{
    private string Frets(string notes)
    {
        return DrawScore(new TabReader(6), @"\new TabStaff { " + notes + " }");
    }

    private string CountInTab(string things, string notes)
    {
        return DrawScore(new CountReader(things), @"\new TabStaff { " + notes + " }");
    }

    [TestCase("c4 e g c'", "5/3 4/2 3/0 2/1")]
    [TestCase("<c e g c' e'>1", "1/0+2/1+3/0+4/2+5/3")]
    [TestCase("e''2 d'''", "1/12 1/22")]
    [TestCase(@"\grace d8 c4 e2.", "'4/0' 5/3 4/2")]
    [TestCase(@"<< { c'4 d' } \\ { c2 } >> e2", "2/1+5/3 2/3 4/2")]
    [TestCase(@"\tiny c4 \normalsize e2.", "'5/3' 4/2")]
    public void NumbersAreOnTheirStrings(string notes, string expected)
    {
        Assert.That(Frets(notes), Is.EqualTo(expected));
    }

    [Test]
    public void BassHasFourStrings()
    {
        Assert.That(
            DrawScore(
                new TabReader(4),
                @"\new TabStaff \with { stringTunings = #bass-tuning } { e,,4 a,, d, a, }"),
            Is.EqualTo("4/0 3/0 2/0 1/2"));
    }

    // A held note has no number, unless a line starts with it or something starts at it
    [TestCase("c1~ c", "5/3", 0)]
    [TestCase(@"c1~ \break c", "5/3, 5/3", 1)]
    [TestCase("c2~ c4( d)", "5/3 5/3 4/0", 1)]
    [TestCase(@"c2~ c4\glissando d", "5/3 5/3 4/0", 1)]
    [TestCase("<c e>2~ <c g>", "4/2+5/3 3/0", 0)]
    [TestCase("<c e>2~ <c e>4( <d f>)", "4/2+5/3 4/2+5/3 4/3+5/5", 2)]
    public void HeldNotes(string notes, string expected, int inParentheses)
    {
        string pairs = inParentheses + " left parenthesis, " + inParentheses
            + " right parenthesis";
        Assert.That(Frets(notes), Is.EqualTo(expected));
        Assert.That(CountInTab(pairs, notes), Is.EqualTo(pairs));
    }

    // Nothing says how long the notes are, nor how loud
    [TestCase("c4 d8 e r4. g8", "quarter stem down, quarter stem up, eighth stem up, quarter rest")]
    [TestCase(@"\key d \major \time 3/4 cis2.", "sharp, digit 3, common time")]
    [TestCase(@"c4-. d-> e\f g\trill", "staccato above, staccato below, f, trill")]
    public void WhatIsLeftOut(string notes, string things)
    {
        string expected = "0 " + things.Replace(", ", ", 0 ");
        Assert.That(CountInTab(expected, notes), Is.EqualTo(expected));
    }

    [TestCase("c4( d) e2", "1 slur, 0 slide")]
    [TestCase(@"c4\glissando d e2", "0 slur, 1 slide")]
    [TestCase(@"\repeat percent 2 { c4 d e f }", "1 percent, 0 slash")]
    [TestCase(@"\repeat percent 4 { c4 }", "0 percent, 3 slash")]
    // Two brackets of two lines each
    [TestCase(@"e'1\harmonic", "0 slur, 4 slide")]
    public void WhatIsStillThere(string notes, string expected)
    {
        Assert.That(CountInTab(expected, notes), Is.EqualTo(expected));
    }

    // The same frets, with all that says how long they are, but still without pitches and fingers
    [TestCase("c4. d8 r4 r8 e", "1 dot, 1 quarter rest, 1 eighth rest")]
    [TestCase(@"\time 3/4 c4 d e", "1 digit 3, 1 digit 4, 0 beam")]
    [TestCase("c8 d e f c4 r", "1 beam, 1 common time")]
    [TestCase("c4~ c c2", "1 tie, 0 left parenthesis")]
    [TestCase("c4~ c( d) r", "1 tie, 1 slur, 0 left parenthesis")]
    // Two notes on one string are not tied, though they are at the same height
    [TestCase("<c e>4~ <c f> c2", "1 tie")]
    [TestCase(@"\key d \major cis4-1 d-> e\f g\3", "0 sharp, 0 finger 1, 1 f")]
    [TestCase(@"\repeat percent 2 { c4 d e f }", "1 percent")]
    public void FullNotation(string notes, string expected)
    {
        Assert.That(CountInTab(expected, @"\tabFullNotation " + notes), Is.EqualTo(expected));
    }

    [TestCase("c4 d8 e2~ e8", "5/3 4/0 4/2 4/2 4/2")]
    [TestCase("c1~ c", "5/3 5/3")]
    [TestCase(@"\grace d8 c2 <c e g>", "'4/0' 5/3 3/0+4/2+5/3")]
    public void FullNotationHasAllNumbers(string notes, string expected)
    {
        Assert.That(Frets(@"\tabFullNotation " + notes), Is.EqualTo(expected));
    }

    // Stems start outside of the numbers, in the middle of them, and a half note has two
    [TestCase("c4", 1)]
    [TestCase("e'4", 1)]
    [TestCase("c2", 2)]
    [TestCase("<c e g>2", 2)]
    [TestCase("c1", 0)]
    public void StemsStayAwayFromNumbers(string notes, int expected)
    {
        Assert.That(
            DrawScore(new TabStemReader(), @"\new TabStaff { \tabFullNotation " + notes + " }"),
            Is.EqualTo(expected + " stems, 0 through numbers"));
    }
}
