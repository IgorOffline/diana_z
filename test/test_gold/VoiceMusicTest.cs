using NUnit.Framework;

/// <summary>Several voices on one staff, and what each musician plays of them</summary>
[TestFixture]
public class VoiceMusicTest : MusicTest
{
    // Two voices are cut at the same barlines, each into notes of its own; with ( ) is the second
    // one
    [TestCase(@"r2 << { c'1 } \\ { e4 f2. } >> r2", "r2 c'2~ with (e4 f4~ f2) c'2 r2")]
    [TestCase(@"r2 << { c'4 d' e'2 } \\ { e1 } >> r2", "r2 c'4 with (e2~ e2) d'4 e'2 r2")]
    [TestCase(
        @"r2 << { c'1 } \\ { e4 f2. } \\ { g2 a } \\ { b2. c'4 } >> r2",
        "r2 c'2~ with (e4 f4~ f2) with (g2 a2) with (b2~ b4 c'4) c'2 r2")]
    public void TwoVoicesAreCutAtTheSameBarlines(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // What only changes how the notes look is not heard
    [TestCase(@"\voiceTwo c4 \shiftOn d \dotsUp e4. \oneVoice f8", "c4 d4 e4. f8")]
    [TestCase(@"\hide Stem c4 \textLengthOn d e2", "c4 d4 e2")]
    public void SmallDirectionsAreNotHeard(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // Nor is what is sung to one syllable
    // A staff for a part of the music waits for it, also when what is before it is repeated
    [Test]
    public void StaffThatComesLater()
    {
        Assert.That(
            PlayedVoicesOfScore(
                @"\new Staff { \repeat volta 2 { c1 } << { d1 } \new Staff { e2 f } >> g1 }"),
            Is.EqualTo(new[] { "c1 c1 d1 g1 on 0", "r1 r1 e2 f2 on 1" }));
    }

    [Test]
    public void MelismaIsNotHeard()
    {
        Assert.That(
            Split("4/4", @"c4\melisma d\melismaEnd e2"), Is.EqualTo("c4 d4 e2"));
    }

    // Each of them has beams, but none goes from one voice to two, or back
    [Test]
    public void EachOfTwoVoicesHasBeams()
    {
        Assert.That(
            Beams("4/4", @"c8 << { d8 e f } \\ { d4. } >> g8 a b c"),
            Is.EqualTo("c8 d8[ with (d4.) e8 f8] g8[ a8 b8 c8]"));
    }

    // A \repeat percent plays all voices again, or only the one that it is in
    [TestCase(
        @"\repeat percent 2 { << { d2 } \\ { a,2 } >> }", "d2 with (a,2) d2 with (a,2)")]
    [TestCase(@"<< { \repeat percent 2 { d2 } } \\ { a,1 } >>", "d2 with (a,1) d2")]
    [TestCase(@"<< { d1 } \\ { \repeat percent 2 { a,2 } } >>", "d1 with (a,2 a,2)")]
    public void PercentRepeatPlaysItsVoicesAgain(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    [TestCase("c4 d2", "c4 d2")]
    [TestCase(
        @"c4\p << { d8 e } \\ { g4 } >> <a b>2\sustainOn",
        @"c4\p d8 with (g4) e8 <a b>2\sustainOn",
        @"r4\p g4 r2")]
    [TestCase(
        @"<< { c4 } \\ { e8 f } >> << { d4 } \\ { g } >> r2",
        "c4 with (e8 f8) d4 with (g4) r2",
        "e8 f8 g4 r2")]
    public void SecondVoiceRestsWhereThereIsOne(string notes, params string[] expected)
    {
        Assert.That(Voices(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<< { c4 } \\ { e8 f } \\ { g4 } \\ { a8 b } >> << { d4 } \\ { g } >> r2",
        "c4 with (e8 f8) with (g4) with (a8 b8) d4 with (g4) r2",
        "e8 f8 g4 r2",
        "g4 r4 r2",
        "a8 b8 r4 r2")]
    [TestCase(
        @"<< { c4 } \\ { e } >> << { d8 e } \\ { g4 } \\ { a } >> r2",
        "c4 with (e4) d8 with (g4) with (a4) e8 r2",
        "e4 g4 r2",
        "r4 a4 r2")]
    public void ThirdAndFourthVoiceRestWhileThereAreOnlyTwo(string notes, params string[] expected)
    {
        Assert.That(Voices(notes), Is.EqualTo(expected));
    }

    private const string Low = @" \new Staff = ""low"" { c1 }";

    // One that goes to another staff rests where it is not, so that the pedals of each staff hold
    // only the notes on it; a second voice starts on its own staff again
    [TestCase(
        @"\new Staff = ""high"" { c4\p \change Staff = ""low"" d e2\f }" + Low,
        @"c4\p r4 r2\f on 0",
        @"r4\p d4 e2\f on 1",
        "c1 on 1")]
    [TestCase(@"\new Staff { r4 \change Staff = ""low"" d2. }" + Low, "r4 d2. on 1", "c1 on 1")]
    [TestCase(
        @"\new Staff { << { c2 } \\ { e4 \change Staff = ""low"" f } >> << { d2 } \\ { g2 } >> }"
            + Low,
        "c2 with (e4 f4) d2 with (g2) on 0",
        "e4 r4 g2 on 0",
        "r4 f4 r2 on 1",
        "c1 on 1")]
    public void VoiceRestsWhileItIsOnAnotherStaff(string staves, params string[] expected)
    {
        Assert.That(VoicesOfScore(staves), Is.EqualTo(expected));
    }

    [Test]
    public void TrillThatEndsOnTheOtherStaffEndsOnItsOwnOneToo()
    {
        string[] expected =
        {
            @"c4\startTrillSpan r4\stopTrillSpan e2 on 0",
            @"r4 d4\stopTrillSpan r2 on 1",
            "c1 on 1",
        };
        Assert.That(
            VoicesOfScore(
                @"\new Staff = ""high"" { c4\startTrillSpan \change Staff = ""low"""
                    + @" d\stopTrillSpan \change Staff = ""high"" e2 }" + Low),
            Is.EqualTo(expected));
    }

    // Both press the pedals of their staff, also in the middle of a note of their own
    [TestCase(
        @"<< { d4\sustainOn e f\sustainOff e } \\ { c1 } >>",
        "4 seconds: pedal 127, on 48, pedal 0, off 48; waits for 2, 4")]
    [TestCase(
        @"<< { d4\sustainOn e\sustainOff } \\ { c c\sustainOn } >> r2",
        "4 seconds: pedal 127, on 48, off 48, pedal 0, pedal 127, on 48, off 48, pedal 0;"
            + " waits for 1, 2, 4")]
    [TestCase(
        @"<< { c4 } \\ { e } >> d\sustainOn e2\sustainOff",
        "4 seconds: on 52, off 52, pedal 127, pedal 0; waits for 1, 2, 4")]
    public void BothVoicesPressThePedalsOfTheirStaff_PlaySecondVoice(string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }

    [Test]
    public void BothVoicesPressThePedalsOfTheirStaff_Play()
    {
        Assert.That(
            Play(@"<< { d1 } \\ { c4 c\sostenutoOn c c\sostenutoOff } >>"),
            Is.EqualTo("4 seconds: on 50, sostenuto 127, sostenuto 0, off 50; waits for 1, 3, 4"));
    }

    [Test]
    public void PedalStaysUpBeforeAFirstGraceNote_Play()
    {
        Assert.That(
            Play(@"\grace d8 e4\sustainOn r2."),
            Is.EqualTo(
                "4 seconds: on 50, off 50, pedal 127, on 52, off 52, pedal 0; waits for 0.1125,"
                    + " 1, 4"));
    }

    [Test]
    public void PedalStaysUpBeforeAFirstGraceNote_PlayUntilStopped()
    {
        Assert.That(
            PlayUntilStopped(@"<< { d1 } \\ { c4 c\sustainOn c2 } >>"),
            Is.EqualTo("4 seconds: on 50, off 50; waits for 1"));
    }

    [Test]
    public void OneMusicianPlaysTheFirstVoice_Play()
    {
        Assert.That(
            Play(@"c4 << { d } \\ { e8 f } >> r2"),
            Is.EqualTo("4 seconds: on 48, off 48, on 50, off 50; waits for 1, 2, 4"));
    }

    [TestCase(
        @"c4 << { d } \\ { e8 f } >> r2",
        "4 seconds: on 52, off 52, on 53, off 53; waits for 1, 1.5, 2, 4")]
    [TestCase(
        @"\repeat volta 2 { << { c4 } \\ { e } >> } r2",
        "4 seconds: on 52, off 52, on 52, off 52; waits for 1, 2, 4")]
    [TestCase(@"<< { c1 } \\ { e2~ e } >>", "4 seconds: on 52, off 52; waits for 2, 4")]
    [TestCase(
        @"<< { c4 d } \\ { e4:8 f } >>",
        "2 seconds: on 52, off 52, on 52, off 52, on 53, off 53; waits for 0.5, 1, 2")]
    public void OneMusicianPlaysTheFirstVoice_PlaySecondVoice(string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }

    [Test]
    public void GraceNotesOfAVoiceTakeTheirTimeFromThatVoiceOnly_Play()
    {
        Assert.That(
            Play(@"<< { c4 d } \\ { e4 \grace g8 f4 } >>"),
            Is.EqualTo("2 seconds: on 48, off 48, on 50, off 50; waits for 1, 2"));
    }

    [TestCase(
        @"<< { c4 d } \\ { e4 \grace g8 f4 } >>",
        "2 seconds: on 52, off 52, on 55, off 55, on 53, off 53; waits for 0.8875, 1, 2")]
    [TestCase(
        @"<< { c4 d } \\ { \tuplet 3/2 { e4 f g } } >>",
        "2 seconds: on 52, off 52, on 53, off 53, on 55, off 55; waits for 0.66667, 1.33333, 2")]
    [TestCase(
        @"\tuplet 3/2 { d2 << { e2 d } \\ { c4 d e2 } >> }",
        "4 seconds: on 48, off 48, on 50, off 50, on 52, off 52; waits for 1.33333, 2, 2.66667,"
            + " 4")]
    public void GraceNotesOfAVoiceTakeTheirTimeFromThatVoiceOnly_PlaySecondVoice(
        string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }
}
