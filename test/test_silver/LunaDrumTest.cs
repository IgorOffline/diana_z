using NUnit.Framework;

/// <summary>Drum staves and the drums on them, which have names in place of pitches</summary>
[TestFixture]
public class LunaDrumTest : LunaTranslatorTest
{
    private const string Setup = "clef: Clef::PERCUSSION, " + CMajor + " " + FourFour + " ";

    private const string NotADrum =
        " is not the name of a drum: use bda or bd for a bass drum, sn, sna, sne, ss or hc for a"
        + " snare, its rim or a clap, tomfl, tomfh, toml, tomml, tommh or tomh for a tom, hh, hhc,"
        + " hho, hhho, hhp or hhs for a hi-hat, cymc, cymca, cymcb, cymr, cymra, cymrb, cymch, cyms"
        + " or rb for a cymbal, cb for a cowbell, or vibs for a vibraslap";

    // Only the names differ from those of other notes: lengths, chords and signs are the same
    [TestCase("sn4 8 bd16.", "Snare Quarter, Snare Eighth, BassDrum Sixteenth.")]
    [TestCase(
        "snare4 bassdrum openhihat acousticbassdrum",
        "Snare Quarter, BassDrum Quarter, OpenHiHat Quarter, AcousticBassDrum Quarter")]
    [TestCase(
        "hhc4 hho hhho hhp hhs",
        "ClosedHiHat Quarter, OpenHiHat Quarter, HalfOpenHiHat Quarter, PedalHiHat"
            + " Quarter, SplashHiHat Quarter")]
    [TestCase(
        "<bd sn>4 q r hh",
        "<BassDrum Snare> Quarter, <BassDrum Snare> Quarter, - Quarter, HiHat Quarter")]
    [TestCase(
        @"bd4-> sn-.\f hh^""x""",
        "BassDrum Quarter Accent, Snare Quarter f Staccato, HiHat Quarter over 'x'")]
    [TestCase(
        @"sn4:32 \repeat tremolo 4 { sn16 bd }",
        "Snare Quarter by ThirtySecond, Snare Half by Sixteenth to, BassDrum Half by"
            + " Sixteenth and fro")]
    [TestCase(
        @"\tuplet 3/2 { sn8 bd bd } \acciaccatura sn8 sn4",
        "Snare Eighth/3, BassDrum Eighth/3, BassDrum Eighth/3!, {/( Snare Eighth}"
            + " Snare Quarter")]
    [TestCase(@"\drummode { sn4 } bd", "Snare Quarter, BassDrum Quarter")]
    [TestCase(@"\xNotesOn sn4", "Snare Quarter Cross")]
    public void DrumsAreNamed(string drums, string expected)
    {
        Assert.That(TranslateDrums(drums), Is.EqualTo(expected));
    }

