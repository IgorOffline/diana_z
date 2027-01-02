using NUnit.Framework;

/// <summary>Whole scores: their staves, settings, names and headings</summary>
[TestFixture]
public class LunaScoreTest : LunaTranslatorTest
{
    private const string ScoreSettings = "LINE_TEXT, MAJOR_SEVENTH, STAFF_LOOK, STAFF_LINES,"
        + @" KEEP_ALIVE, '\numericTimeSignature', '\defaultTimeSignature', ACCIDENTAL_STYLE,"
        + " EMPTY_BARS}";

    [TestCase("d4", "clef: Clef::TREBLE, " + CMajor + " " + FourFour)]
    [TestCase(
        @"\clef bass \key fis \minor \time 6/8 d4. d |",
        "clef: Clef::BASS, key: Key { letter: Letter::F, accidental: Accidental::Sharp,"
            + " mode: Mode::Minor }, time: Time { beats: 6, beat: Duration::Eighth, groups: &[] },"
            + " pickup: None,")]
    [TestCase(
        @"\key bes \major bes4",
        "clef: Clef::TREBLE, key: Key { letter: Letter::B, accidental: Accidental::Flat,"
            + " mode: Mode::Major }, " + FourFour)]
    [TestCase(@"\clef alto d4", "clef: Clef::ALTO, " + CMajor + " " + FourFour)]
    [TestCase(@"\clef tenor d4", "clef: Clef::TENOR, " + CMajor + " " + FourFour)]
    [TestCase(@"\clef soprano d4", "clef: Clef::SOPRANO, " + CMajor + " " + FourFour)]
    [TestCase(
        @"\clef ""treble_8"" \key d \dorian d4",
        "clef: Clef::TREBLE.with_octaves(-1), key: Key { letter: Letter::D,"
            + " accidental: Accidental::Natural, mode: Mode::Dorian }, " + FourFour)]
    [TestCase(@"\clef drum d4", "1:31: clef 'drum'" + UnknownClef)]
    [TestCase(@"\clef bass \clef tenor d4", "clef: Clef::TENOR, " + CMajor + " " + FourFour)]
    [TestCase(@"\time 0/4 d", "1:31: a time signature needs 1 to 64 beats, not 0")]
    [TestCase(@"\time 4/3 d", @"1:31: \time 4/3: the beat must be 1, 2, 4, 8, 16, 32 or 64")]
    [TestCase(
        @"\time 2,2,3 7/8 d2..",
        "clef: Clef::TREBLE, " + CMajor + " time: Time { beats: 7, beat: Duration::Eighth,"
            + " groups: &[2, 2, 3] }, pickup: None,")]
    [TestCase(@"\time 3/4 d4 d d d |", "1:44: bar check failed: this | comes 1/4 into a 3/4 bar")]
    public void SettingsOfAStaff(string staff, string expected)
    {
        Assert.That(TranslateStaff(staff), Is.EqualTo(expected));
    }

    private const string ThreeFour = "time: Time { beats: 3, beat: Duration::Quarter, groups: &[] },";

    // \partial: the first bar check comes after the pickup, wherever the \time is
    [TestCase(
        @"\partial 8. \time 3/4 d8. | d2. |",
        "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour
            + " pickup: Some(Length::new(Duration::Eighth, 1)),")]
    [TestCase(@"\partial 4 d4 d |", "1:41: bar check failed: this | comes 1/4 into a 4/4 bar")]
    [TestCase(@"\partial 4 d | d1", "1:36: 'd' needs a length, like d4" + NoLength)]
    [TestCase(
        @"\time 3/4 \partial 2. d2.",
        "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour
            + " pickup: Some(Length::new(Duration::Half, 1)),")]
    // One longer than a bar is counted from its own start
    [TestCase(
        @"\time 3/4 \partial 4*5 d4 d | d d d",
        "1:53: bar check failed: this | comes 2/4 into a bar of 5/4")]
    [TestCase(
        @"\time 3/4 \partial 4*5 d4 d d | d d",
        "1:55: bar check failed: this | comes 3/4 into a bar of 5/4")]
    [TestCase(
        @"\partial 1. d2 \partial 4 d4 d |",
        "1:56: bar check failed: this | comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"\partial 3 d4",
        @"1:34: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    [TestCase(
        @"\partial 4 \partial 4 d4", @"1:36: \partial given twice in one staff, first on line 1")]
    public void PickupOfAStaff(string staff, string expected)
    {
        Assert.That(TranslateStaff(staff), Is.EqualTo(expected));
    }

