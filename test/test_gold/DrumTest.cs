using NUnit.Framework;

/// <summary>Drums as they are played: on a MIDI channel of their own, where a number is a
/// drum</summary>
[TestFixture]
public class DrumTest : MusicTest
{
    // Their numbers in General MIDI, where some drums share one
    [TestCase("bda4 bd ss sna sn hc sne", "10: 35 36 37 38 38 39 40")]
    [TestCase("tomfl4 tomfh toml tomml tommh tomh", "10: 41 43 45 47 48 50")]
    [TestCase("hhc4 hh hhp hhs hho hhho", "10: 42 42 44 44 46 46")]
    [TestCase("cymca4 cymc cymcb cymra cymr cymrb", "10: 49 49 57 51 51 59")]
    [TestCase("cymch4 rb cyms cb vibs", "10: 52 53 55 56 58")]
    public void EveryDrumHasANumber(string drums, string expected)
    {
        Assert.That(PlayDrums(drums), Is.EqualTo(expected));
    }

    // A tie holds a drum on, and an ornament is only drawn, as a drum has no notes next to it
    [TestCase("<bd hh>4 q", "10: 36 42 36 42")]
    [TestCase("sn4~ sn sn", "10: 38 38")]
    [TestCase("<sn hh>4~ <sn hh bd>", "10: 38 42 36")]
    [TestCase(@"sn4\trill bd\mordent", "10: 38 36")]
    [TestCase(@"\acciaccatura sn8 sn4", "10: 38 38")]
    [TestCase("sn4:16", "10: 38 38 38 38")]
    public void DrumsArePlayedLikeNotes(string drums, string expected)
    {
        Assert.That(PlayDrums(drums), Is.EqualTo(expected));
    }

    // No note with a pitch goes to channel 10, where it would sound as a drum
    [Test]
    public void NotesArePlayedOnAllOtherChannels()
    {
        Assert.That(
            PlayedChannels("c4"),
            Is.EqualTo("1: 48, 2: 48, 3: 48, 4: 48, 5: 48, 6: 48, 7: 48, 8: 48, 9: 48, 11: 48,"
                + " 12: 48, 13: 48, 14: 48, 15: 48, 16: 48"));
    }

    private string PlayDrums(string drums)
    {
        return PlayedChannels(@"\drummode { " + drums + " }");
    }

    /// <summary>Each channel that notes are struck on, and their numbers</summary>
    private string PlayedChannels(string notes)
    {
        return Answer("channels(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ")");
    }
}
