using NUnit.Framework;

/// <summary>How hard each note is struck</summary>
[TestFixture]
public class LoudnessTest : MusicTest
{
    // Each dynamic is for all the notes struck from there on: louder ones are struck harder
    [TestCase(@"d4 d\ppp d\pp d\p d\mp d\mf d\f d\ff d\fff d", "90 53 62 69 77 86 95 101 107 107")]
    [TestCase(@"<d f>4\f r d d\p", "95 95 95 69")]
    [TestCase(@"d4\ppppp d\pppp d\ffff d\fffff", "31 43 116 120")]
    public void EachDynamicIsForAllTheNotesStruckFromThereOn(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // A sudden one is for its own note: at least as loud as an f, and louder than what is before it
    [Test]
    public void SuddenDynamicIsForItsOwnNote()
    {
        Assert.That(
            Loudness(@"d4\ppp d\sf d d\mf d\sfz d d\f d\fz d d\fff d\rfz d"),
            Is.EqualTo("53 95 53 86 114 86 95 123 95 107 127 107"));
    }

    // After these it is soft
    [Test]
    public void AfterFpAndSfpItIsSoft()
    {
        Assert.That(Loudness(@"d4\f d\fp d d\ff d\sfp d"), Is.EqualTo("95 123 69 101 127 69"));
    }

    // It ends a hairpin, which goes as far as it would without it
    [TestCase(@"d4\p\< d\sfz d d\f", "69 123 95 95")]
    [TestCase(@"d4\p\< d\fp d", "69 127 69")]
    public void SuddenDynamicEndsAHairpin(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // The note that is held on stays as loud as it was struck
    [Test]
    public void NoteThatIsHeldOnStaysAsLoudAsItWasStruck()
    {
        Assert.That(Loudness(@"d4\f~ d\p d"), Is.EqualTo("95 69"));
    }

    // A hairpin leads evenly to the dynamic at its end
    [Test]
    public void HairpinLeadsEvenlyToTheDynamicAtItsEnd()
    {
        Assert.That(Loudness(@"d4\p\< d d d\f d"), Is.EqualTo("69 78 86 95 95"));
    }

    // A longer note gets more of it
    // A word in its place sounds the same
    [TestCase(@"d4\p\cresc d d d\f d", "69 78 86 95 95")]
    [TestCase(@"d4\f\decresc d d d\p", "95 86 78 69")]
    [TestCase(@"d4\f\dim d d d\p", "95 86 78 69")]
    [TestCase(@"d4\p\< d2 d8 d d4\ff", "69 77 93 97 101")]
    public void LongerNoteGetsMoreOfAHairpin(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Without a dynamic at its end, or when that one is the other way, it goes a fixed step
    [TestCase(@"d4\< d d d\! d", "90 99 109 118 118")]
    [TestCase(@"d4\f\< d d d\p", "95 104 114 69")]
    [TestCase(@"d4\p\> d d d\!", "69 60 50 41")]
    public void HairpinWithoutADynamicAtItsEndGoesAFixedStep(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // The dynamic counts too when it comes later, with a rest before it
    [Test]
    public void DynamicAfterARestEndsAHairpinToo()
    {
        Assert.That(Loudness(@"d4\p\< d d d\! r d\f"), Is.EqualTo("69 78 86 95 95"));
    }

    // Back to where it came from, or on to the next dynamic, past the louder one of the two
    [TestCase(@"d4\p\< d d\> d d\! d", "69 84 98 84 69 69")]
    [TestCase(@"d4\f\< d d\> d d\pp", "95 99 103 82 62")]
    public void HairpinsThatGoBothWays(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Two in a row that go the same way share it
    [Test]
    public void TwoHairpinsThatGoTheSameWayShareTheirChange()
    {
        Assert.That(Loudness(@"d4\p\< d d\< d d\f"), Is.EqualTo("69 76 82 88 95"));
    }

    // They are as loud as it is there, also at the very end
    [TestCase(@"\afterGrace d4\p e8 d4\f", "69 69 95")]
    [TestCase(@"\afterGrace d2\p\< e8 d4\f \afterGrace d2-> e8", "69 95 95 115 95")]
    public void AfterGraceNotesAreAsLoudAsTheMusicThere(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Grace notes are as loud as what is before them, without the accent of the note after them
    [Test]
    public void GraceNotesAreAsLoudAsWhatIsBeforeThem()
    {
        Assert.That(Loudness(@"d4\p \grace e8 d4\f \grace e8 d4->"), Is.EqualTo("69 69 95 95 115"));
    }

    [Test]
    public void NoLouderThanMIDICan()
    {
        Assert.That(Loudness(@"d4\fff\< d d d\!"), Is.EqualTo("107 114 120 127"));
    }

    // On a rest they are for what follows it, and a hairpin goes on until the rest it ends at
    [TestCase(@"d4\f r\p d", "95 69")]
    [TestCase(@"d4\< d r\! d", "90 104 118")]
    [TestCase(@"r4\p\< d d\f", "82 95")]
    public void DynamicsOnARestAreForWhatFollowsIt(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Accents are struck harder, and the short ones a little
    [TestCase("d4 d-. d-! d-- d-_ d-> d-^", "90 94 96 90 90 110 127")]
    [TestCase(@"d4\p-> d d\f->-. d\fff->", "89 69 119 127")]
    public void AccentsAreStruckHarder(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Only the first stroke of a tremolo has the accent, and a hairpin goes on over all of them
    [TestCase("d4:8-> d", "110 90 90")]
    [TestCase(@"d2:8\p\< d4\f", "69 76 82 88 95")]
    public void OnlyTheFirstStrokeOfATremoloHasTheAccent(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Each of two voices has its own loudness, also in the next two, and is as loud as the staff
    // before that; then the staff goes on as it was
    [Test]
    public void EachOfTwoVoicesHasItsOwnLoudness_Loudness()
    {
        Assert.That(Loudness(@"c4\mf << { d\p e } \\ { g\f a } >> b"), Is.EqualTo("86 69 69 86"));
    }

    [Test]
    public void EachOfTwoVoicesHasItsOwnLoudness_LoudnessOfSecondVoice()
    {
        Assert.That(
            LoudnessOfSecondVoice(@"c4\mf << { d\p e } \\ { g\f a } >> b"),
            Is.EqualTo("95 95"));
    }

    [TestCase(2, @"c4\mf << { d\p e } \\ { g\f a } \\ { b\ff c' } >> b", "101 101")]
    [TestCase(3, @"c4\mf << { d\p } \\ { g\f } \\ { b } \\ { e\pp } >> r2", "62")]
    public void EachOfTwoVoicesHasItsOwnLoudness_LoudnessOfVoice(
        int voice, string notes, string expected)
    {
        Assert.That(LoudnessOfVoice(voice, notes), Is.EqualTo(expected));
    }

    // Over a repeat sign the second voice plays like the same music on its own
    [TestCase(@"\repeat volta 2 { e2\p e\< } e2 e\f", "69 69 82 95")]
    [TestCase(@"\repeat volta 2 { e1\p~ } e", "69")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_LoudnessOfVoice(
        string notes, string expected)
    {
        Assert.That(LoudnessOfVoice(0, notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { \repeat volta 2 { c'1 } d' } \\ { e2\p e\< e2 e\f } >>", "69 69 82 95")]
    [TestCase(@"<< { \repeat volta 2 { c'1 } d' } \\ { e1\p~ e } >>", "69")]
    [TestCase(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86")]
    [TestCase(@"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>", "95 95 90")]
    [TestCase(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "95 86 78 69")]
    [TestCase(@"c4\p\< << { d e } \\ { g g\f } >> c\f", "78 95")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_LoudnessOfSecondVoice(
        string notes, string expected)
    {
        Assert.That(LoudnessOfSecondVoice(notes), Is.EqualTo(expected));
    }

    [TestCase(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86 69 86")]
    [TestCase(
        @"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>", "69 69 90 90")]
    [TestCase(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "69 78 86 95")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_Loudness(
        string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }
}
