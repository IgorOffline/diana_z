using NUnit.Framework;

/// <summary>What each staff sounds like, by the names of General MIDI</summary>
[TestFixture]
public class LunaInstrumentTest : LunaTranslatorTest
{
    private const string OnlySets =
        @"a \set is only for the instrument of a staff here, for a name, for beams,"
        + @" for the places of fingers, for double slurs, for accidentals"
        + @" over the staff, for arpeggios or for the"
        + @" words of a \partCombine: write"
        + @" \set Staff.midiInstrument ="
        + @" ""violin"", \set Staff.shortInstrumentName = ""Vln."", \set Timing.beatStructure ="
        + @" 3,2,2, \set subdivideBeams = ##t, \set autoBeaming = ##f,"
        + @" \set fingeringOrientations = #'(left), \set doubleSlurs = ##t,"
        + @" \set suggestAccidentals = ##t,"
        + @" \set Staff.connectArpeggios = ##t or \set"
        + @" Staff.printPartCombineTexts = ##f";

    private const string Example =
        @"write its name in quotes, as in \set Staff.midiInstrument = ""violin""";

    private const string NotForDrums =
        "drums have sounds of their own, so a drum staff has no midiInstrument";

    [TestCase("violin", "Violin")]
    [TestCase("acoustic guitar (nylon)", "AcousticGuitarNylon")]
    [TestCase("lead 8 (bass+lead)", "Lead8BassLead")]
    [TestCase("fx 8 (sci-fi)", "Fx8SciFi")]
    [TestCase("honky-tonk", "HonkyTonk")]
    [TestCase("gunshot", "Gunshot")]
    public void InstrumentOfAStaff(string name, string expected)
    {
        string staff = @"\new Staff \with { midiInstrument = """ + name + @""" } { c'4 }";
        Assert.That(
            TranslateScore(staff),
            Is.EqualTo("instrument: Instrument::" + expected + ", " + InC + "C4 Quarter"));
    }

    [TestCase(@"\new Staff \with { midiInstrument = ""acoustic grand"" } { c'4 }")]
    [TestCase(@"\new Staff { c'4 }")]
    public void StaffIsAGrandPianoByDefault(string staff)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(InC + "C4 Quarter"));
    }

    // Those of a piano or group are for each of its staves without one, and the nearest one counts;
    // drums keep their own sounds
    [TestCase(
        @"\new PianoStaff \with { midiInstrument = ""harpsichord"" } << \new Staff { c'4 }"
            + @" \new Staff \with { midiInstrument = ""celesta"" } { c'4 } >>",
        "instrument: Instrument::Harpsichord, " + InC + "C4 Quarter\n"
            + "instrument: Instrument::Celesta, " + InC + "C4 Quarter\npiano from 0 to 1")]
    [TestCase(
        @"\new StaffGroup \with { midiInstrument = ""oboe"" } << \new Staff { c'4 }"
            + @" \new PianoStaff \with { midiInstrument = ""tuba"" } << \new Staff { c'4 } >> >>"
            + @" \new Staff { c'4 }",
        "instrument: Instrument::Oboe, " + InC + "C4 Quarter\n"
            + "instrument: Instrument::Tuba, " + InC + "C4 Quarter\n"
            + InC + "C4 Quarter\npiano from 1 to 1\ngroup from 0 to 1")]
    public void InstrumentOfAGroup(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"c4 \set Staff.midiInstrument = ""flute"" d", "C3 Quarter, as Flute D3 Quarter")]
    [TestCase(
        "\\set  Staff . midiInstrument=\"flute\" r1", "as Flute - Whole")]
    [TestCase(
        @"\repeat unfold 2 { c4 \set Staff.midiInstrument = ""flute"" d }",
        "C3 Quarter, as Flute D3 Quarter, C3 Quarter, as Flute D3 Quarter")]
    // At the end of several voices it is for what follows them
    [TestCase(
        @"<< { c'4 } \\ { e4 \set Staff.midiInstrument = ""flute"" } >> d",
        "C4 Quarter with {E3 Quarter}, as Flute D3 Quarter")]
    [TestCase(
        @"<< { \set Staff.midiInstrument = ""flute"" c'4 } \\"
            + @" { \set Staff.midiInstrument = ""flute"" e4 } >>",
        "as Flute C4 Quarter with {as Flute E3 Quarter}")]
    public void InstrumentFromANoteOn(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff { \set Staff.midiInstrument = ""flute"" \clef treble c'4 }",
        InC + "as Flute C4 Quarter")]
    public void InstrumentBeforeTheClef(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(expected));
    }

    [TestCase("piano", @"a piano is an ""acoustic grand"", and there are also ""electric piano 1"""
        + @" and ""honky-tonk""")]
    [TestCase("Violin", @"write it as ""violin""")]
    [TestCase("nylon guitar", @"there is ""acoustic guitar (nylon)"", ""acoustic guitar (steel)"","
        + @" ""electric guitar (jazz)"", ""electric guitar (clean)"", ""electric guitar (muted)"","
        + @" ""overdriven guitar"", ""distorted guitar"", ""guitar harmonics""")]
    [TestCase("theremin", @"it needs a name of General MIDI, such as ""acoustic grand"","
        + @" ""violin"", ""cello"", ""flute"", ""trumpet"", ""church organ"""
        + @" or ""acoustic guitar (nylon)""")]
    [TestCase("drums", @"there is ""steel drums""")]
    public void UnknownInstruments(string name, string advice)
    {
        Assert.That(
            TranslateMusic(@"\set Staff.midiInstrument = """ + name + @""" c4"),
            Is.EqualTo("1:11: there is no instrument \"" + name + "\": " + advice));
    }

    [TestCase(@"c4 \set Staff.midiInstrument ""flute"" d", "1:40: " + Example)]
    [TestCase(@"c4 \set Staff.midiInstrument = flute d", "1:42: " + Example)]
    [TestCase(
        @"c4 \set Voice.midiInstrument = ""flute"" d",
        "1:14: " + OnlySets)]
    [TestCase(
        @"c4 \set Score.barNumberVisibility = 2 d",
        "1:14: " + OnlySets)]
    [TestCase(
        @"c4 \set Staff.midiInstrument = ""flute""",
        @"1:14: nothing is played after this \set Staff.midiInstrument: a note or rest"
            + " must follow")]
    [TestCase(
        @"\set Staff.midiInstrument = ""flute"" \set Staff.midiInstrument = ""oboe"" c4",
        @"1:47: another \set Staff.midiInstrument starts at the same time, on line 1: a staff has"
            + " one at a time")]
    [TestCase(
        @"<< { \set Staff.midiInstrument = ""flute"" c'4 } \\"
            + @" { \set Staff.midiInstrument = ""oboe"" e4 } >>",
        @"1:63: another \set Staff.midiInstrument starts at the same time, on line 1: a staff has"
            + " one at a time")]
    public void MistakesWithSet(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new DrumStaff \with { midiInstrument = ""violin"" } \drummode { bd4 }",
        "1:35: " + NotForDrums)]
    [TestCase(
        @"\new DrumStaff \drummode { \set Staff.midiInstrument = ""violin"" bd4 }",
        "1:39: " + NotForDrums)]
    [TestCase(
        @"\new Staff \with { midiInstrument } { c'4 }",
        @"1:31: midiInstrument needs words between quotes, as in midiInstrument = ""violin""")]
    [TestCase(
        @"\new Staff = ""a"" { c'4 } \new Staff { c'4 \change Staff = ""a"""
            + @" \set Staff.midiInstrument = ""flute"" d' }",
        @"1:74: write this \set Staff.midiInstrument in the music of the staff that it is for, not"
            + @" after a \change Staff")]
    public void MistakesWithInstrumentsOfStaves(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
