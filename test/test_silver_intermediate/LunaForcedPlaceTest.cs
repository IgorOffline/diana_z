using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>How long stems under a beam are, by Stem.details.beamed-lengths, and how far a voice
/// stands to the side, by NoteColumn.force-hshift</summary>
[TestFixture]
public class LunaForcedPlaceTest : LunaTranslatorTest
{
    private const string Stems = @"\override Stem.details.beamed-lengths = ";
    private const string EndStems = @"\revert Stem.details.beamed-lengths ";
    private const string Shift = @"\override NoteColumn.force-hshift = ";

    // Only for notes that can have a beam; in hundredths of a staff space
    [TestCase(Stems + "#'(5.26 3.26 1.5) c8 r c16 c4", "526, 326, 150; -; 526, 326, 150; -")]
    [TestCase(Stems + "#'( 5 ) c8 " + EndStems + "c", "500; -")]
    [TestCase(@"\once " + Stems + "#'(.5 4) <c e>8 c", "50, 400; -")]
    [TestCase(@"\override Voice.Stem.details.beamed-lengths = #'(5) c8", "500")]
    // This slip ends nothing
    [TestCase(Stems + @"#'(5) c8 \revert Stem.beamed-lengths c", "500; 500")]
    [TestCase(@"\revert Stem.beamed-lengths c8", "-")]
    public void LengthsOfStems(string music, string expected)
    {
        Assert.That(Found(music, @"\.with_beam_stems\(&\[([\d, ]+)\]\)"), Is.EqualTo(expected));
    }

    // In hundredths of the width of a head
    [TestCase(Shift + "#1.5 c4 r c8", "150; -; 150")]
    [TestCase(Shift + "#'2 c4 c", "200; 200")]
    [TestCase(@"\once " + Shift + "#-0.25 c4 c", "-25; -")]
    [TestCase(Shift + @"#0 c4 \revert NoteColumn.force-hshift c", "0; -")]
    [TestCase(@"\override NoteColumn #'force-hshift = #1 c4", "100")]
    public void VoiceMovedToTheSide(string music, string expected)
    {
        Assert.That(Found(music, @"\.with_forced_shift\((-?\d+)\)"), Is.EqualTo(expected));
    }

    /// <summary>What this finds at each note or rest, or - for nothing</summary>
    private string Found(string music, string pattern)
    {
        string rust = TranslateFile("music m { " + music + " }");
        List<string> found = new List<string>();
        foreach (Match line in Regex.Matches(rust, @"Event::(note|chord|rest)\(.*"))
        {
            Match match = Regex.Match(line.Value, pattern);
            found.Add(match.Success ? match.Groups[1].Value : "-");
        }
        return found.Count == 0 ? rust : string.Join("; ", found);
    }

    [TestCase("#'()")]
    [TestCase("#5")]
    [TestCase("#'(5 . 3)")]
    [TestCase("#'(5 -3)")]
    [TestCase("#'(5 101)")]
    public void WrongLengths(string value)
    {
        Assert.That(
            TranslateMusic(Stems + value + " c8"),
            Is.EqualTo(
                "1:11: these are the lengths of stems at one beam, at two beams and so on, in"
                    + " spaces between staff lines, as in " + Stems
                    + "#'(5 3.5), and at most 100 of them"));
    }

    [TestCase("##t")]
    [TestCase("#'left")]
    [TestCase("#21")]
    [TestCase("#-20.5")]
    public void WrongShifts(string value)
    {
        Assert.That(
            TranslateMusic(Shift + value + " c4"),
            Is.EqualTo(
                "1:11: this is how far a voice stands to the right of the others, or to the left"
                    + " below 0, in widths of a head, as in " + Shift
                    + "#1.5, and at most 20 of them"));
    }

    [Test]
    public void BeamOfGraceNotes()
    {
        Assert.That(
            TranslateMusic(Stems + @"#'(5) \grace { c16 d } c4"),
            Is.EqualTo(
                "1:11: grace notes after this Stem.details.beamed-lengths are not supported yet:"
                    + @" write \revert Stem.details.beamed-lengths before them"));
    }

    [Test]
    public void OnlyTheRevertOfTheSlip()
    {
        Assert.That(
            TranslateMusic(@"\override Stem.beamed-lengths = #'(5) c8"),
            Does.StartWith(@"1:11: this \override is not supported"));
    }
}
