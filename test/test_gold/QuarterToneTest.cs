using NUnit.Framework;

/// <summary>Notes between two keys of a piano sound on channels that are bent up</summary>
[TestFixture]
public class QuarterToneTest : MusicTest
{
    // A + is on a bent channel, where a note sounds a quarter tone higher than its number
    [TestCase("cih4 ceh", "on 48+, off 48+, on 47+, off 47+")]
    [TestCase("cisih4 ceseh", "on 49+, off 49+, on 46+, off 46+")]
    // The other notes of a chord are not bent
    [TestCase("<c eeh g>4", "on 48, on 51+, on 55, off 48, off 51+, off 55")]
    [TestCase("<c cih>4", "on 48, on 48+, off 48, off 48+")]
    // dih and eeseh sound the same, so they are one note
    [TestCase("<dih eeseh>4", "on 50+, off 50+")]
    [TestCase("cih4~ cih c", "on 48+, off 48+, on 48, off 48")]
    [TestCase(@"\grace cih8 d4", "on 48+, off 48+, on 50, off 50")]
    [TestCase("<c eeh-.>4", "on 48, on 51+, off 51+, off 48")]
    // A slide goes in semitones from its first note, and an ornament has notes of the key
    [TestCase(
        @"cih4\glissando eeh",
        "on 48+, off 48+, on 49+, off 49+, on 50+, off 50+, on 51+, off 51+")]
    [TestCase(@"cih4\glissando d", "on 48+, off 48+, on 49+, off 49+, on 50, off 50")]
    [TestCase(@"c4\glissando cih", "on 48, off 48, on 48+, off 48+")]
    [TestCase(@"dih4\mordent", "on 50+, off 50+, on 48, off 48, on 50+, off 50+")]
    [TestCase(@"d4\mordent cih", "on 50, off 50, on 48, off 48, on 50, off 50, on 48+, off 48+")]
    [TestCase(@"cih8 d\mordent", "on 48+, off 48+, on 50, off 50, on 48+, off 48+, on 50, off 50")]
    public void QuarterTonesAreOnBentChannels(string notes, string expected)
    {
        Assert.That(PlayQuarterTones(notes), Is.EqualTo("bend+ 80, " + expected + ", bend+ 64"));
    }

    // Without quarter tones nothing is bent
    [Test]
    public void OtherMusicIsAsItWas()
    {
        Assert.That(PlayQuarterTones("c4 d"), Is.EqualTo(
            "on 48, off 48, on 50, off 50"));
    }

    // Only the last channel is bent
    [TestCase("<c dih>4", "1: 48, 16: 50")]
    [TestCase(@"<< { c4 } \\ { dih4 } >>", "1: 48, 16: 50")]
    [TestCase("dih4", "16: 50")]
    public void RaisedNotesHaveAChannelOfTheirOwn(string notes, string expected)
    {
        Assert.That(PlayedChannels(notes), Is.EqualTo(expected));
    }

    [Test]
    public void EachStaffWithQuarterTonesHasABentChannel()
    {
        Assert.That(
            PlayedChannelsOfScore(
                @"\new Staff \with { midiInstrument = ""violin"" } { cih'4 d' }"
                    + @" \new Staff { e'4 f' } \new Staff { gih'4 a' }"),
            Is.EqualTo(
                "1: (instrument 40) 62, 2: 64 65, 3: 69, 15: (instrument 40) 60, 16: 67"));
    }

    [TestCase("c4 cis", "false")]
    [TestCase("c4 cih", "true")]
    [TestCase(@"c4 \grace dih8 c4", "true")]
    [TestCase(@"\afterGrace c4 { dih8 }", "true")]
    [TestCase(@"<< { c4 } \\ { dih4 } >>", "true")]
    [TestCase(@"\pitchedTrill c4\startTrillSpan deh c\stopTrillSpan", "true")]
    public void MusicKnowsItsQuarterTones(string notes, string expected)
    {
        Assert.That(
            Answer("diana_audio::channels(&score(" + LunaMusic.Meter("4/4") + ", &["
                + music.Part(notes) + "]))[0].has_raised()"),
            Is.EqualTo(expected));
    }

    private string PlayQuarterTones(string notes)
    {
        return Answer(
            "quarter_tones(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ")");
    }
}