    private const string Waltz = "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour
        + " pickup: Some(Length::new(Duration::Quarter, 0)), D3 Quarter, E3 Half.";

    // \time and \partial hold for all staves of a score, also for those before them
    [TestCase(
        @"\new Staff { d4 | e2. | } \new Staff { \time 3/4 \partial 4 d4 | e2. | }",
        Waltz + "\n" + Waltz)]
    [TestCase(
        @"\new Staff { \time 3/4 \partial 4 d4 | e2. | } \new Staff { \partial 4 \time 3/4 d4 |"
            + @" e2. | }",
        Waltz + "\n" + Waltz)]
    [TestCase(
        @"\new Staff { \time 3/4 d2. | } \new Staff { d1 | }",
        "1:59: bar check failed: this | comes 1/4 into a 3/4 bar")]
    [TestCase(
        @"\new Staff { \time 3/4 d2. } \new Staff { \time 6/8 d2. }",
        @"1:54: \time 6/8 after \time 3/4 in another staff: all staves of a score share one")]
    [TestCase(
        @"\new Staff { \time 2,2,3 7/8 d2.. } \new Staff { \time 7/8 d2.. }",
        @"1:61: \time 7/8 after \time 2,2,3 7/8 in another staff: all staves of a score share one")]
    [TestCase(
        @"\new Staff { \partial 4 d4 } \new Staff { \partial 8 d8 }",
        "1:54: another staff has another \\partial: all staves of a score share one")]
    [TestCase(
        @"\new Staff { c1 \partial 4 d4 } \new Staff { c1 \partial 8 d8 }",
        "1:60: another staff has another \\partial: all staves of a score share one")]
    [TestCase(
        @"\new Staff { c1 \partial 4 d4 | e1 } \new Staff { c1 d4 | e4 | }",
        "1:73: bar check failed: this | comes 1/4 into a 4/4 bar")]
    public void PickupIsForAllStaves(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // A \tempo is for all staves of a score, which may agree on it; it may be in the settings
    [TestCase(
        @"\new Staff { \tempo 4 = 90 \time 4/4 c2 d } \new Staff { \tempo 4 = 90 c1 }",
        InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Whole at 90 Quarter")]
    [TestCase(
        @"\new Staff { \time 4/4 \tempo 4 = 90 \key c \major c2 d } \new Staff { c4 \tempo 4 ="
            + @" 80 r2. }",
        InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Quarter, - Half. at 80 Quarter")]
    [TestCase(
        @"\new Staff { \tempo ""a"" 4 = 90 c1 } \new Staff { \tempo ""a"" 4 = 90 d1 }",
        InC + "C3 Whole at 90 Quarter 'a'\n" + InC + "D3 Whole at 90 Quarter 'a'")]
    [TestCase(
        "\\new Staff { c2 \\tempo 4 = 90 d }\n\\new Staff { c4 d \\tempo 4 = 80 e2 }",
        @"2:19: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    public void TempoIsForTheWholeScore(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // The music ends at a \fine in all staves at once
    [TestCase(
        @"\new Staff { c1 \fine } \new Staff { d1 \fine }",
        InC + "C3 Whole fine then Final\n" + InC + "D3 Whole fine then Final")]
    [TestCase(
        @"\new Staff { c1 \fine } \new Staff { d1 }",
        @"1:28: every staff needs this \fine, at the same time, as the music ends there")]
    [TestCase(
        @"\new Staff { c1 } \new Staff { d1 \fine }",
        @"1:46: every staff needs this \fine, at the same time, as the music ends there")]
    public void FineIsForTheWholeScore(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Every staff may have marks: they are counted together, and those at the same time are one
    [TestCase(
        @"\new Staff { \mark \default c2 \mark \default d } \new Staff { c4 \mark \default d e2"
            + @" }",
        InC + "C3 Half mark 1, D3 Half mark 3\n" + InC + "C3 Quarter, D3 Quarter mark 2, E3 Half")]
    [TestCase(
        @"\new Staff { c2 \mark \default d } \new Staff { \mark 4 c2 \mark \default d }",
        InC + "C3 Half, D3 Half mark 5\n" + InC + "C3 Half mark 4, D3 Half mark 5")]
    [TestCase(
        "\\new Staff { c2 \\mark 2 d }\n\\new Staff { c2 \\mark \\default d }",
        @"2:17: another \mark is at the same time, on line 1: all staves of a score share one")]
    [TestCase(
        "\\new Staff { c2 \\mark 2 \\grace d8 d2 }\n\\new Staff { c2 \\mark 2 d }",
        @"2:17: there is another \mark here, and grace notes come after one of them: write it"
            + @" only once, in one staff")]
    public void EveryStaffMayHaveMarks(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff { c1 \segnoMark \default d e \segnoMark \default } \new Staff { c1"
            + @" \segnoMark \default d \segnoMark \default e }",
        InC + "C3 Whole Segno(1), D3 Whole, E3 Whole Segno(3)\n" + InC
            + "C3 Whole Segno(1), D3 Whole Segno(2), E3 Whole")]
    [TestCase(
        "\\new Staff { c1 \\segnoMark 1 d }\n\\new Staff { c1 \\codaMark 1 d }",
        @"2:17: another \segnoMark is at the same time, on line 1: there is only one sign at a"
            + @" time")]
    [TestCase(
        "\\new Staff { c1 \\segnoMark 1 \\grace d8 d1 }\n\\new Staff { c1 \\segnoMark 1 d }",
        @"2:17: there is another \segnoMark here, and grace notes come after one of them: write"
            + @" it only once, in one staff")]
    [TestCase(
        "\\new Staff { c1 \\textEndMark \"a\" }\n\\new Staff { c1 \\textEndMark \"a\" }",
        @"2:17: another \textEndMark is at the same time, on line 1: write all words in one of"
            + @" them")]
    public void SegnosAndCodasAreCountedTogether(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase("\\new Staff { \\textMark \"a\" \\clef treble c1 }", InC + "C3 Whole from 'a'")]
    [TestCase(
        "\\new Staff { c1 \\textMark \"a\" d }\n\\new Staff { c1 \\textMark \"a\" d }",
        @"2:17: another \textMark is at the same time, on line 1: write all words in one of them")]
    public void WordsAtTheStartOfAScore(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private static readonly TestCaseData[] BarsOfAnRAreThoseOfTheScoreCases =
    {
        new TestCaseData(
            @"\new Staff { R1*7/4 } \new Staff { \time 3/4 c2. \time 4/4 c1 }",
            "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour + " pickup: None, - Bar3_Quarter,"
                + " - Bar4_Quarter\nclef: Clef::TREBLE, " + CMajor + " " + ThreeFour
                + " pickup: None, C3 Half., C3 Whole in 4/4"),
        new TestCaseData(
            @"\new Staff { \partial 4 R4 c1 }",
            "1:36: an R rests for whole bars, like R1 in 4/4: write r for any other rest"),
        new TestCaseData(
            @"\new Staff { \partial 4 r4 R1 }",
            InC.Replace("pickup: None,", "pickup: Some(Length::new(Duration::Quarter, 0)),")
                + "- Quarter, - Bar4_Quarter"),
    };

    [TestCaseSource(nameof(BarsOfAnRAreThoseOfTheScoreCases))]
    public void BarsOfAnRAreThoseOfTheScore(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private static readonly TestCaseData[] StavesOfAPianoAreAmongTheOthersCases =
    {
        new TestCaseData(
            @"\new PianoStaff << \new Staff { c1 } \new Staff { d1 } >>",
            InC + "C3 Whole\n" + InC + "D3 Whole\npiano from 0 to 1"),
        new TestCaseData(
            @"\new Staff { c1 } \new PianoStaff << \new Staff { d1 } \new Staff { e1 } >> \new"
                + @" Staff { f1 } \new PianoStaff << \new Staff { g1 } >>",
            InC + "C3 Whole\n" + InC + "D3 Whole\n" + InC + "E3 Whole\n" + InC + "F3 Whole\n" + InC
                + "G3 Whole\npiano from 1 to 2\npiano from 4 to 4"),
        new TestCaseData(
            @"\new Staff { c2. } \new PianoStaff << \new Staff { \time 3/4 d2. } >>",
            InC.Replace("beats: 4", "beats: 3") + "C3 Half.\n"
                + InC.Replace("beats: 4", "beats: 3")
                + "D3 Half.\npiano from 1 to 1"),
        new TestCaseData(
            @"\new PianoStaff << >>",
            "1:31: mismatched input '>>' expecting {STAFF_TIMES, SIGN_LOOK, MARK_LOOK, CHORD_LOOK,"
                + @" LANGUAGE, '\new', DRUMS, '\context', SET_INSTRUMENT, SET_NAME, "
                + ScoreSettings),
        new TestCaseData(
            @"\new PianoStaff { c1 }",
            "1:30: mismatched input 'c' expecting {STAFF_TIMES, SIGN_LOOK, MARK_LOOK, CHORD_LOOK,"
                + " '<<', LANGUAGE, SET_INSTRUMENT, SET_NAME, " + ScoreSettings),
        new TestCaseData(
            @"\new PianoStaff << \new PianoStaff << \new Staff { c1 } >> >>",
            "1:36: mismatched input 'PianoStaff' expecting {'Staff', 'DrumStaff',"
                + " 'RhythmicStaff', 'Dynamics', 'TabStaff'}"),
        new TestCaseData(
            @"\new GrandStaff << \new Staff { c1 } \new Staff { d1 } >>",
            InC + "C3 Whole\n" + InC + "D3 Whole\ngrand staff from 0 to 1"),
        new TestCaseData(
            @"\new Voices << \new Staff { c1 } >>",
            @"1:17: \new Voices is not supported: use \new Staff { },"
                + @" \new DrumStaff \drummode { } for drums, \new RhythmicStaff { } where only"
                + @" the rhythm counts, \new TabStaff { } for the frets of a guitar,"
                + @" \new PianoStaff << >> with"
                + @" the staves of a piano, \new ChoirStaff << >> or \new StaffGroup << >>"
                + @" with those of singers or other players, \new ChordNames \chordmode { }"
                + @" over a staff, \new FretBoards { } for where the fingers of its chords go,"
                + @" \new FiguredBass \figuremode { } under one, or \new Dynamics { }"
                + " between two staves"),
    };

    [TestCaseSource(nameof(StavesOfAPianoAreAmongTheOthersCases))]
    public void StavesOfAPianoAreAmongTheOthers(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // A bracket goes around staves, pianos and the chord names over them
    [TestCase(
        @"\new Staff { c1 } \new ChoirStaff << \new Staff { d1 } \new Staff { e1 } >>",
        InC + "C3 Whole\n" + InC + "D3 Whole\n" + InC + "E3 Whole\nchoir from 1 to 2")]
    [TestCase(
        @"\new StaffGroup << \new Staff { c1 } \new PianoStaff << \new Staff { d1 } \new Staff {"
            + @" e1 } >> >> \new ChoirStaff << \new Staff { f1 } >>",
        InC + "C3 Whole\n" + InC + "D3 Whole\n" + InC + "E3 Whole\n" + InC
            + "F3 Whole\npiano from 1 to 2\ngroup from 0 to 2\nchoir from 3 to 3")]
    [TestCase(
        @"\new ChoirStaff << \new Staff { c1 } \addlyrics { la } \chords { c1 } \new Staff { d1 }"
            + " >>",
        InC + "C3 Whole sings 'la'\n" + InC
            + "D3 Whole\nchords over 1: <C4 E4 G4> Whole C\nchoir from 0 to 1")]
    [TestCase(
        @"\chords { c1 } \new StaffGroup << \new Staff { c1 } >>",
        InC + "C3 Whole\nchords over 0: <C4 E4 G4> Whole C\ngroup from 0 to 0")]
    [TestCase(
        @"\chords { c1 } \new StaffGroup << \chords { c1 } \new Staff { c1 } >>",
        InC + "C3 Whole\nchords over 0: <C4 E4 G4> Whole C\nchords over 0: <C4 E4 G4> Whole C"
            + "\ngroup from 0 to 0")]
    [TestCase(
        @"\new ChoirStaff << \new Staff { c1 } \chords { c1 } >> \new Staff { c1 }",
        InC + "C3 Whole\n" + InC + "C3 Whole\nchords over 1: <C4 E4 G4> Whole C"
            + "\nchoir from 0 to 0")]
    // A group inside another one comes after it
    [TestCase(
        @"\new StaffGroup << \new Staff { c1 } \new ChoirStaff << \new Staff { d1 } >> >>",
        InC + "C3 Whole\n" + InC + "D3 Whole\ngroup from 0 to 1\nchoir from 1 to 1")]
    [TestCase(
        @"\new ChoirStaff << \new StaffGroup << \new PianoStaff << \new Staff { c1 } >> >> >>"
            + @" \new StaffGroup << \new Staff { d1 } >>",
        InC + "C3 Whole\n" + InC + "D3 Whole\npiano from 0 to 0\nchoir from 0 to 0\ngroup from 0"
            + " to 0\ngroup from 1 to 1")]
    public void GroupsHaveStavesAndPianos(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string OneStaff = @" << \new Staff { c1 } >>";

    private const string InQuotes = "words are between quotes,"
        + " like \"Little Waltz\" or \"Violin\"";

    [TestCase(
        @"\header { title = ""Little Waltz"" composer = ""Zoë Żółć"" }" + OneStaff,
        "title 'Little Waltz', composer 'Zoë Żółć', Staff")]
    [TestCase(
        "\\header{composer=\"Anna\" % a\n%{ } %} title=\"} {\"}" + OneStaff,
        "title '} {', composer 'Anna', Staff")]
    [TestCase(@"\header { }" + OneStaff, "Staff")]
    [TestCase(
        @"<< \new Staff \with { instrumentName = ""Violin"" shortInstrumentName = ""Vln."" } {"
            + @" c1 } \new Staff = ""low"" \with { shortInstrumentName = ""Vc."" } { c1 } >>",
        "Staff, full 'Violin', short 'Vln.', Staff, short 'Vc.'")]
    [TestCase(
        @"<< \new PianoStaff \with { instrumentName = ""Piano"" } << \new Staff \with { } { c1 }"
            + @" >> >>",
        "Staff, PianoStaff, full 'Piano'")]
    [TestCase(
        @"<< \new ChoirStaff \with { instrumentName = ""Choir"" shortInstrumentName = ""Ch."" } <<"
            + @" \new Staff { c1 } >> >>",
        "Staff, StaffGroup, full 'Choir', short 'Ch.'")]
    [TestCase(
        @"\header { title = ""A"" composer = ""B"" title = ""C"" }" + OneStaff,
        @"1:46: title given twice in one \header, first on line 1")]
    [TestCase(
        @"\header { tagline = ""M"" copyright = ""©"" opus = ""K"" piece = ""J"" arranger = ""I"""
            + @" meter = ""H"" composer = ""G"" instrument = ""F"" poet = ""E"" subsubtitle = ""D"""
            + @" subtitle = ""C"" title = ""B"" dedication = ""A"" }" + OneStaff,
        "dedication 'A', title 'B', subtitle 'C', subsubtitle 'D', poet 'E', instrument 'F',"
            + " composer 'G', meter 'H', arranger 'I', piece 'J', opus 'K', copyright '©',"
            + " tagline 'M', Staff")]
    [TestCase(
        @"\header { subTitle = ""A"" }" + OneStaff,
        @"1:19: 'subTitle' is not supported in a \header: use dedication, title, subtitle,"
            + " subsubtitle, poet, instrument, composer, meter, arranger, piece, opus, copyright or"
            + " tagline")]
    [TestCase(
        @"\header { opus = 1 }" + OneStaff,
        "1:19: opus needs words between quotes, as in opus = \"Op. 1\"")]
    [TestCase(
        @"\header { opus }" + OneStaff,
        @"1:19: opus needs words between quotes, as in opus = ""Op. 1""")]
    [TestCase(
        @"\header { title }" + OneStaff,
        @"1:19: title needs words between quotes, as in title = ""Little Waltz""")]
    [TestCase(
        @"\header { composer = }" + OneStaff,
        @"1:19: composer needs words between quotes, as in composer = ""Anna Example""")]
    [TestCase(@"\header { title = Waltz }" + OneStaff, "1:27: " + InQuotes)]
    [TestCase(
        @"\header { title = \markup { Waltz } }" + OneStaff,
        @"1:19: title needs words between quotes, as in title = ""Little Waltz""")]
    [TestCase(
        @"\header { title = "" "" }" + OneStaff,
        @"1:27: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\header { title = ""A }" + OneStaff,
        @"1:27: these words never end: close them with "" on the same line")]
    [TestCase(
        @"<< \header { title = ""A"" } \new Staff { c1 } >>",
        @"1:12: a \header comes before the << of its score, as in score waltz \header { title ="
            + @" ""Little Waltz"" } << >>")]
    [TestCase(
        @"<< \new Staff \with { instrumentname = ""A"" } { c1 } >>",
        @"1:31: 'instrumentname' is not supported in a \with: only instrumentName,"
            + @" shortInstrumentName, midiInstrument, drumStyleTable,"
            + " stringTunings, minimumFret, restrainOpenStrings,"
            + " fingeringOrientations, stringNumberOrientations, strokeFingerOrientations,"
            + @" doubleSlurs, suggestAccidentals, connectArpeggios, \consists Span_arpeggio_engraver,"
            + @" systemStartDelimiter, \remove System_start_delimiter_engraver,"
            + @" \override StaffSymbol.line-count, \RemoveEmptyStaves, \RemoveAllEmptyStaves and"
            + @" \omit or \hide are")]
    [TestCase(@"<< \new Staff \with { instrumentName = Violin } { c1 } >>", "1:48: " + InQuotes)]
    [TestCase(
        @"<< \new Staff \with { instrumentName = ""A"" instrumentName = ""B"" } { c1 } >>",
        @"1:52: instrumentName given twice in one \with, first on line 1")]
    public void HeadingsAndNames(string score, string expected)
    {
        Assert.That(TranslateHeadings(score), Is.EqualTo(expected));
    }

    private const string RightStaff = @"\new Staff = ""right"" ";

    private const string LeftStaff = @" \new Staff = ""left"" { s1 }";

    private const string EmptyStaff = "\n" + InC + "s Whole";

    private const string WriteThis = "write this ";

    private const string NotAfterAChange = " in the music of the staff that it is for,"
        + " not after a \\change Staff";

    [TestCase(
        RightStaff + @"{ c'4 \change Staff = ""left"" c d \change Staff = ""right"" e' }"
            + LeftStaff,
        InC + "C4 Quarter, to staff 1 C3 Quarter, D3 Quarter, to staff 0 E4 Quarter" + EmptyStaff)]
    [TestCase(
        RightStaff + @"{ \change Staff = ""left"" << { c2 \change Staff = ""right"" c' } \\ { e4"
            + @" f g2 } >> }" + LeftStaff,
        InC + "to staff 1 C3 Half with {to staff 1 E3 Quarter, F3 Quarter, G3 Half},"
            + " to staff 0 C4 Half" + EmptyStaff)]
    [TestCase(
        RightStaff + @"{ << { c'4 \change Staff = ""left"" c } \\ { e'2 } >> c'2 }" + LeftStaff,
        InC + "C4 Quarter with {E4 Half}, to staff 1 C3 Quarter, to staff 0 C4 Half" + EmptyStaff)]
    // Names are for all staves, also without a piano, and also for those that come later
    [TestCase(
        @"\new PianoStaff << " + RightStaff + @"{ \change Staff = ""low"" c1 } >> \new Staff ="
            + @" ""low"" { c1 }",
        InC + "to staff 1 C3 Whole\n" + InC + "C3 Whole\npiano from 0 to 0")]
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = ""middle"" c }" + LeftStaff,
        @"1:55: no staff is called ""middle"": name it in the same score,"
            + @" as in \new Staff = ""middle"" { }")]
    [TestCase(
        RightStaff + "{ c1 } " + RightStaff + "{ c1 }",
        @"1:53: the staff on line 1 is ""right"" already: each needs a name of its own")]
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = 1 c }" + LeftStaff,
        @"1:55: the name of a staff is between quotes, as in \change Staff = ""left""")]
    [TestCase(
        RightStaff + @"{ c'1 \change Staff = ""left"" }" + LeftStaff,
        @"1:39: nothing is played after this \change: a note or rest must follow")]
    [TestCase(
        RightStaff + @"{ << { c'2 \change Staff = ""left"" } \\ { e'2 } >> c'2 }" + LeftStaff,
        @"1:44: nothing is played after this \change: a note or rest must follow")]
    // What a staff has only one of is written in its own music
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = ""left"" \key d \major c }" + LeftStaff,
        "1:62: " + WriteThis + @"\key" + NotAfterAChange)]
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = ""left"" \clef alto c }" + LeftStaff,
        "1:62: " + WriteThis + @"\clef" + NotAfterAChange)]
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = ""left"" \ottava 1 c }" + LeftStaff,
        "1:62: " + WriteThis + @"\ottava" + NotAfterAChange)]
    [TestCase(
        RightStaff + @"{ c'2 \change Staff = ""left"" c\sustainOn }" + LeftStaff,
        "1:63: " + WriteThis + @"\sustainOn" + NotAfterAChange)]
    [TestCase(
        RightStaff + @"{ << { c'2 } \\ { \change Staff = ""left"" c2 \clef alto } >> c'2 }"
            + LeftStaff,
        @"1:77: write this \clef after the >>: the voice changes staves")]
    [TestCase(
        RightStaff + @"{ c'2~ \change Staff = ""left"" c' }" + LeftStaff,
        "1:38: a ~ cannot go to a note on another staff: use a slur ( )")]
    [TestCase(
        RightStaff + @"{ c'2~ \change Staff = ""right"" c' }" + LeftStaff,
        InC + "C4 Half~, to staff 0 C4 Half" + EmptyStaff)]
    public void MusicThatGoesToAnotherStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Each staff changes its own key and clef, and the first may be in the settings only once
    [TestCase(
        @"\new Staff { \time 4/4 c2 \key d \major d } \new Staff { c1 }",
        InC + "C3 Half, D3 Half in D major\n" + InC + "C3 Whole")]
    [TestCase(
        @"\new Staff { \key c \major \relative { \key d \major c1 } }",
        @"1:51: another \key starts at the same time, on line 1: a staff has one at a time")]
    // Inside \transpose it is another key
    [TestCase(
        @"\new Staff { \key c \major \transpose c d { \key c \major c1 } }",
        @"1:56: another \key starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"\new Staff { \time 4/4 c2 \clef bass d } \new Staff { c1 }",
        InC + "C3 Half, D3 Half in Bass\n" + InC + "C3 Whole")]
    [TestCase(
        @"\new Staff { \clef bass \relative { \clef alto c1 } }",
        "clef: Clef::BASS, " + CMajor + " " + FourFour + " C3 Whole in Alto")]
    public void EachStaffChangesItsOwnKeyAndClef(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // One in any staff is for all of them, also for the bar checks of the staves before it
    private static readonly TestCaseData[] TimeInAnyStaffIsForAllOfThemCases =
    {
        new TestCaseData(
            @"\new Staff { c1 | d2. | e } \new Staff { \time 4/4 c1 \time 3/4 d1. }",
            InC + "C3 Whole, D3 Half., E3 Half.\n" + InC + "C3 Whole, D3 Whole. in 3/4"),
        new TestCaseData(
            @"\new Staff { c1 \time 3/4 d2. } \new Staff { c1 \time 3/4 d2. }",
            InC + "C3 Whole, D3 Half. in 3/4\n" + InC + "C3 Whole, D3 Half. in 3/4"),
        new TestCaseData(
            @"\new Staff { c1 | d | } \new Staff { c1 \time 3/4 d2. }",
            "1:32: bar check failed: this | comes 1/4 into a 3/4 bar"),
        new TestCaseData(
            "\\new Staff { c1 \\time 3/4 d2. }\n\\new Staff { c1 \\time 2/4 d2 }",
            @"2:17: another \time starts at the same time, on line 1: all staves of a score"
                + @" share one"),
        // After a pickup the first whole bar may have another time, but not the pickup itself
        new TestCaseData(
            @"\new Staff { \time 4/4 \partial 4 c4 \time 3/4 d2. | }",
            InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))")
                + "C3 Quarter, D3 Half. in 3/4"),
        new TestCaseData(
            @"\new Staff { \time 4/4 \partial 4 c8 \time 3/4 d }",
            @"1:49: a \time must come at the start of a bar: this one comes 14/16 into a 4/4 bar"),
        // One at the start is what the staves start with
        new TestCaseData(
            @"\new Staff { c4 d | e2 } \new Staff { \relative { \time 2/4 c1 } }",
            InC.Replace("beats: 4", "beats: 2") + "C3 Quarter, D3 Quarter, E3 Half\n"
                + InC.Replace("beats: 4", "beats: 2") + "C3 Whole in 2/4"),
        new TestCaseData(
            @"\new Staff { \time 4/4 \relative { \time 3/4 c2. } }",
            @"1:47: another \time starts at the same time, on line 1: all staves of a score"
                + @" share one"),
        // A pickup is a bar of its own
        new TestCaseData(
            @"\new Staff { \partial 4 c4 \break d1 }",
            InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))")
                + "C3 Quarter //, D3 Whole"),
        new TestCaseData(
            @"\new Staff { \clef treble \numericTimeSignature \key c \major \partial 4 c4 }",
            InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))") + "numbers C3 Quarter"),
        // What a \with leaves out is left out from the first note on
        new TestCaseData(
            @"\new Staff \with { \omit TimeSignature \hide Clef } { \undo \hide Staff.Clef c1 }",
            InC + "Omitted TimeSignature FromHere Hidden Clef FromHere Hidden Clef UntilHere"
                + " C3 Whole"),
        new TestCaseData(
            @"\new Staff \with { \omit Stem } { c1 }",
            @"1:31: '\omit Stem' is not supported in a \with: only Clef, KeySignature,"
                + @" KeyCancellation, TimeSignature and BarLine are, as in \omit Clef; for other"
                + " signs write it in the music"),
        new TestCaseData(
            @"\new PianoStaff \with { \omit Clef } << \new Staff { c1 } \new Staff { c1 } >>",
            @"1:36: \omit Clef is for a single staff: write it in the \with of that one"),
        new TestCaseData(
            @"\new Staff { \accidentalStyle modern \clef treble c1 }",
            InC + "accidentals Modern C3 Whole"),
        // Every staff may ask for the same barline, or only one of them
        new TestCaseData(
            @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \bar ""||"" d }",
            InC + "C3 Whole then Double\n" + InC + "C3 Whole then Double, D3 Whole"),
        new TestCaseData(
            @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \bar ""|."" }",
            @"1:56: another \bar is at the same time, on line 1: all staves of a score share one"),
        // The other staff may be at its end, before the repeat
        new TestCaseData(
            @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \repeat volta 2 { c1 } }",
            @"1:28: there is a repeat sign here already, in place of this \bar"),
    };

    [TestCaseSource(nameof(TimeInAnyStaffIsForAllOfThemCases))]
    public void TimeInAnyStaffIsForAllOfThem(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string Missing =
        @" has no such \repeat volta at the same time: write the same ones in every staff, or in only"
        + " one of them, which is enough";

    // A repeat in one staff must be in all, at the same time, as the staves go back together
    [TestCase(
        @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c4 d \repeat volta 2 { e f } }",
        InC + "C3 Half, |: D3 Half :| 2\n" + InC + "C3 Quarter, D3 Quarter, |: E3 Quarter,"
            + " F3 Quarter :| 2")]
    // A staff that has nothing left to play needs none
    [TestCase(
        @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c2 }",
        InC + "C3 Half, |: D3 Half :| 2\n" + InC + "C3 Half")]
    [TestCase(
        @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c2 \repeat volta 3 { d } }",
        "1:28: staff 2" + Missing)]
    [TestCase(
        @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { \repeat volta 2 { c2 d } }",
        "1:28: staff 2" + Missing)]
    [TestCase(
        @"\new Staff { \repeat volta 2 { \repeat volta 2 { c1 } } } \new Staff { \repeat volta 2"
            + @" { c1 } }",
        "1:25: staff 2" + Missing)]
    [TestCase(
        @"\new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { e1 } } } \new Staff {"
            + @" \repeat volta 2 { c1 d1 } r1 }",
        "1:25: staff 2" + Missing)]
    [TestCase(
        @"\new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { \time 3/4 e2. } } } \new"
            + @" Staff { \repeat volta 2 { c1 } \alternative { { d1 } { e2. } } }",
        @"1:72: a \time at the start of an ending must be in every staff: staff 2 has none there")]
    public void RepeatsAreTheSameInAllStaves(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [Test]
    public void FractionHasNoSpacesInIt()
    {
        Assert.That(TranslateStaff(@"\time 3 / 4 d4"), Is.EqualTo("1:33: '/'" + NotInMusic));
    }
}
