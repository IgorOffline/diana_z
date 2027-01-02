using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>A \tweak in front of one sign, and where the letters of a dynamic are</summary>
[TestFixture]
public class LunaSignTweakTest : LunaTranslatorTest
{
    const string Example =
        "a \\tweak in front of a sign is for its extra-offset, for the padding of words, fingers or"
        + " signs such as a fermata, for the font-size of a finger, or for the self-alignment-X of"
        + " a dynamic, as in c4-\\tweak padding #2 ^\"a\"";

    static readonly Regex look = new Regex(
        @"with_(dynamic_alignment|dynamic_start|finger_size|finger_padding|words_padding"
            + @"|script_padding)\((-?\d+)\)"
            + @"|with_offset\(Omission::(\w+), SignOffset \{ right: (-?\d+), up: (-?\d+) \}\)");

    [TestCase(@"\override DynamicText.self-alignment-X = #LEFT c2\ff d\p",
        "dynamic_alignment -100, dynamic_alignment -100")]
    [TestCase(@"\once \override DynamicText.self-alignment-X = #right c2\ff d\p",
        "dynamic_alignment 100")]
    [TestCase(@"\override DynamicText.self-alignment-X = #CENTER c2\ff d\p", "")]
    [TestCase(@"\override DynamicText.self-alignment-X = #-0.5 c2\ff d", "dynamic_alignment -50",
        Description = "the d has no dynamic")]
    [TestCase(@"\override DynamicText.X-offset = #-2 c2\f \revert DynamicText.X-offset d\f",
        "dynamic_start -200")]
    [TestCase(@"c2-\tweak self-alignment-X #LEFT \ff d\p", "dynamic_alignment -100")]
    [TestCase(@"c2^\tweak DynamicText.self-alignment-X #1 \ff d\p", "dynamic_alignment 100")]
    public void PlaceOfADynamic(string music, string expected)
    {
        Assert.That(Looks(music), Is.EqualTo(expected));
    }

    [TestCase(@"c4-\tweak font-size #3 -1 d-1", "finger_size 300")]
    [TestCase(@"c4\tweak font-size 3 -1", "finger_size 300")]
    [TestCase(@"c4-\tweak font-size #3 1", "finger_size 300")]
    [TestCase(@"<c e>4-\tweak font-size #3 -1", "finger_size 300")]
    [TestCase(@"\override Fingering.font-size = #0 c4-1 \revert Fingering.font-size d-1",
        "finger_size 0")]
    [TestCase(@"c4-\tweak padding #2 ^""a"" d^""a""", "words_padding 200")]
    [TestCase(@"c4-\tweak padding #1 \fermata d\fermata", "script_padding 100")]
    [TestCase(@"c4-\tweak extra-offset #'(1 . 2) -. d-.", "Script 100 200")]
    [TestCase(@"c4-\tweak extra-offset #'(0 . 1) ( d)", "Slur 0 100")]
    [TestCase(@"c4-\tweak extra-offset #'(0 . 1) ~ c", "Tie 0 100")]
    [TestCase(@"c4-\tweak padding #2 -\tweak font-size #1 -1",
        "finger_padding 200, finger_size 100")]
    [TestCase(@"c4-\tweak X-offset #-2 -\tweak extra-offset #'(0 . 1) \mf",
        "DynamicText 0 100, dynamic_start -200")]
    [TestCase(@"c4-\tweak extra-offset #'(0 . 1) -\tweak X-offset #-2 \mf",
        "DynamicText 0 100, dynamic_start -200")]
    // It counts more than what is for all signs
    [TestCase(@"\override TextScript.padding = #5 c4-\tweak padding #2 ^""a"" d^""a""",
        "words_padding 200, words_padding 500")]
    public void LookOfOneSign(string music, string expected)
    {
        Assert.That(Looks(music), Is.EqualTo(expected));
    }

    [TestCase(@"c4-\tweak font-size #3 \p", "1:14: a font-size is not supported for this sign: "
        + Example)]
    [TestCase(@"\tweak padding #2 c4", "1:11: no sign that can have it is after this: " + Example)]
    [TestCase(@"c4-\tweak Fingering.padding #3 \p",
        "1:14: this is for a Fingering, but the sign after it is a DynamicText: write it right in"
            + " front of the sign that it is for")]
    [TestCase(@"c4-\tweak font-size #3 -1-2",
        @"1:14: this note has another sign of the same kind, and a \tweak for only one of them is"
            + @" not supported yet: write an \override Fingering for all of them, or leave it out")]
    [TestCase(@"<c-\tweak font-size #3 -1 e>4",
        "1:14: this is not supported for a sign of one note in a chord: write both after the"
            + @" chord, as in <c e>4-\tweak font-size #3 -1")]
    [TestCase(@"\grace c8-\tweak font-size #3 -1 d4",
        "1:21: this is not supported for the signs of grace notes yet: leave it out there")]
    [TestCase(@"R1-\tweak extra-offset #'(0 . 1) \fermata",
        "1:14: this is not supported for this sign here, as for those of an R1 or for a \\< that is"
            + " written as a word: leave it out")]
    [TestCase(@"\crescTextCresc c4-\tweak extra-offset #'(0 . 1) \< d\!",
        "1:30: this is not supported for this sign here, as for those of an R1 or for a \\< that is"
            + " written as a word: leave it out")]
    [TestCase(@"\override DynamicText.self-alignment-X = #far c4\p",
        "1:11: a dynamic starts at the middle of its note with #LEFT, ends there with #RIGHT, or"
            + @" has its own middle there with #CENTER, as in \override"
            + " DynamicText.self-alignment-X = #LEFT; a number for it is from -10 to 10")]
    [TestCase(@"\override Fingering.font-size = #21 c4-1",
        "1:11: the font-size of fingers is -5 as usual, and six steps more make them twice as"
            + @" large, as in \override Fingering.font-size = #1: write a number from -20 to 20")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private string Looks(string music)
    {
        string found = "";
        foreach (Match match in look.Matches(TranslateFile("music m { " + music + " }")))
        {
            string one = match.Groups[1].Success
                ? match.Groups[1].Value + " " + match.Groups[2].Value
                : match.Groups[3].Value + " " + match.Groups[4].Value + " " + match.Groups[5].Value;
            found += (found == "" ? "" : ", ") + one;
        }
        return found;
    }
}