    // A \drummode is the music of a staff or a voice, or a part of it
    [TestCase(
        @"\new DrumStaff { bd4 }",
        @"1:29: bd is the name of a drum, which needs a \drummode, as in \new"
            + @" DrumStaff \drummode { bd4 sn }")]
    [TestCase(
        @"\new DrumStaff { r4 \drummode { bd sn } r }",
        Setup + "- Quarter, BassDrum Quarter, Snare Quarter, - Quarter")]
    [TestCase(@"\drums { bd4 sn }", Setup + "BassDrum Quarter, Snare Quarter")]
    [TestCase(
        @"\new DrumStaff << \new DrumVoice \drummode { \voiceOne hh4 }"
            + @" \new DrumVoice \drummode { \voiceTwo bd4 } >>",
        Setup + "HiHat Quarter with {BassDrum Quarter}")]
    [TestCase(
        @"\new DrumStaff \drummode { << { hh4 } \\ { bd4 } >> }",
        Setup + "HiHat Quarter with {BassDrum Quarter}")]
    [TestCase(
        @"\new DrumStaff \drummode { \clef varpercussion bd4 }",
        Setup + "BassDrum Quarter in Percussion_box")]
    [TestCase(
        @"\new Staff \drummode { bd4 }",
        @"1:35: drums need a staff of their own, as in \new DrumStaff \drummode { bd4"
            + " sn }")]
    [TestCase(
        @"\new Staff { \drummode { bd4 } }",
        @"1:37: drums need a staff of their own, as in \new DrumStaff \drummode { bd4"
            + " sn }")]
    [TestCase(@"\new DrumStaff { c4 }", "1:29: c" + NotADrum + @", in a \drummode { }")]
    [TestCase(
        @"\new DrumStaff \new Voice \drummode { bd4 }",
        @"1:32: a voice on a drum staff is a \new DrumVoice, not a \new Voice")]
    [TestCase(
        @"\new Staff \new DrumVoice { c4 }",
        @"1:28: a \new DrumVoice is only for a \new DrumStaff: here it is a \new Voice")]
    [TestCase(
        @"\new DrumStaff \drummode bd4",
        @"1:27: \drummode has its drums in braces, as in \drummode { bd4 sn }")]
    public void StavesOfDrums(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Whatever needs a pitch or a string gets a clear error, and so does a name that is no drum
    [TestCase("bd4 c", "1:43: c" + NotADrum)]
    [TestCase("tamb4", "1:39: tamb" + NotADrum)]
    [TestCase("bd'4", "1:41: a drum has no octaves: leave out this '")]
    [TestCase("sn!4", "1:41: a drum has no accidental, so leave out this !")]
    [TestCase(@"sn4\rest", "1:42: a rest cannot be at the height of a drum: write r4")]
    [TestCase(
        @"\key d \major bd4",
        @"1:39: a \drummode has no pitches, so it cannot have a \key")]
    [TestCase(
        @"\clef bass bd4",
        @"1:39: a drum staff has only a \clef percussion or varpercussion")]
    [TestCase(
        @"\ottava 1 bd4",
        @"1:39: a drum staff has no pitches, so it cannot have a \ottava")]
    [TestCase(
        @"\relative { bd4 }",
        @"1:39: a \drummode has no pitches, so it cannot have a \relative")]
    [TestCase(
        @"\fixed c' { bd4 }",
        @"1:39: a \drummode has no pitches, so it cannot have a \fixed")]
    [TestCase(
        @"\transpose c d { bd4 }",
        @"1:39: a \drummode has no pitches, so it cannot have a \transpose")]
    [TestCase(
        @"sn4\glissando bd",
        @"1:42: a drum has no pitch and no strings, so it cannot have a \glissando")]
    [TestCase(
        @"\pitchedTrill sn4\startTrillSpan bd sn\stopTrillSpan",
        @"1:39: a \drummode has no pitches, so it cannot have a \pitchedTrill")]
    [TestCase(@"hho4\open", @"1:43: hho always has this sign: leave out the \open")]
    public void DrumHasNoPitch(string drums, string expected)
    {
        Assert.That(TranslateDrums(drums), Is.EqualTo(expected));
    }

    // Two drums that are at one place in the staff cannot be told apart there
    [TestCase("<sn sn>4", "1:43: sn is already in this chord")]
    [TestCase(
        "<sn ss>4",
        "1:43: sn and ss have the same place on the staff, so they cannot be in one"
            + " chord")]
    [TestCase(
        "<hho hhs>4",
        "1:44: hho and hhs both have the sign of an open hi-hat: use one of them")]
    public void DrumsOfAChord(string drums, string expected)
    {
        Assert.That(TranslateDrums(drums), Is.EqualTo(expected));
    }

    // A tie goes by order: the first drum that is tied goes on as the first one of the next chord,
    // and so on
    [TestCase("sn4~ sn", "Snare Quarter~, Snare Quarter")]
    [TestCase("sn4~ <sn bd>", "Snare Quarter~, <Snare BassDrum> Quarter")]
    [TestCase("<hh~ sn>4 <hh sn>", "<HiHat~ Snare> Quarter, <HiHat Snare> Quarter")]
    [TestCase("sn4~ bd", "1:42: this ~ ties sn to bd: a tie needs the same drum on both sides")]
    [TestCase(
        "<hh sn>4~ <sn hh>",
        "1:47: a ~ holds a drum on in the same place of the next chord, where hh"
            + " must be number 1")]
    public void TiesOfDrums(string drums, string expected)
    {
        Assert.That(TranslateDrums(drums), Is.EqualTo(expected));
    }

    // The names of drums are words like any others where no drum can be
    [Test]
    public void DrumNamesAreFreeElsewhere()
    {
        Assert.That(
            TranslateLastBlock(@"music snare { c4 } score cowbell << \new Staff { \snare d4 } >>"),
            Is.EqualTo("clef: Clef::TREBLE, " + CMajor + " " + FourFour
                + " C3 Quarter, D3 Quarter"));
    }

    /// <summary>The notes of a drum staff, or the mistake in it</summary>
    private string TranslateDrums(string drums)
    {
        string staff = TranslateScore(@"\new DrumStaff \drummode { " + drums + " }");
        return staff.StartsWith(Setup) ? staff.Substring(Setup.Length) : staff;
    }
}
