using NUnit.Framework;

/// <summary>Settings for beams, and music that is longer or shorter than it is written</summary>
[TestFixture]
public class LunaBeamTest : LunaTranslatorTest
{
    // Notes longer than an eighth have no beams, and neither have rests
    [TestCase(
        @"\set Timing.beatStructure = 3,2,2 c8 r d4",
        "C3 Eighth beamed by 3, 2, 2, - Eighth, D3 Quarter")]
    [TestCase(
        @"\set Score.beatStructure = 3,1 c8 \set Score.beatStructure = 1,3 d",
        "C3 Eighth beamed by 3, 1, D3 Eighth beamed by 1, 3")]
    [TestCase(@"\set beamExceptions = #'() c8 d4", "C3 Eighth by the beat, D3 Quarter")]
    [TestCase(
        @"\set subdivideBeams = ##t c16 \set subdivideBeams = ##f d",
        "C3 Sixteenth divided, D3 Sixteenth")]
    [TestCase(
        @"\set Timing.beatStructure = 3,1 c8\noBeam d",
        "C3 Eighth no beam, D3 Eighth beamed by 3, 1")]
    // The beats may have a length of their own, whichever of the two comes first
    [TestCase(
        @"\set Timing.beatBase = #1/8 \set Timing.beatStructure = 3,1 c8 d4",
        "C3 Eighth beamed by 3, 1 of Eighth, D3 Quarter")]
    [TestCase(
        @"\set beatStructure = 3,1 \set Staff.beatBase = #1/16 c8",
        "C3 Eighth beamed by 3, 1 of Sixteenth")]
    [TestCase(
        @"\set Timing.beatBase = #1/8 \set Timing.beatStructure = 3,1 c8 r2.. \time 4/4 d8",
        "C3 Eighth beamed by 3, 1 of Eighth, - Half.., D3 Eighth in 4/4")]
    // A \time ends the beats for all staves, but no others
    [TestCase(
        @"\set Timing.beatStructure = 3,1 \set Timing.subdivideBeams = ##t c8 r2.. \time 4/4 d8",
        "C3 Eighth beamed by 3, 1 divided, - Half.., D3 Eighth divided in 4/4")]
    [TestCase(
        @"\set Staff.beatStructure = 3,1 c8 r2.. \time 4/4 d8",
        "C3 Eighth beamed by 3, 1, - Half.., D3 Eighth beamed by 3, 1 in 4/4")]
    // That of the voice counts before that of the staff, and that before the one for all staves
    [TestCase(
        @"\set beatStructure = 3,1 \set Staff.beatStructure = 2,2 c8",
        "C3 Eighth beamed by 3, 1")]
    [TestCase(
        @"\set Staff.subdivideBeams = ##f \set Score.subdivideBeams = ##t c8", "C3 Eighth")]
    // Small notes have one beam anyway, which can be divided
    [TestCase(
        @"\set Staff.beatStructure = 3,1 \set Staff.subdivideBeams = ##t \grace { c16 d } e4",
        "{C3 Sixteenth divided, D3 Sixteenth divided} E3 Quarter")]
    // The voices of a << >> go by that of the staff, not by that of the voice around them
    [TestCase(
        @"\set beamExceptions = #'() \set Staff.subdivideBeams = ##t << { c'8 } \\ { e8 } >> f8",
        "C4 Eighth divided with {E3 Eighth divided}, F3 Eighth by the beat divided")]
    public void BeamsAreSet(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // It holds in all staves from the same time on, also in those before it
    [Test]
    public void BeatsAreForAllStaves()
    {
        string rust = Answer(
            @"score s << \new Staff { c8 d } \new Staff { e8 \set Timing.beatStructure = 3,1 f }"
                + " >>");
        Assert.That(rust.Split(".beamed_by(&[3, 1])").Length - 1, Is.EqualTo(2));
    }

    // The \time of a later staff at the same time ends it, as does one after it in the same staff
    [TestCase(
        @"\new Staff { \time 7/8 \set Timing.beatStructure = 3,2,2 c8 }"
            + @" \new Staff { \time 7/8 c8 }")]
    [TestCase(@"\new Staff { \set Timing.beatStructure = 3,2,2 \time 7/8 c8 }")]
    public void TimeEndsBeats(string staves)
    {
        Assert.That(Answer("score s << " + staves + " >>"), Does.Not.Contain("beamed_by"));
    }

    private const string Beats = "write how many beats each beam goes over, two numbers or more, as"
        + @" in \set Timing.beatStructure = 3,2,2";

    private const string BeatLength =
        @"write how long the beats of the beatStructure are, as in \set Timing.beatBase = #1/8";

    private const string NoStructure = "a beatBase needs a beatStructure, which says how many of"
        + @" these beats each beam goes over, as in \set Timing.beatStructure = 3,3,2; a \time ends"
        + " the one for all staves";

    [TestCase(@"\set beatStructure = 4 c8", "1:32: " + Beats)]
    [TestCase(@"\set beatStructure 3,1 c8", "1:30: " + Beats)]
    [TestCase(@"\set beatStructure = 3,65 c8", "1:34: a beam goes over 1 to 64 beats, not 65")]
    [TestCase(@"\set beatStructure = 0,3 c8", "1:32: a beam goes over 1 to 64 beats, not 0")]
    [TestCase(@"\set beatBase = 1/8 c8", "1:27: " + BeatLength)]
    [TestCase(@"\set beatBase #1/8 c8", "1:25: " + BeatLength)]
    [TestCase(
        @"\set beatBase = #3/8 c8",
        "1:27: a beat is as long as a note without dots, such as #1/4, #1/8 or #1/16, not #3/8")]
    [TestCase(@"\set beatBase = #1/8 c8", "1:27: " + NoStructure)]
    [TestCase(
        @"\set beatBase = #1/8 \set Timing.beatStructure = 3,1 c1 \time 4/4 c8",
        "1:27: " + NoStructure)]
    [TestCase(
        @"\set beatLength = \musicLength 8 c8",
        @"1:11: this has another name now: write \set Timing.beatBase = #1/8, and a \set"
            + " Timing.beatStructure too")]
    [TestCase(
        @"\set subdivideBeams = 1 c8",
        @"1:33: write ##t or ##f after it, as in \set subdivideBeams = ##t")]
    [TestCase(
        @"\set beamExceptions = 3 c8",
        @"1:33: only \set Timing.beamExceptions = #'() is supported, which has all beams go by the"
            + " beat")]
    [TestCase(
        @"<< { \set subdivideBeams = ##t c'8 } \\ { e8 } >>",
        @"1:16: a \set for the beams of one of several voices is not supported yet: write it for"
            + @" all of them, as in \set Staff.subdivideBeams = ##t")]
    public void MistakesWithBeams(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Written the same, but with no sign of a tuplet; a length after it is plain again
    [TestCase(
        @"\scaleDurations 2/3 { c4 d8 r } e",
        "C3 Quarter*2/3, D3 Eighth*2/3, - Eighth*2/3, E3 Eighth")]
    [TestCase(@"\scaleDurations 2 { c4*2/3 }", "C3 Quarter*4/3")]
    [TestCase(@"\scaleDurations 2/3 \relative c' { c4 }", "C4 Quarter*2/3")]
    [TestCase(
        @"\scaleDurations 1/2 { \tuplet 3/2 { c8 d e } }",
        "C3 Eighth*1/2/3, D3 Eighth*1/2/3, E3 Eighth*1/2/3!")]
    [TestCase(
        @"\scaleDurations 1/2 { << { c'4 } \\ { e8 f } >> }",
        "C4 Quarter*1/2 with {E3 Eighth*1/2, F3 Eighth*1/2}")]
    // In ticks where each lasts a little more or less than the others
    [TestCase(
        @"\featherDurations 2/1 { c16[ d e f] }",
        "C3 Sixteenth (1344) [, D3 Sixteenth (2688), E3 Sixteenth (5376), F3 Sixteenth (10752) ]")]
    [TestCase(@"\featherDurations 1/1 { c8 d }", "C3 Eighth, D3 Eighth")]
    [TestCase(
        @"\scaleDurations 0/3 { c4 }", "1:27: this goes from 1/999 to 999, not 0/3")]
    [TestCase(
        @"\scaleDurations { c4 }",
        @"1:27: a \scaleDurations needs a number or a fraction before its notes, as in"
            + @" \scaleDurations 2/3 { c4 d }")]
    [TestCase(
        @"\scaleDurations 2/11 { c4 }",
        "1:27: 2/11 of all these notes does not come out even: write more or fewer of them")]
    [TestCase(
        @"\scaleDurations 2/3 { R1 }",
        @"1:33: a \scaleDurations cannot have an R, which rests for whole bars: use r")]
    [TestCase(
        @"\scaleDurations 2/3 { \grace c8 d4 }",
        @"1:11: grace notes in a \scaleDurations are not supported yet")]
    [TestCase(
        @"\scaleDurations 2/3 { \partial 4 d4 }",
        @"1:33: a \partial goes before the \scaleDurations")]
    [TestCase(
        @"\featherDurations 2/1 { \tuplet 3/2 { c8 d e } }",
        @"1:11: a \featherDurations can have only plain notes and rests: c16[ d e f], for example")]
    [TestCase(
        @"\featherDurations 99/1 { c16 d e f }",
        "1:29: with this some of the notes are too short: use a number nearer to 1")]
    public void MusicIsLongerOrShorterThanWritten(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
