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
        + " or rb for a cymbal, cb for a cowbell, vibs for a vibraslap, or on a staff for them the"
        + " names of other drums, such as timh, cgh, boh or tamb";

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
    [TestCase("tom4", "1:39: tom" + NotADrum)]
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

    // Each style has a place for its own drums, and other staves refuse them
    [TestCase(
        "timbales",
        "timh4 timl ssh ssl cb",
        "HighTimbale Quarter, LowTimbale Quarter, HighSideStick Quarter, LowSideStick Quarter,"
            + " Cowbell Quarter")]
    [TestCase(
        "congas",
        "cgh4 cgho cghm cgl cglo cglm",
        "HighConga Quarter, OpenHighConga Quarter, MuteHighConga Quarter, LowConga Quarter,"
            + " OpenLowConga Quarter, MuteLowConga Quarter")]
    [TestCase(
        "bongos",
        "hibongo4 openhibongo mutehibongo lobongo openlobongo mutelobongo",
        "HighBongo Quarter, OpenHighBongo Quarter, MuteHighBongo Quarter, LowBongo Quarter,"
            + " OpenLowBongo Quarter, MuteLowBongo Quarter")]
    [TestCase(
        "percussion",
        "tri4 trio trim guis guil gui cb cl tamb cab mar hc",
        "Triangle Quarter, OpenTriangle Quarter, MuteTriangle Quarter, ShortGuiro Quarter,"
            + " LongGuiro Quarter, Guiro Quarter, Cowbell Quarter, Claves Quarter, Tambourine"
            + " Quarter, Cabasa Quarter, Maracas Quarter, HandClap Quarter")]
    [TestCase("bongos", "<boh bol>4", "<HighBongo LowBongo> Quarter")]
    // No style has a place for these, so they are in the middle of any staff
    [TestCase("congas", "agh4 whs", "HighAgogo Quarter, ShortWhistle Quarter")]
    [TestCase("drums", "bd4 wbl", "BassDrum Quarter, LowWoodblock Quarter")]
    [TestCase(
        "timbales",
        "bd4",
        @"1:82: this staff has no place for a bd, which needs a \new DrumStaff \with {"
            + " drumStyleTable = #drums-style }")]
    [TestCase(
        "drums",
        "ssh4",
        @"1:79: this staff has no place for a ssh, which needs a \new DrumStaff \with {"
            + " drumStyleTable = #bongos-style, #congas-style or #timbales-style }")]
    [TestCase(
        "percussion",
        "<tamb cl>4",
        "1:90: tamb and cl have the same place on the staff, so they cannot be in one chord")]
    [TestCase("bongos", @"boho4\open", @"1:85: boho always has this sign: leave out the \open")]
    [TestCase("percussion", "guis4-.", "1:89: guis always has this sign: leave out the -.")]
    [TestCase(
        "percussion", @"guil4\tenuto", @"1:89: guil always has this sign: leave out the \tenuto")]
    public void DrumsOfAStyle(string style, string drums, string expected)
    {
        string staff = TranslateScore(
            @"\new DrumStaff \with { drumStyleTable = #" + style + @"-style } \drummode { " + drums
            + " }");
        if (staff.StartsWith(Setup)) staff = staff.Substring(Setup.Length);
        Assert.That(staff, Is.EqualTo(expected));
    }

    // Written for one style in Rust too, as the same drum may look different in another one
    [Test]
    public void StyleOfADrumIsInTheEvent()
    {
        string rust = TranslateFile(
            @"score s << \new DrumStaff \with { drumStyleTable = #timbales-style } \drummode {"
            + " timh4 <timh cb> } >>");
        Assert.That(rust, Does.Contain("Event::drum_in(DrumStyle::Timbales, Drum::HighTimbale, "));
        Assert.That(
            rust,
            Does.Contain(
                "Event::drums_in(DrumStyle::Timbales, vec![Drum::HighTimbale, Drum::Cowbell], "));
    }

    // A music block can be for any drums: only its staff says where they are
    [Test]
    public void MusicForAnyDrums()
    {
        Assert.That(
            TranslateLastBlock(
                @"music beat { \drummode { <boh bol>4 tamb } } score s << \new DrumStaff \with {"
                + @" drumStyleTable = #bongos-style } \drummode { boh4 } >>"),
            Is.EqualTo(Setup + "HighBongo Quarter"));
    }

    // How many lines a staff has, and what is at them
    [TestCase(
        @"\new DrumStaff \with { \override StaffSymbol.line-count = #2 } \drummode { r4 }",
        "kind: StaffKind::Lines(2), " + Setup + "- Quarter")]
    [TestCase(
        @"\new DrumStaff \with { instrumentName = ""T"" \override StaffSymbol.line-count = 1"
            + @" drumStyleTable = #timbales-style } \drummode { timh4 }",
        "kind: StaffKind::Lines(1), " + Setup + "HighTimbale Quarter")]
    [TestCase(
        @"\new DrumStaff \with { \override StaffSymbol.line-count = #6 } \drummode { r4 }",
        "1:35: StaffSymbol.line-count needs a number from 1 to 5, as in"
            + @" \override StaffSymbol.line-count = #2")]
    [TestCase(
        @"\new DrumStaff \with { \override StaffSymbol.line-count } \drummode { r4 }",
        "1:35: StaffSymbol.line-count needs a number from 1 to 5, as in"
            + @" \override StaffSymbol.line-count = #2")]
    [TestCase(
        @"\new DrumStaff \with { \override Stem.length = #2 } \drummode { r4 }",
        @"1:35: an \override of Stem.length is not supported: only that of"
            + " StaffSymbol.line-count is")]
    [TestCase(
        @"\new Staff \with { \override StaffSymbol.line-count = #2 } { r4 }",
        @"1:31: only a \new DrumStaff or a \new RhythmicStaff can have fewer lines than 5")]
    [TestCase(
        @"\new Staff \with { drumStyleTable = #congas-style } { r4 }",
        @"1:31: only a \new DrumStaff has a drumStyleTable")]
    [TestCase(
        @"\new DrumStaff \with { drumStyleTable = #weinberg-drums-style } \drummode { r4 }",
        "1:35: drumStyleTable needs the name of a style, as in drumStyleTable ="
            + " #timbales-style: there are also #congas-style, #bongos-style, #percussion-style"
            + " and #drums-style")]
    [TestCase(
        @"\new DrumStaff \with { drumStyleTable = congas-style } \drummode { r4 }",
        "1:52: drumStyleTable needs a # after its =, as in #timbales-style or #2, not"
            + " congas-style")]
    [TestCase(
        @"\new PianoStaff \with { drumStyleTable = #congas-style } << \new Staff { r4 } >>",
        @"1:36: drumStyleTable is for a single staff: write it in the \with of that one")]
    [TestCase(
        @"\new StaffGroup \with { \override StaffSymbol.line-count = #2 } << \new Staff { r4 }"
            + " >>",
        @"1:36: an \override is for a single staff: write it in the \with of that one")]
    public void LinesOfAStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // A staff for only the rhythm keeps the pitches, which can be heard
    [TestCase(
        @"\new RhythmicStaff { c'4 <e g>8 r }",
        "C4 Quarter, <E3 G3> Eighth, - Eighth")]
    [TestCase(@"\new RhythmicStaff { \clef bass c4 }", "C3 Quarter")]
    [TestCase(
        @"\new RhythmicStaff << \new Voice { \voiceOne c4 } \new Voice { \voiceTwo e4 } >>",
        "C3 Quarter with {E3 Quarter}")]
    [TestCase(
        @"\new RhythmicStaff { \ottava 1 c4 }",
        @"1:33: a \new RhythmicStaff shows only the rhythm, so it has no \ottava")]
    [TestCase(
        @"\new RhythmicStaff { c4\sustainOn c\sustainOff }",
        @"1:35: a \new RhythmicStaff shows only the rhythm, so it has no \sustainOn")]
    [TestCase(
        @"\new RhythmicStaff { \pitchedTrill c4\startTrillSpan d c\stopTrillSpan }",
        @"1:33: a \new RhythmicStaff shows no pitches, so it cannot have a \pitchedTrill")]
    [TestCase(
        @"\new RhythmicStaff \drummode { bd4 }",
        @"1:43: drums need a staff of their own, as in \new DrumStaff \drummode { bd4 sn }")]
    [TestCase(
        @"\new RhythmicStaff = ""one"" { c4 } \new Staff { \change Staff = ""one"" c4 }",
        @"1:59: a voice cannot go to or from a \new DrumStaff,"
            + @" \new RhythmicStaff, \new TabStaff or \new Dynamics")]
    public void RhythmicStaves(string staves, string expected)
    {
        const string RhythmicSetup =
            "kind: StaffKind::Rhythmic(1), clef: Clef::TREBLE, " + CMajor + " " + FourFour + " ";
        string staff = TranslateScore(staves);
        if (staff.StartsWith(RhythmicSetup)) staff = staff.Substring(RhythmicSetup.Length);
        Assert.That(staff, Is.EqualTo(expected));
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
