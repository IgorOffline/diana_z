using NUnit.Framework;

/// <summary>How hard each note is struck</summary>
[TestFixture]
public class LoudnessTest : MusicTest
{
    // Each dynamic is for all the notes struck from there on: louder ones are struck harder
    [TestCase(@"d4 d\ppp d\pp d\p d\mp d\mf d\f d\ff d\fff d", "90 53 62 69 77 86 95 101 107 107")]
    [TestCase(@"<d f>4\f r d d\p", "95 95 95 69")]
    [TestCase(@"d4\ppppp d\pppp d\ffff d\fffff", "31 43 116 120")]
    // On either side of the staff
    [TestCase(@"\dynamicUp d4\f d_\p d^\mf", "95 69 86")]
    public void EachDynamicIsForAllTheNotesStruckFromThereOn(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\omit DynamicText d4\f d\p d", "95 69 69")]
    [TestCase(@"\hide DynamicText \omit Hairpin d4\p\< d d d\f", "69 78 86 95")]
    public void DynamicsThatAreLeftOut(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Words that have a dynamic among them are as loud as that one, and others change nothing
    [TestCase(@"d4\f d? d", "#:normal-text #:italic \"sempre\" #:dynamic \"p\"", "95 69 69")]
    [TestCase(@"d4\p d? d", "#:normal-text \"dolce\"", "69 69 69")]
    [TestCase(@"d4\p\< d d d?", "#:normal-text #:italic \"più\" #:dynamic \"f\"", "69 78 86 95")]
    public void WordsInPlaceOfADynamic(string notes, string words, string expected)
    {
        string script = "#(make-dynamic-script (markup " + words + "))";
        Assert.That(Loudness(notes.Replace("?", script)), Is.EqualTo(expected));
    }

    // A sudden one is for its own note: at least as loud as an f, and louder than what is before it
    [Test]
    public void SuddenDynamicIsForItsOwnNote()
    {
        Assert.That(
            Loudness(@"d4\ppp d\sf d d\mf d\sfz d d\f d\fz d d\fff d\rfz d"),
            Is.EqualTo("53 95 53 86 114 86 95 123 95 107 127 107"));
    }

    [Test]
    public void AfterFpAndSfpItIsSoft()
    {
        Assert.That(Loudness(@"d4\f d\fp d d\ff d\sfp d"), Is.EqualTo("95 123 69 101 127 69"));
    }

    [TestCase(@"d4\f d\sp d d\spp d", "95 69 69 62 62", Description = "suddenly soft")]
    [TestCase(@"d4\p d\sff d", "69 98 69", Description = "one louder note")]
    [TestCase(@"d4\f\> d d\n d", "95 53 12 12", Description = "to nothing")]
    [TestCase(@"d4\n\< d d\f", "12 53 95", Description = "from nothing")]
    [TestCase(@"\crescTextCresc d4\p\< d d d\f d", "69 78 86 95 95", Description = "as a word")]
    [TestCase(@"\dimTextDecr d4\f\> d d d\p", "95 86 78 69", Description = "as decr.")]
    public void SoftOnesAndHairpinsAsWords(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    [TestCase(@"d4\p\< d\sfz d d\f", "69 123 95 95")]
    [TestCase(@"d4\p\< d\fp d", "69 127 69")]
    public void SuddenDynamicEndsAHairpin(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    [Test]
    public void NoteThatIsHeldOnStaysAsLoudAsItWasStruck()
    {
        Assert.That(Loudness(@"d4\f~ d\p d"), Is.EqualTo("95 69"));
    }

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

    [Test]
    public void TwoHairpinsThatGoTheSameWayShareTheirChange()
    {
        Assert.That(Loudness(@"d4\p\< d d\< d d\f"), Is.EqualTo("69 76 82 88 95"));
    }

    [TestCase(@"\afterGrace d4\p e8 d4\f", "69 69 95")]
    [TestCase(@"\afterGrace d2\p\< e8 d4\f \afterGrace d2-> e8", "69 95 95 115 95")]
    public void AfterGraceNotesAreAsLoudAsTheMusicThere(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // A dynamic at one of them is for it and what follows it, and ends a hairpin
    [TestCase(@"\grace e8\p d4 d", "69 69 69")]
    [TestCase(@"d4\f \grace { e16 f\p g } d4 d", "95 95 69 69 69 69")]
    [TestCase(@"d4\f \grace e8\p d4\f", "95 69 95")]
    [TestCase(@"d4\p\< d \grace e8\f d4 d", "69 82 95 95 95")]
    [TestCase(@"\afterGrace d4\p { e16 f\f } d4", "69 69 95 95")]
    // A sudden one is only for its own note
    [TestCase(@"d4\p \grace { e16\sfz f } d4", "69 98 69 69")]
    [TestCase(@"d4\f \grace e8\pp d4\sfz d", "95 62 95 62")]
    public void DynamicsOfGraceNotes(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // A hairpin that starts at one of them goes on evenly to the note where it ends
    [TestCase(@"\grace { e16\p\< f } d4\f d", "69 82 95 95")]
    [TestCase(@"d4\f \grace { e16\> f g\p } d4", "95 95 82 69 69")]
    [TestCase(@"d4\p \grace e8\< d4 d d\f", "69 69 69 82 95")]
    [TestCase(@"d4\p \afterGrace d4 { e16\< f } d4\f", "69 69 69 82 95")]
    [TestCase(@"d4\p\< \grace { e16 f\! } d4\f", "69 95 95 95")]
    // Without a dynamic it goes as far as at other notes
    [TestCase(@"d4\p \grace { e16\< f } d4\! d", "69 69 84 98 98")]
    [TestCase(@"d4\p \grace { e16\< f\> g\! } d4", "69 69 98 69 69")]
    [TestCase(@"d4\f \grace { e16\> f\! } d4\f", "95 95 66 95")]
    public void HairpinsOfGraceNotes(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // An accent of their own makes them louder too
    [TestCase(@"d4\p \grace e8-> d4", "69 89 69")]
    [TestCase(@"d4\fff \grace e8-^ d4", "107 127 107")]
    [TestCase(@"\afterGrace d4\p e8-> d4", "69 89 69")]
    public void AccentsOfGraceNotes(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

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

    [TestCase("d4 d-. d-! d-- d-_ d-> d-^", "90 94 96 90 90 110 127")]
    [TestCase(@"d4\p-> d d\f->-. d\fff->", "89 69 119 127")]
    public void AccentsAreStruckHarder(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // An accent inside a chord is only for its own note
    [TestCase("<d f-> >4 <d-. f>-> <d-> f>:8", "90 110 114 110 110 90 90 90")]
    [TestCase(@"\grace <d-> f>8 d4", "110 90 90")]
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

    // A note that sounds stays as loud as it was: only the next one is struck differently
    [TestCase(@"\after 8 \f d4\p d", "69 95")]
    [TestCase(@"\after 4 \! d2\p\< d", "69 98")]
    [TestCase(@"\after 4 \< d2\p d d\f", "69 78 95")]
    [TestCase(@"d1\p\< \after 2 \! d d", "69 88 98")]
    [TestCase(@"\after 8 \f \after 8 \> d4\p d d d\p", "69 90 80 69")]
    [TestCase(@"\after 8 \sfz d4\p d d", "69 69 69")]
    [TestCase(@"\after 8 \fp d4\f d", "95 69")]
    [TestCase(@"c4 \after 4 \f d2. d4\p", "90 90 69")]
    [TestCase(@"\repeat unfold 2 { \after 8 \f d4\p d }", "69 95 69 95")]
    [TestCase(@"\after 8 \f \afterGrace d4\p { e16 } d4", "69 95 95")]
    [TestCase(@"\tuplet 3/2 { \after 8 \f d4\p d8 }", "69 95")]
    public void DynamicWhileANoteGoesOnIsForTheNextOne(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { d2\f d } \\ { \after 4 \p g2 g } >>", "90 69")]
    [TestCase(@"c4\mf << { d2 d } \\ { \after 4 \< g2 g\f } >>", "86 95")]
    public void DynamicWhileANoteOfTheSecondVoiceGoesOn(string notes, string expected)
    {
        Assert.That(LoudnessOfSecondVoice(notes), Is.EqualTo(expected));
    }
}
