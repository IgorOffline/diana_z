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
    [TestCase("ssh4 ssl tamb hc", "10: 37 37 54 39")]
    [TestCase("bohm4 boh boho bolm bol bolo", "10: 60 60 60 61 61 61")]
    [TestCase("cghm4 cglm cgh cgho cgl cglo", "10: 62 62 63 63 64 64")]
    [TestCase("timh4 timl agh agl cab mar", "10: 65 66 67 68 69 70")]
    [TestCase("whs4 whl guis guil gui cl", "10: 71 72 73 74 74 75")]
    [TestCase("wbh4 wbl cuim cuio trim tri trio", "10: 76 77 78 79 80 81 81")]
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

    private string PlayDrums(string drums)
    {
        return PlayedChannels(@"\drummode { " + drums + " }");
    }
}
