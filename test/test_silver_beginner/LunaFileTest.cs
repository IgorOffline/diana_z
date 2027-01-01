using NUnit.Framework;

/// <summary>Whole files: music that is used by its name, and the modules in luna/module</summary>
[TestFixture]
public class LunaFileTest : LunaTranslatorTest
{
    [TestCase(
        "music loop { d1 }",
        """
        use diana_music::{Accidental, Duration, Event, Length, Letter, Pitch};

        pub fn _loop() -> Vec<Event> {
            vec![
                Event::note(Pitch::new(Letter::D, Accidental::Natural, 3), Length::new(Duration::Whole, 0)),
            ]
        }

        """)]
    // A comment can also be outside of the music
    [TestCase(
        "% a {\nmusic a %{ b %} { d }\nmusic a { d } %", "3:1: 'a' already defined on line 2")]
    [TestCase("%{ music a { d }", "1:1: this %{ comment never ends: close it with %}")]
    [TestCase("music a { d }\nmusic a { d }", "2:1: 'a' already defined on line 1")]
    [TestCase("main", "1:1: extraneous input 'main' expecting {<EOF>, 'music', 'score', LANGUAGE, STORE_SHAPE, VARIABLE}")]
    [TestCase(
        @"score s << \new Staff { d4 r } >>",
        """
        use diana_music::{Accidental, Clef, Duration, Event, Heading, Instrument, InstrumentName, Key, Length, Letter, Mode, Pitch, Score, Staff, StaffKind, Time, WhenEmpty};

        pub type NamedScore = (&'static str, fn() -> Score);

        pub const SCORES: &[NamedScore] = &[
            ("s", s),
        ];

        pub fn s() -> Score {
            Score {
                heading: Heading::default(),
                staves: vec![
                    Staff {
                        name: InstrumentName::default(),
                        kind: StaffKind::Usual,
                        when_empty: WhenEmpty::Kept,
                        instrument: Instrument::AcousticGrand,
                        clef: Clef::TREBLE,
                        key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
                        time: Time { beats: 4, beat: Duration::Quarter, groups: &[] },
                        pickup: None,
                        verses_over: 0,
                        starts_at: None,
                        events: vec![
                            Event::note(Pitch::new(Letter::D, Accidental::Natural, 3), Length::new(Duration::Quarter, 0)),
                            Event::rest(Length::new(Duration::Quarter, 0)),
                        ],
                    },
                ],
                pianos: Vec::new(),
                groups: Vec::new(),
                chord_lines: Vec::new(),
                figure_lines: Vec::new(),
            }
        }

        """)]
    public void WholeFiles(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    [TestCase(
        @"score s << \new Staff { d2 e } \new Staff { d e } >>",
        "1:45: 'd' needs a length, like d4" + NoLength)]
    [TestCase("music a { d2 e }\nmusic b { d e }", "2:11: 'd' needs a length, like d4" + NoLength)]
    public void LengthIsNotCarriedOverIntoTheNextStaffOrMusicBlock(string file, string expected)
    {
        Assert.That(TranslateFile(file), Is.EqualTo(expected));
    }

    // Every score can be found by its name, in the order of the file, and music is not in the list
    [Test]
    public void TableOfScores()
    {
        string rust = TranslateFile(
            "score b << \\new Staff { c1 } >>\nmusic a { d1 }\n"
                + "score loop << \\new Staff { e1 } >>");
        Assert.That(
            rust,
            Does.Contain(
                "pub const SCORES: &[NamedScore] = &[\n"
                    + "    (\"b\", b),\n    (\"loop\", _loop),\n];\n"));
    }

    // \mel is read as if its music were written there, but with lengths of its own
    private static readonly TestCaseData[] MusicUsedByItsNameCases =
    {
        new TestCaseData(
            @"music mel { c4 d } music x { d8 \mel e }",
            "D3 Eighth, C3 Quarter, D3 Quarter, E3 Eighth"),
        new TestCaseData(
            @"music mel { c4 d } music x { d8 \mel 2 e }",
            "D3 Eighth, C3 Quarter, D3 Quarter, D3 Half, E3 Half"),
        new TestCaseData(
            @"music slow_part { c4 d } music mel { \slow_part e2 } music x { \mel \slow_part }",
            "C3 Quarter, D3 Quarter, E3 Half, C3 Quarter, D3 Quarter"),
        new TestCaseData(
            @"music mel { c4 } music x { s1*2 \mel d }",
            "1:38: 'd' needs a length, like d4: the one before it has a *, which is not repeated"),
        new TestCaseData(
            @"music mel { c4 d } music x { \mel e }",
            "1:35: 'e' needs a length, like e4" + NoLength),
        // Octaves go by what is around it, unless the music has a \relative of its own
        new TestCaseData(
            @"music mel { c4 d } music x { \relative c'' { g4 \mel a } }",
            "G4 Quarter, C5 Quarter, D5 Quarter, A4 Quarter"),
        new TestCaseData(
            @"music mel { \relative c'' { c4 d } } music x { \relative c' { g4 \mel a } }",
            "G3 Quarter, C5 Quarter, D5 Quarter, A3 Quarter"),
        new TestCaseData(
            @"music mel { c4 g' } music x { \relative c' { \mel \mel } }",
            "C4 Quarter, G4 Quarter, C5 Quarter, G5 Quarter"),
        new TestCaseData(
            @"music mel { c4 g' } music x { \fixed c' \mel \transpose c d \mel \relative c' \mel"
                + @" }",
            "C4 Quarter, G5 Quarter, D3 Quarter, A4 Quarter, C4 Quarter, G4 Quarter"),
        // After it a q or a length alone repeats its last chord or note
        new TestCaseData(
            @"music mel { <c e>4 } music x { \mel q2 }", "<C3 E3> Quarter, <C3 E3> Half"),
        // In place of { ... }
        new TestCaseData(
            @"music mel { c8 d e } music x { \tuplet 3/2 \mel \repeat unfold 2 \mel }",
            "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, C3 Eighth, D3 Eighth, E3 Eighth, C3 Eighth,"
                + " D3 Eighth, E3 Eighth"),
        new TestCaseData(
            @"music mel { c1 } music x { \repeat volta 2 \mel \alternative { \mel { d1 } } }",
            "|: C3 Whole, [1/2 C3 Whole ], [2/2 D3 Whole ]"),
        new TestCaseData(
            @"music mel { c8 d } music x { \grace \mel c4 }", "{C3 Eighth, D3 Eighth} C3 Quarter"),
        new TestCaseData(
            @"music xa { c''4 } music xb { e'4 } music x { << \xa \\ \xb >> }",
            "C5 Quarter with {E4 Quarter}"),
        new TestCaseData(
            @"music mel { \clef bass \time 3/4 c2. } score s << \new Staff \mel \new Staff {"
                + @" \mel } >>",
            InC.Replace("beats: 4", "beats: 3") + "C3 Half. in Bass in 3/4\n"
                + InC.Replace("beats: 4", "beats: 3") + "C3 Half. in Bass in 3/4"),
    };

    [TestCaseSource(nameof(MusicUsedByItsNameCases))]
    public void MusicUsedByItsName(string file, string expected)
    {
        Assert.That(TranslateLastBlock(file), Is.EqualTo(expected));
    }

    private const string UnusableName =
        " cannot be used by its name, which must be of letters, with single '_' between them,"
        + " like"
        + @" \slow_part";

    // Which names there are, and where they can be used
    [TestCase(@"music mel { c4 \mel }", "1:16: music 'mel' cannot be used inside itself")]
    [TestCase(
        "music x { \\mel }\nmusic mel { c4 }",
        "1:11: music 'mel' is defined only later, on line 2: it must come before what uses it")]
    [TestCase(@"music mel { c4 } music x { \melody }", @"1:28: '\melody'" + NotInMusic)]
    [TestCase(
        @"score s << \new Staff { c1 } >> music x { \s }",
        "1:43: 's' is a score: only music can be used by its name")]
    // \tune2 is \tune and then the length 2
    [TestCase(@"music tune { c4 } music x { \tune2 }", "C3 Quarter, C3 Half")]
    [TestCase(
        @"music tune { c4 } music tune2 { d4 } music x { \tune2 }",
        "1:48: music 'tune2'" + UnusableName)]
    [TestCase(
        @"music slow__part { c4 } music x { \slow__part }",
        "1:35: music 'slow__part'" + UnusableName)]
    [TestCase(
        @"music mel { c4 d } music x { \mel\p e4 }",
        @"1:34: a \p belongs to a note: write it inside of \mel")]
    [TestCase(
        @"music mel { c4 d } music x { c4^\mel }",
        @"1:32: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
            + @" c4^\fermata or c4^(")]
    public void NamesOfMusic(string file, string expected)
    {
        Assert.That(TranslateLastBlock(file), Is.EqualTo(expected));
    }

    // Music that is fine on its own, but not in every place
    [TestCase(
        @"music mel { c1 | d } score s << \new Staff { \time 3/4 \mel } >>",
        @"1:16: bar check failed: this | comes 1/4 into a 3/4 bar (where 's' uses \mel)")]
    [TestCase(
        @"music mel { \tuplet 3/2 { c8 d e } } music x { \tuplet 3/2 { \tuplet 3/2 { \mel } } }",
        @"1:13: this \tuplet is inside two others: only one around it is supported (where 'x'"
            + @" uses \mel)")]
    [TestCase(
        @"music mel { << { c1 } \\ { e1 } >> } music x { << \mel \\ { c1 } >> }",
        @"1:13: one of these voices is another \voiceTwo at the same time as the \voiceTwo of the"
            + @" staff: write the voices of the staff as \new Voice, and that one with"
            + @" \voiceFour (where 'x' uses"
            + @" \mel)")]
    [TestCase(
        "music mel { c1 }\nscore s << \\new Staff { \\mel \\time 3/4 d2 | } >>",
        "2:43: bar check failed: this | comes 2/4 into a 3/4 bar")]
    public void NamedMusicInPlacesWhereItDoesNotFit(string file, string expected)
    {
        Assert.That(TranslateLastBlock(file), Is.EqualTo(expected));
    }

    private const string InThree =
        "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental: Accidental::Natural,"
        + " mode:"
        + " Mode::Major }, time: Time { beats: 3, beat: Duration::Quarter, groups: &[] }, pickup:"
        + " Some(Length::new(Duration::Quarter, 0)), ";

    // Music may be only for other music to use, such as settings: it is checked where it is used
    [TestCase(
        "music common { \\key d \\major \\time 3/4 \\partial 4 }\nmusic mel { c4 | d2. | }\n"
            + @"score s << \new Staff { \common \mel } \new Staff { c4 | d2. } >>",
        InThree + "C3 Quarter in D major in 3/4, D3 Half.\n" + InThree + "C3 Quarter, D3 Half.")]
    [TestCase(
        @"music common { \time 3/4 } score s << \new Staff { \common \partial 4 c4 | d2. | } >>",
        InThree + "C3 Quarter in 3/4, D3 Half.")]
    [TestCase(
        @"music mel { \time 3/4 \partial 4 c4 | d2. | } score s << \new Staff \mel >>",
        InThree + "C3 Quarter in 3/4, D3 Half.")]
    [TestCase(
        @"music common { \key c \major } music x { \transpose c d { \common c1 } }",
        "D3 Whole in D major")]
    [TestCase(@"music mel { c4( d } music x { \mel e2) }", "C3 Quarter(, D3 Quarter, E3 Half)")]
    [TestCase(@"music mel { c4~ } music x { \mel c2 }", "C3 Quarter~, C3 Half")]
    [TestCase(@"music mel { 8 d } music x { c4 \mel }", "C3 Quarter, C3 Eighth, D3 Eighth")]
    [TestCase(
        @"music x { c1 } music common { \key d \major } music mel { \common }",
        @"1:31: nothing is played after this \key: a note or rest must follow (where 'mel' uses"
            + @" \common)")]
    [TestCase(
        @"music x { c1 } music common { \key d \major } music mel { \common d1 }",
        "D3 Whole in D major")]
    [TestCase(
        @"music common { \key d \major }",
        @"1:16: nothing is played after this \key: a note or rest must follow")]
    [TestCase(
        @"music mel { c4( d } music x { \mel e2 }",
        "1:15: this slur never ends: a later note needs a ), like d4( e) (where 'x' uses \\mel)")]
    [TestCase(
        @"music mel { c4 d | } music x { \mel e2 }",
        @"1:18: bar check failed: this | comes 2/4 into a 4/4 bar (where 'x' uses \mel)")]
    [TestCase(
        @"music xa { \repeat unfold 9999 { c1 } } music xb { \xa \xa \xa } music x { \xb \xb }",
        "1:76: this music is too long: it may last 20000 whole notes, with repeats")]
    public void NamedMusicWithSettings(string file, string expected)
    {
        Assert.That(TranslateLastBlock(file), Is.EqualTo(expected));
    }

    // A \partial can be anywhere before the first note or rest
    [TestCase(@"music x { \partial 4 c4 | d1 | }", "C3 Quarter, D3 Whole")]
    [TestCase(
        @"music x { \relative { \key d \major \partial 4 c4 } | d1 | }",
        "C3 Quarter in D major, D3 Whole")]
    [TestCase(@"music x { \partial 4 c4 \partial 4 d }", "C3 Quarter, D3 Quarter up to Quarter")]
    [TestCase(
        @"music common { \partial 4 } score s << \new Staff { \partial 4 \common c4 } >>",
        @"1:16: \partial given twice in one staff, first on line 1 (where 's' uses \common)")]
    [TestCase(
        @"music x { \partial 1 c1 }",
        @"1:11: a \partial must be shorter than a bar, which is 4/4 here")]
    [TestCase(
        @"music x { \tuplet 3/2 { \partial 4 c8 d e } }",
        @"1:25: a \partial goes before the \tuplet")]
    [TestCase(
        @"music x { << { c4 \partial 4 c4 } \\ { c2 } >> }",
        @"1:19: a \partial goes before the << of the voices, or right at their start"
        + @" or at that of a \repeat volta 2 { } in them")]
    public void PartialBeforeTheFirstNote(string file, string expected)
    {
        Assert.That(TranslateLastBlock(file), Is.EqualTo(expected));
    }

    [TestCase(
        "d_major",
        "D3 Quarter, E3 Quarter, F#3 Quarter, G3 Quarter, A3 Quarter, B3 Quarter, C#4 Quarter")]
    // Dots, a tie across the bar and relative octaves
    [TestCase(
        "rhythm",
        "D3 Quarter. at 72 Quarter, E3 Eighth, F#3 Half~, F#3 Quarter, G3 Quarter, A3 Quarter,"
            + " B3 Quarter, C#4 Whole")]
    public void ModulesInLunaModuleMeanExactlyWhatTheyShould(string module, string expected)
    {
        Assert.That(TranslateModule(module), Is.EqualTo(expected));
    }

    // Two repeats, with a new page in the middle of the second one, which only the right hand asks
    // for
    [Test]
    public void MinuetModule()
    {
        Assert.That(
            TranslateScoreModule("minuet"),
            Is.EqualTo(
                "clef: Clef::TREBLE, key: Key { letter: Letter::G,"
                    + " accidental: Accidental::Natural, mode: Mode::Major },"
                    + " time: Time { beats: 3, beat: Duration::Quarter, groups: &[] }, pickup: None,"
                    + " |: D5 Quarter at 120 Quarter, G4 Eighth, A4 Eighth, B4 Eighth,"
                    + " C5 Eighth, D5 Quarter, G4 Quarter, G4 Quarter, E5 Quarter Mordent,"
                    + " C5 Eighth, D5 Eighth, E5 Eighth, F#5 Eighth, G5 Quarter, G4 Quarter,"
                    + " G4 Quarter, C5 Quarter ShortTrill, D5 Eighth, C5 Eighth, B4 Eighth,"
                    + " A4 Eighth, B4 Quarter, C5 Eighth, B4 Eighth, A4 Eighth, G4 Eighth,"
                    + " F#4 Quarter, G4 Eighth, A4 Eighth, B4 Eighth, G4 Eighth,"
                    + " A4 Half. Mordent //, D5 Quarter, G4 Eighth, A4 Eighth, B4 Eighth,"
                    + " C5 Eighth, D5 Quarter, G4 Quarter, G4 Quarter, E5 Quarter Mordent,"
                    + " C5 Eighth, D5 Eighth, E5 Eighth, F#5 Eighth, G5 Quarter, G4 Quarter,"
                    + " G4 Quarter, C5 Quarter ShortTrill, D5 Eighth, C5 Eighth, B4 Eighth,"
                    + " A4 Eighth, B4 Quarter, C5 Eighth, B4 Eighth, A4 Eighth, G4 Eighth,"
                    + " A4 Quarter, B4 Eighth, A4 Eighth, G4 Eighth, F#4 Eighth,"
                    + " G4 Half. // :| 2, |: B5 Quarter, G5 Eighth, A5 Eighth, B5 Eighth,"
                    + " G5 Eighth, A5 Quarter, D5 Eighth, E5 Eighth, F#5 Eighth, D5 Eighth,"
                    + " G5 Quarter, E5 Eighth, F#5 Eighth, G5 Eighth, D5 Eighth, C#5 Quarter,"
                    + " B4 Eighth, C#5 Eighth, A4 Quarter, A4 Eighth, B4 Eighth, C#5 Eighth,"
                    + " D5 Eighth, E5 Eighth, F#5 Eighth, G5 Quarter, F#5 Quarter, E5 Quarter,"
                    + " F#5 Quarter, A4 Quarter, C#5 Quarter Trill, D5 Half. // page,"
                    + " D5 Quarter, G4 Eighth, F#4 Eighth, G4 Quarter, E5 Quarter, G4 Eighth,"
                    + " F#4 Eighth, G4 Quarter, D5 Quarter, C5 Quarter, B4 Quarter, A4 Eighth,"
                    + " G4 Eighth, F#4 Eighth, G4 Eighth, A4 Quarter, D4 Eighth, E4 Eighth,"
                    + " F#4 Eighth, G4 Eighth, A4 Eighth, B4 Eighth, C5 Quarter, B4 Quarter,"
                    + " A4 Quarter, B4 Eighth, D5 Eighth, G4 Quarter, F#4 Quarter Trill,"
                    + " G4 Half. :| 2\nclef: Clef::BASS, key: Key { letter: Letter::G,"
                    + " accidental: Accidental::Natural, mode: Mode::Major },"
                    + " time: Time { beats: 3, beat: Duration::Quarter, groups: &[] }, pickup: None,"
                    + " |: <G3 B3 D4> Half, A3 Quarter, B3 Half., C4 Half., B3 Half., A3 Half.,"
                    + " G3 Half., D4 Quarter, B3 Quarter, G3 Quarter, D4 Quarter, D3 Eighth,"
                    + " C4 Eighth, B3 Eighth, A3 Eighth, B3 Half, A3 Quarter, G3 Quarter,"
                    + " B3 Quarter, G3 Quarter, C4 Half., B3 Quarter, C4 Eighth, B3 Eighth,"
                    + " A3 Eighth, G3 Eighth, A3 Half, F#3 Quarter, G3 Half, B3 Quarter,"
                    + " C4 Quarter, D4 Quarter, D3 Quarter, G3 Half, G2 Quarter :| 2,"
                    + " |: G3 Half., F#3 Half., E3 Quarter, G3 Quarter, E3 Quarter, A3 Half,"
                    + " A2 Quarter, A3 Half., B3 Quarter, D4 Quarter, C#4 Quarter, D4 Quarter,"
                    + " F#3 Quarter, A3 Quarter, D4 Quarter, D3 Quarter, C4 Quarter, B3 Half,"
                    + " B3 Quarter, C4 Half, C4 Quarter, B3 Quarter, A3 Quarter, G3 Quarter,"
                    + " D4 Half, - Quarter, D3 Half., E3 Quarter, G3 Quarter, F#3 Quarter,"
                    + " G3 Quarter, B2 Quarter, D3 Quarter, G3 Quarter, D3 Quarter,"
                    + " G2 Quarter :| 2"));
    }
}
