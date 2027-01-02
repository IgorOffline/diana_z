using System;
using System.IO;
using NUnit.Framework;

/// <summary>
/// The glyphs of articulations, tremolos, grace notes, titles, the picker, braces and brackets
/// </summary>
public partial class FontTest
{
    // An articulation is on the side of the head where the stem is not: under c, and over g
    [TestCase("-.", "articStaccato")]
    [TestCase("-!", "articStaccatissimo")]
    [TestCase("--", "articTenuto")]
    [TestCase("-_", "articTenutoStaccato")]
    [TestCase("->", "articAccent")]
    [TestCase("-^", "articMarcato")]
    public void ArticulationIsUnderALowNote(string mark, string glyph)
    {
        Assert.That(GlyphsOf("c4" + mark), Is.EqualTo(glyph + "Below noteQuarterUp"));
    }

    [TestCase("-.", "articStaccato")]
    [TestCase("-!", "articStaccatissimo")]
    [TestCase("--", "articTenuto")]
    [TestCase("-_", "articTenutoStaccato")]
    [TestCase("->", "articAccent")]
    [TestCase("-^", "articMarcato")]
    public void ArticulationIsOverAHighNote(string mark, string glyph)
    {
        Assert.That(GlyphsOf("g4" + mark), Is.EqualTo(glyph + "Above noteQuarterDown"));
    }

