using NUnit.Framework;

/// <summary>Beams that go by the beats that the music itself says</summary>
[TestFixture]
public class BeamTest : MusicTest
{
    [TestCase(
        "7/8", @"\set Timing.beatStructure = 3,2,2 d8 d d d d d d", "d8[ d8 d8] d8[ d8] d8[ d8]")]
    [TestCase("6/8", @"\set Timing.beatStructure = 2,2,2 d8 d d d d d", "d8[ d8] d8[ d8] d8[ d8]")]
    // They start again after the last one, and in each bar
    [TestCase(
        "7/8",
        @"\set Timing.beatStructure = 3,1 d8 d d d d d d d d d d d d d",
        "d8[ d8 d8] d8 d8[ d8 d8] d8[ d8 d8] d8 d8[ d8 d8]")]
    // Eighths still share a beam for half a bar in 4/4, and for a whole one in 3/4
    [TestCase("4/4", @"\set Timing.beatStructure = 1,1,1,1 d8 d d d d2", "d8[ d8 d8 d8] d2")]
    [TestCase("3/4", @"\set Timing.beatStructure = 1,2 d8 d d d d d", "d8[ d8 d8 d8 d8 d8]")]
    // The beats can be shorter than those of the time signature
    [TestCase(
        "2/2",
        @"\set Timing.beatBase = #1/8 \set Timing.beatStructure = 3,3,2 \repeat unfold 8 d8",
        "d8[ d8 d8] d8[ d8 d8] d8[ d8]")]
    [TestCase(
        "2/4",
        @"\set Timing.beatBase = #1/16 \set Timing.beatStructure = 3,5 \repeat unfold 8 d16",
        "d16[ d16 d16] d16[ d16 d16 d16 d16]")]
    [TestCase(
        "4/4",
        @"\set Timing.beatBase = #1/8 \set Timing.beatStructure = 3,3,2 \repeat unfold 8 d8",
        "d8[ d8 d8 d8] d8[ d8 d8 d8]")]
    // Without a beatStructure there are as many as usual, and they start again after the last one
    [TestCase(
        "3/4",
        @"\set Timing.beatBase = #1/8 d8 d d d d d",
        "d8[ d8 d8] d8[ d8 d8]")]
    [TestCase(
        "3/4",
        @"\set Timing.beatBase = #1/8 \repeat unfold 12 d16",
        "d16[ d16 d16 d16] d16[ d16] d16[ d16 d16 d16] d16[ d16]")]
    [TestCase(
        "6/8",
        @"\set Timing.beatBase = #1/16 \repeat unfold 12 d16",
        "d16[ d16 d16] d16[ d16 d16] d16[ d16 d16] d16[ d16 d16]")]
    [TestCase("6/8", @"\set Timing.beatBase = #1/2 d8 d d d d d", "d8[ d8 d8 d8 d8 d8]")]
    [TestCase(
        "5/8",
        @"\set Timing.beatBase = #1/16 \repeat unfold 10 d16",
        "d16[ d16 d16] d16[ d16] d16[ d16 d16] d16[ d16]")]
    [TestCase("7/8", @"\set Timing.beatBase = #1/2 d8 d d d d d d", "d8[ d8 d8 d8] d8[ d8 d8]")]
    [TestCase(
        "4/4", @"\set Timing.beatBase = #1/8 \repeat unfold 8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]")]
    // Until this says otherwise
    [TestCase("4/4", @"\set Timing.beamExceptions = #'() d8 d d d d2", "d8[ d8] d8[ d8] d2")]
    [TestCase(
        "4/4",
        @"\set Timing.beamExceptions = #'() \set Timing.beatStructure = 3,1 d8 d d d d d d d",
        "d8[ d8 d8 d8 d8 d8] d8[ d8]")]
    [TestCase(
        "2/2",
        @"\set Timing.beamExceptions = #'() \repeat unfold 16 { d32 } d2",
        "d32[ d32 d32 d32 d32 d32 d32 d32 d32 d32 d32 d32 d32 d32 d32 d32] d2")]
    // The next notes go by it when it comes inside a bar
    [TestCase(
        "7/8", @"d8 d d \set Timing.beatStructure = 2,2,3 d d d d", "d8 d8 d8[ d8] d8[ d8 d8]")]
    [TestCase(
        "4/4", @"\scaleDurations 2/3 { d8 d d d d d } d2", "d8[ d8 d8] d8[ d8 d8] d2")]
    public void BeamsGoByBeats(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", "d16[ d d d d d d d] d2", "2 2 2 2 2 2 2", Description = "not divided")]
    [TestCase("4/4", @"\set subdivideBeams = ##t d16[ d d d d d d d] d2", "2 1 2 1 2 1 2")]
    [TestCase("4/4", @"\set subdivideBeams = ##t \repeat unfold 8 { d32 } d2.", "3 2 3 1 3 2 3")]
    [TestCase(
        "4/4",
        @"\set subdivideBeams = ##t \set beatBase = #1/8 \repeat unfold 8 { d32 } d2.",
        "3 2 3 1 3 2 3")]
    [TestCase("6/8", @"\set subdivideBeams = ##t d16 d d d d d d4.", "2 1 2 1 2")]
    // A part that the bar has no more room for is none
    [TestCase(
        "5/16",
        @"\set subdivideBeams = ##t d16[ d d d d]",
        "2 1 2 2",
        Description = "no eighth starts at the last sixteenth")]
    // A tuplet has places of its own, and one of six notes is as two of three
    [TestCase("4/4", @"\set subdivideBeams = ##t \tuplet 3/2 { d16 d d } d8 d2.", "2 2 1")]
    [TestCase("4/4", @"\set subdivideBeams = ##t \tuplet 3/2 { d16 d d d d d } d2.", "2 1 2 1 2")]
    [TestCase("4/4", @"\set subdivideBeams = ##t \tuplet 6/4 { d16 d d d d d } d2.", "2 2 1 2 2")]
    [TestCase("4/4", @"\set subdivideBeams = ##t \tuplet 5/4 { d16 d d d d } d2.", "2 2 2 2")]
    [TestCase(
        "4/4",
        @"\set subdivideBeams = ##t \tuplet 3/2 { d8 \tuplet 3/2 { d16 d d } d8 } d2",
        "1 2 2 1",
        Description = "one inside another")]
    // It counts at the first note of a beam
    [TestCase("4/4", @"d16[ d \set subdivideBeams = ##t d d] d16 d d d d2", "2 2 2, 2 1 2")]
    [TestCase(
        "4/4", @"\set subdivideBeams = ##t d16[ d \set subdivideBeams = ##f d d] d2.", "2 1 2")]
    public void LongBeamsAreDivided(string meter, string notes, string expected)
    {
        Assert.That(BeamsBetween(meter, notes), Is.EqualTo(expected));
    }

    // At 60 quarters a minute
    [TestCase(
        @"\scaleDurations 2/3 { d4 e d }",
        "2 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.66667, 1.33333, 2")]
    // Each is twice as long as the one before
    [TestCase(
        @"\featherDurations 2/1 { d4 e d e }",
        "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52;"
            + " waits for 0.26667, 0.8, 1.86667, 4")]
    // Eleven sixteenths in one beat, where each note starts at a whole tick
    [TestCase(
        @"\tuplet 11/4 { d4 e d8. }",
        "1 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.36359, 0.72723, 1")]
    public void NotesLastLongerOrShorter(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }
}
