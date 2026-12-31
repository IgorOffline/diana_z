using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Each staff has a MIDI channel of its own, with the sound of its instrument</summary>
[TestFixture]
public class InstrumentTest : MusicTest
{
    // The first staff is on the first channel, and so on; the lines of chord names come last
    [TestCase(@"\new Staff { c'4 }", "1: 60")]
    [TestCase(
        @"\new Staff \with { midiInstrument = ""violin"" } { c'4 }"
            + @" \new Staff \with { midiInstrument = ""cello"" } { e4 } \new Staff { g4 }",
        "1: (instrument 40) 60, 2: (instrument 42) 52, 3: 55")]
    [TestCase(
        @"\chords { c1 } \new Staff \with { midiInstrument = ""violin"" } { c'1 }"
            + @" \new Staff { d'1 }",
        "1: (instrument 40) 60, 2: 62, 3: 60 64 67")]
    // Grids that show where the fingers go are only to be seen
    [TestCase(
        @"\new FretBoards { <c e g>1 } \chords { c1 } \new Staff { d'1 }", "1: 62, 2: 60 64 67")]
    // Dynamics on a line of their own have no channel, and are not heard
    [TestCase(
        @"\new Staff { c'1 } \new Dynamics { s1\p } \new Staff { d'1 }", "1: 60, 2: 62")]
    // Drums have channel 10
    [TestCase(@"\new DrumStaff \drummode { bd4 } \new Staff { c'4 }", "1: 60, 10: 36")]
    [TestCase(
        @"\new RhythmicStaff \with { midiInstrument = ""woodblock"" } { c'4 }",
        "1: (instrument 115) 60")]
    // A staff for strings sounds as it is written; a held note is struck once there too
    [TestCase(@"\new TabStaff { c4~ c <e g>2 }", "1: 48 52 55")]
    [TestCase(
        @"\new TabStaff \with { stringTunings = #bass-tuning midiInstrument = ""violin"" } { e,,1"
            + " }",
        "1: (instrument 40) 28")]
    [TestCase(@"\new TabStaff { \tabFullNotation c4~ c r <e g> }", "1: 48 52 55")]
    // Notes that go to another staff sound like that one
    [TestCase(
        @"\new Staff = ""a"" \with { midiInstrument = ""violin"" } { c'2 }"
            + @" \new Staff { d'4 \change Staff = ""a"" e' }",
        "1: (instrument 40) 60 (instrument 40) 64, 2: 62")]
    public void EachStaffHasAChannel(string staves, string expected)
    {
        Assert.That(PlayedChannelsOfScore(staves), Is.EqualTo(expected));
    }

    // Channel 10 is left out, and after 16 it starts over
    [Test]
    public void ManyStavesShareChannels()
    {
        string staves = "";
        for (int i = 0; i < 17; i++) staves += @"\new Staff { c'4 } ";
        List<string> channels = new List<string>();
        for (int i = 1; i <= 16; i++)
        {
            if (i != 10) channels.Add(i + (i <= 2 ? ": 60 60" : ": 60"));
        }
        Assert.That(
            PlayedChannelsOfScore(staves), Is.EqualTo(string.Join(", ", channels)));
    }

    // With too many staves, bent channels are shared only with each other
    [Test]
    public void ManyStavesWithQuarterTonesShareBentChannels()
    {
        string staves = "";
        for (int i = 0; i < 10; i++) staves += @"\new Staff { c'4 dih' } ";
        Assert.That(
            PlayedChannelsOfScore(staves),
            Is.EqualTo("1: 60 60, 2: 60 60, 3: 60, 4: 60, 5: 60, 6: 60, 7: 60, 8: 60,"
                + " 9: 62 62, 11: 62 62, 12: 62 62, 13: 62, 14: 62, 15: 62, 16: 62"));
    }

    [TestCase(
        @"c4 \set Staff.midiInstrument = ""flute"" d e",
        "3 seconds: on 48, off 48, instrument 73, on 50, off 50, on 52, off 52;"
            + " waits for 1, 2, 3")]
    [TestCase(
        @"\set Staff.midiInstrument = ""flute"" d4",
        "1 seconds: instrument 73, on 50, off 50; waits for 1")]
    // The same one again changes nothing
    [TestCase(
        @"\repeat unfold 2 { c4 \set Staff.midiInstrument = ""flute"" d }",
        "4 seconds: on 48, off 48, instrument 73, on 50, off 50, on 48, off 48, on 50, off 50;"
            + " waits for 1, 2, 3, 4")]
    // Also for the grace notes right before the note, not for those at the end of the one before
    [TestCase(
        @"c4 \set Staff.midiInstrument = ""flute"" \grace e16 d4",
        "2 seconds: on 48, off 48, instrument 73, on 52, off 52, on 50, off 50;"
            + " waits for 0.94375, 1, 2")]
    [TestCase(
        @"\afterGrace c4 { f16 } \set Staff.midiInstrument = ""flute"" \grace e16 d4",
        "2 seconds: on 48, off 48, on 53, off 53, instrument 73, on 52, off 52, on 50, off 50;"
            + " waits for 0.8875, 0.94375, 1, 2")]
    [TestCase(
        @"\set Staff.midiInstrument = ""flute"" \grace e16 d4",
        "1 seconds: instrument 73, on 52, off 52, on 50, off 50; waits for 0.05625, 1")]
    // A tied note goes on
    [TestCase(
        @"c4~ \set Staff.midiInstrument = ""flute"" c",
        "2 seconds: on 48, instrument 73, off 48; waits for 1, 2")]
    public void InstrumentChangesInTheMusic(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // It is for all voices of the staff, whichever one has it
    [Test]
    public void InstrumentIsForAllVoices()
    {
        Assert.That(
            Play(@"<< { c'4 d' } \\ { e4 \set Staff.midiInstrument = ""flute"" f } >>"),
            Is.EqualTo(
                "2 seconds: on 60, off 60, instrument 73, on 62, off 62; waits for 1, 2"));
    }

    // Some instruments are softer or louder than others at the same dynamic
    [TestCase("acoustic grand", "90 69 101 121")]
    [TestCase("church organ", "90 69 101 121")]
    [TestCase("violin", "97 81 106 126")]
    [TestCase("oboe", "63 48 71 91")]
    [TestCase("contrabass", "79 67 86 106")]
    public void InstrumentsHaveALoudness(string instrument, string expected)
    {
        string set = @"\set Staff.midiInstrument = """ + instrument + @""" ";
        Assert.That(Loudness(set + @"c4 c\p c\ff c->"), Is.EqualTo(expected));
    }

    // A written c' is 60, and sounds like the note after the \transposition
    [TestCase(@"\transposition bes c'4 \transposition c' c'", "1: 58 60")]
    [TestCase(@"\transposition es' c'4 <c' e'>", "1: 63 63 67")]
    [TestCase(@"\transpose c d { \transposition bes c'4 }", "1: 60")]
    // Small notes too, and notes tied to others stay as they are
    [TestCase(@"c'4 \transposition bes \grace d'8 c'4", "1: 60 60 58")]
    [TestCase(@"c'4~ \transposition bes c' c'", "1: 60 58")]
    // It is for all voices
    [TestCase(@"<< { c''4 d'' } \\ { e'4 \transposition bes f' } >>", "1: 72 72 64 63")]
    // A quarter tone needs the bent channel
    [TestCase(@"\transposition beh c'4", "16: 58")]
    public void TransposingInstruments(string music, string expected)
    {
        Assert.That(
            PlayedChannelsOfScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }
}