    [TestCase(@"c4\fermata", "noteQuarterUp fermataAbove")]
    [TestCase(@"c4\shortfermata", "noteQuarterUp fermataShortAbove")]
    [TestCase(@"c4\longfermata", "noteQuarterUp fermataLongAbove")]
    [TestCase(@"c4\verylongfermata", "noteQuarterUp fermataVeryLongAbove")]
    [TestCase(@"c4_\shortfermata", "noteQuarterUp fermataShortBelow")]
    [TestCase(@"c4_\longfermata", "noteQuarterUp fermataLongBelow")]
    [TestCase(@"c4_\verylongfermata", "noteQuarterUp fermataVeryLongBelow")]
    [TestCase(@"c4\unaCorda", "noteQuarterUp u n a c o r d")]
    [TestCase(@"c4\sostenutoOn", "noteQuarterUp S o s t period P e d")]
    [TestCase(@"c4\cresc d\!", "noteQuarterUp noteQuarterDown c r e s period")]
    [TestCase(@"c4\decresc d\!", "noteQuarterUp noteQuarterDown d e c r s period")]
    [TestCase(@"\dimTextDecr c4\> d\!", "noteQuarterUp noteQuarterDown d e c r period")]
    [TestCase(@"c4\dim d\!", "noteQuarterUp noteQuarterDown d i m period")]
    [TestCase(@"c4\sustainOn", "noteQuarterUp keyboardPedalPed")]
    [TestCase(
        @"c4\sustainOn d\sustainOff",
        "noteQuarterUp noteQuarterDown keyboardPedalPed keyboardPedalUp")]
    [TestCase(@"c4 \breathe", "noteQuarterUp breathMarkComma")]
    [TestCase(@"c4 \caesura", "noteQuarterUp caesura")]
    [TestCase(
        @"\ottava 1 c'4 \ottava 2 c''4 \ottava 3 c'''4",
        "noteQuarterUp ottava quindicesima ventiduesima")]
    [TestCase(
        "c4-0-1-2-3-4-5",
        "noteQuarterUp fingering0 fingering1 fingering2 fingering3 fingering4 fingering5")]
    public void ArticulationsAndOtherSigns_Glyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // A tremolo is up to four lines; its note is drawn in parts
    [TestCase("c4:8 r", "noteheadBlack tremolo1 restQuarter")]
    [TestCase("c4:16 r", "noteheadBlack tremolo2 restQuarter")]
    [TestCase("c4:32 r", "noteheadBlack tremolo3 restQuarter")]
    [TestCase("c4:64 r", "noteheadBlack tremolo4 restQuarter")]
    [TestCase(@"c4\downbow", "noteQuarterUp stringsDownBow")]
    // The dynamics in words are one glyph when there is such a one, and one for each letter if not
    [TestCase(@"c4^\markup \dynamic sfz", "noteQuarterUp dynamicSforzato")]
    [TestCase(@"c4^\markup \dynamic mnrs", "noteQuarterUp dynamicMezzo dynamicNiente"
        + " dynamicRinforzando dynamicSforzando")]
    [TestCase(@"c4\upbow", "noteQuarterUp stringsUpBow")]
    [TestCase(@"c4_\fermata_\downbow", "noteQuarterUp fermataBelow stringsDownBowTurned")]
    [TestCase(@"c4_\upbow", "noteQuarterUp stringsUpBowTurned")]
    [TestCase(
        "c4^.^-^>^!",
        "noteQuarterUp articStaccatoAbove articTenutoAbove articAccentAbove"
            + " articStaccatissimoAbove")]
    [TestCase(
        @"c4\prall\mordent\turn\reverseturn\trill",
        "noteQuarterUp ornamentShortTrill ornamentMordent ornamentTurn ornamentTurnInverted"
            + " ornamentTrill")]
    [TestCase(
        @"c4\prallprall\prallmordent\upprall\downprall\prallup\pralldown\lineprall",
        "noteQuarterUp ornamentTremblement ornamentPrecompTrillWithMordent"
            + " ornamentPrecompSlideTrillDAnglebert ornamentPrecompMordentUpperPrefix"
            + " ornamentPrecompTrillSuffixDandrieu ornamentPrecompTrillLowerSuffix"
            + " ornamentPrecompAppoggTrill")]
    [TestCase(
        @"c4\upmordent\downmordent\slashturn\haydnturn",
        "noteQuarterUp ornamentPrecompSlideTrillBach ornamentPrecompInvertedMordentUpperPrefix"
            + " ornamentTurnSlash ornamentHaydn")]
    [TestCase(@"c4\bachschleifer", "ornamentSchleifer noteQuarterUp")]
    [TestCase(@"c1\startTrillSpan c1\stopTrillSpan", "noteWhole ornamentTrill wiggleTrill")]
    [TestCase(
        @"c4\open\stopped\snappizzicato\flageolet",
        "noteQuarterUp brassMuteOpen brassMuteClosed pluckedSnapPizzicatoAbove stringsHarmonic")]
    public void TremoloIsUpToFourLines(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\acciaccatura cis8 d4",
        "accidentalSharp noteheadBlack flag8thUp graceNoteSlashStemUp noteQuarterDown")]
    [TestCase(
        @"<< { r4 } \\ { \slashedGrace d8 c4 } >>",
        "restQuarter noteheadBlack flag8thDown graceNoteSlashStemDown noteQuarterDown")]
    [TestCase(
        @"\afterGrace c4 { cis16. }",
        "noteQuarterUp accidentalSharp noteheadBlack augmentationDot flag16thUp")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { c1 } { c1 } }",
        "noteWhole repeatDot one period two")]
    public void GraceNotesAreTheSameGlyphs(string notes, string expected)
    {
        Assert.That(GlyphsOf(notes), Is.EqualTo(expected));
    }

    // Titles are bold, and have accents too; the numbers of bars are plain
    [Test]
    public void TitlesAreBold()
    {
        Assert.That(
            Answer("titled(\"Żółć: Frédéric’s Вальс\", " + music.Part("c1") + ")"),
            Is.EqualTo("drawn"));
    }

    [Test]
    public void PickerOffersWholeNotesToSixteenthsAndTheirRests()
    {
        Assert.That(
            Answer("picked(&Symbol::NOTES)"),
            Is.EqualTo("noteWhole noteHalfUp noteQuarterUp note8thUp note16thUp"));
    }

    // The brace is the last to be drawn
    [Test]
    public void LelandHasTheBraceOfAPiano_LelandDrawsAPiano()
    {
        Assert.That(
            Answer("drawn_for_piano(" + music.Part("r1") + ")"),
            Is.EqualTo("fClef timeSigCommon restWhole brace"));
    }

    // The five is the number of the bar that the second line starts with
    [Test]
    public void LelandHasTheSignsOfPercentRepeats()
    {
        Assert.That(
            GlyphsOf(
                @"\repeat percent 2 { c1 } \repeat percent 2 { d1 e } \repeat percent 2 { r2 }"),
            Is.EqualTo("noteWhole repeat1Bar repeat2Bars restHalf repeatBarSlash five"));
    }

    [Test]
    public void LelandHasTheBracketOfAGroup()
    {
        string score = music.Score(
            @"\new ChoirStaff << \new Staff { \clef bass r1 } \new Staff { \clef bass r1 } >>");

        Assert.That(
            Answer("drawn_score(" + score + ")"),
            Is.EqualTo("fClef timeSigCommon restWhole bracketTop bracketBottom"));
    }

    [Test]
    public void LelandHasTheBraceOfAPiano_TheRestsOfThePicker()
    {
        Assert.That(
            Answer("picked(&Symbol::RESTS)"),
            Is.EqualTo("restWholeLegerLine restHalfLegerLine restQuarter rest8th rest16th"));
    }

    /// <summary>What is drawn after the clef and the time signature that every line starts with
    /// </summary>
    private string GlyphsOf(string notes)
    {
        const string Start = "fClef timeSigCommon ";
        string glyphs = AllGlyphsOf(notes);
        return glyphs.StartsWith(Start) ? glyphs.Substring(Start.Length) : glyphs;
    }

    private string AllGlyphsOf(string notes)
    {
        return Answer("drawn(" + music.Part(notes) + ")");
    }

    /// <summary>Whether Edwin has the words, first with its bold letters and then with the others
    /// </summary>
    private string IsDrawn(string words)
    {
        string notes = "\\tempo \"" + words + "\" c4^\"" + words + "\"";
        return Answer("is_drawn(" + music.Part(notes) + ")");
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates =
        {
            "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi",
            "body/diana_skrifa", SkrifaLine()
        };
        return music.Ask("font", crates, Rust, questions);
    }

    // The version of skrifa that Diana itself uses, as its Cargo.toml has it
    private static string SkrifaLine()
    {
        string manifest = Path.Combine(Project.Root, "body", "diana_skrifa", "Cargo.toml");
        foreach (string line in File.ReadAllLines(manifest))
        {
            if (line.StartsWith("skrifa = ")) return line;
        }
        throw new Exception("diana_skrifa does not use skrifa");
    }

    private const string Rust = """
        use diana_glyph_spi::{GlyphSource, Outline};
        use diana_music::*;
        use skrifa::MetadataProvider;

        /// A real font, but the path of a glyph is only its name, so the SVG says what was drawn
        struct NamedFont {
            shapes: Box<dyn GlyphSource>,
            font: skrifa::FontRef<'static>,
        }

        impl GlyphSource for NamedFont {
            fn outline(&self, character: char) -> Option<Outline> {
                let outline = self.shapes.outline(character)?;
                let glyph = self.font.charmap().map(character)?;
                let name = self.font.glyph_names().get(glyph)?;
                Some(Outline { svg_path: format!("<{name}>"), bounds: outline.bounds })
            }

            fn advance(&self, character: char) -> Option<f32> {
                self.shapes.advance(character)
            }

            fn units_per_em(&self) -> f32 {
                self.shapes.units_per_em()
            }
        }

        fn named(bytes: &'static [u8]) -> Box<dyn GlyphSource> {
            Box::new(NamedFont {
                shapes: diana_skrifa::SkrifaFont::load(bytes).expect("it is a font"),
                font: skrifa::FontRef::new(bytes).expect("it is a font"),
            })
        }

        fn engraver() -> diana_gfx::Engraver {
            let fonts = diana_gfx::FontGroup {
                music: named(diana_gfx::LELAND_OTF),
                text: named(diana_gfx::EDWIN_ROMAN_OTF),
                bold_text: named(diana_gfx::EDWIN_BOLD_OTF),
                italic_text: named(diana_gfx::EDWIN_ITALIC_OTF),
                bold_italic_text: named(diana_gfx::EDWIN_BOLD_ITALIC_OTF),
            };
            diana_gfx::Engraver::new(fonts, 96.0)
        }

        /// The names of the glyphs in the order they are drawn, each only the first time
        fn names(svg: &str) -> String {
            let mut names: Vec<&str> = Vec::new();
            for part in svg.split("\"<").skip(1) {
                let name = part.split('>').next().unwrap();
                if !names.contains(&name) {
                    names.push(name);
                }
            }
            names.join(" ")
        }

        fn drawn(events: &[Event]) -> String {
            drawn_with(events, 1, Vec::new())
        }

        /// The same music on two staves of a piano
        fn drawn_for_piano(events: &[Event]) -> String {
            let piano = PianoStaff { first: 0, last: 1, name: InstrumentName::default(), sign: GroupSign::Brace, stays_together: true };
            drawn_with(events, 2, vec![piano])
        }

        fn drawn_score(score: &Score) -> String {
            match engraver().score(&rastral(), score) {
                Some(drawing) => names(&drawing.svg),
                None => "a glyph is missing".to_string(),
            }
        }

        fn drawn_with(events: &[Event], count: usize, pianos: Vec<PianoStaff>) -> String {
            match engraver().score(&rastral(), &score_of(events, count, pianos)) {
                Some(drawing) => names(&drawing.svg),
                None => "a glyph is missing".to_string(),
            }
        }

        fn score_of(events: &[Event], count: usize, pianos: Vec<PianoStaff>) -> Score {
            let staff = Staff {
                name: InstrumentName::default(),
                kind: StaffKind::Usual,
                when_empty: WhenEmpty::Kept,
                instrument: Instrument::AcousticGrand,
                clef: Clef::BASS,
                key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
                time: Time { beats: 4, beat: Duration::Quarter, groups: &[] },
                pickup: None,
                verses_over: 0,
                starts_at: None,
                size: 0,
                events: events.to_vec(),
            };
            Score {
                heading: Heading::default(),
                staves: vec![staff; count],
                pianos,
                groups: Vec::new(),
                chord_lines: Vec::new(),
                figure_lines: Vec::new(),
                staff_distances: Vec::new(),
                lyrics_places: Vec::new(),
                spacing: NoteSpacing::USUAL,
            }
        }

        fn rastral() -> diana_rastral_spi::Rastral {
            diana_rastral_spi::Rastral {
                staff_height_mm: 7.0,
                line_count: 5,
                line_thickness_mm: 0.15,
            }
        }

        /// Whether the fonts have a title and composer with these letters
        fn titled(words: &str, events: &[Event]) -> String {
            let mut score = score_of(events, 1, Vec::new());
            score.heading.title = Some(words.to_string());
            score.heading.composer = Some(words.to_string());
            match engraver().score(&rastral(), &score) {
                Some(_) => "drawn".to_string(),
                None => "a glyph is missing".to_string(),
            }
        }

        /// Whether the fonts have all of it, when its glyphs are too many to name
        fn is_drawn(events: &[Event]) -> bool {
            drawn(events) != "a glyph is missing"
        }

        fn picked(symbols: &[Symbol]) -> String {
            let Some(svgs) = engraver().symbol_svgs(symbols) else {
                return "a glyph is missing".to_string();
            };
            let mut all = String::new();
            for symbol in symbols {
                all += &svgs[symbol];
            }
            names(&all)
        }
        """;
}
