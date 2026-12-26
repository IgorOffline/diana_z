#:include common/LunaMusic.cs

// Whether Leland, the real music font, has every glyph that Luna's music and the picker need, and
// Edwin, the real text font, every letter that Luna's words may have, and whether it is the right
// one: the font has a name for each, such as accidentalSharp;
// the other drawing tests have a font of their own, where every glyph is the same box

using System;
using System.Collections.Generic;
using System.IO;

const string Missing = "a glyph is missing";

List<string> names = new List<string>();
List<string> expected = new List<string>();
List<string> questions = new List<string>();

// Each duration as Luna writes it, and what the font calls it
string[] durations = { "1", "2", "4", "8", "16", "32", "64", "128" };
string[] fontDurations = { "Whole", "Half", "Quarter", "8th", "16th", "32nd", "64th", "128th" };
for (int i = 0; i < durations.Length; i++)
{
    string duration = durations[i];
    string note = "note" + fontDurations[i];
    string rest = " rest" + fontDurations[i];
    // Notes with their stems up and down; a whole one has none
    bool hasStem = duration != "1";
    Draws("c" + duration + " r", note + (hasStem ? "Up" : "") + rest);
    Draws("g" + duration + " r", note + (hasStem ? "Down" : "") + rest);
    // The stem of a chord is a line, so only its heads and flag are glyphs
    string head = "notehead" + (i < 2 ? fontDurations[i] : "Black");
    bool hasFlag = i > 2;
    string flag = " flag" + fontDurations[i];
    Draws("<b, d>" + duration + " r", head + (hasFlag ? flag + "Up" : "") + rest);
    Draws("<g b>" + duration + " r", head + (hasFlag ? flag + "Down" : "") + rest);
    // Every beat of a tempo mark that Luna accepts
    if (duration == "64" || duration == "128") continue;
    string beat = " metNote" + fontDurations[i] + (hasStem ? "Up" : "");
    Draws(@"\tempo " + duration + " = 123 c4", "noteQuarterUp" + beat + " tuplet1 tuplet2 tuplet3");
}
// A double whole one needs a longer bar
DrawsLine(@"\time 4/2 c\breve r", "fClef timeSig4 timeSig2 noteDoubleWhole restDoubleWhole");
DrawsLine(@"\time 4/2 <b, d>\breve", "fClef timeSig4 timeSig2 noteheadDoubleWhole");
Draws(@"\tempo \breve = 123 c4", "noteQuarterUp metNoteDoubleWhole tuplet1 tuplet2 tuplet3");
Draws("c4. r8", "noteQuarterUp augmentationDot rest8th");
Draws(@"\tuplet 3/2 { c4 d e }", "noteQuarterUp noteQuarterDown tuplet3");
Draws(@"\tuplet 5/4 { c4 d e c d }", "noteQuarterUp noteQuarterDown tuplet5");

// The other digits of tempo marks, and a dot
Draws(@"\tempo 4. = 456 c4",
    "noteQuarterUp metNoteQuarterUp metAugmentationDot tuplet4 tuplet5 tuplet6");
Draws(@"\tempo 4 = 789 c4 \tempo 4 = 100 c",
    "noteQuarterUp metNoteQuarterUp tuplet7 tuplet8 tuplet9 tuplet1 tuplet0");
// Luna refuses these two only because their glyphs are missing: once the font has them, Luna can
// accept them
Ask("a tempo mark with a 64th", Missing,
    "drawn(&[Event::rest(Length::new(Duration::Quarter, 0))"
    + ".with_tempo(Tempo::new(Length::new(Duration::SixtyFourth, 0), 90))])");
Ask("a tempo mark with a 128th", Missing,
    "drawn(&[Event::rest(Length::new(Duration::Quarter, 0))"
    + ".with_tempo(Tempo::new(Length::new(Duration::HundredTwentyEighth, 0), 90))])");

// The words of a tempo mark, and the parentheses around what is after them
Draws(@"\tempo ""Più 2"" 4 = 100 c4",
    "noteQuarterUp P i ugrave two parenleft metNoteQuarterUp tuplet1 tuplet0 parenright");
DrawsLine(@"c1 \segnoMark 1", "fClef timeSigCommon noteWhole segno");
DrawsLine(@"c1 \codaMark 1", "fClef timeSigCommon noteWhole coda");
DrawsLine(@"c1 \segnoMark 3", "fClef timeSigCommon noteWhole segno three");
DrawsLine(@"\textMark ""Più"" c1", "fClef timeSigCommon noteWhole P i ugrave");
DrawsLine(@"c1 \textEndMark ""Più""", "fClef timeSigCommon noteWhole P i ugrave");
Draws(@"\mark 5 c4", "noteQuarterUp E");
Draws(@"\mark ""Più"" c4", "noteQuarterUp P i ugrave");
Draws(@"c4^""Più""", "noteQuarterUp P i ugrave");
// Every character that Luna accepts in words, see isDrawable in MusicReader.java
Letters(' ', '~');
Letters('\u00A1', '\u017F');
Letters('\u0400', '\u045F');
Words("\u2013\u2014\u2018\u2019\u201A\u201C\u201D\u201E\u2026");
// Which it could not say if it were not so
Ask("words at a note that Edwin does not have", Missing,
    "drawn(&[Event::rest(Length::new(Duration::Quarter, 0)).with_text_over(\"\u65E5\")])");
Ask("words that Edwin does not have", Missing,
    "drawn(&[Event::rest(Length::new(Duration::Quarter, 0)).with_tempo_words(\"\u65E5\")])");

// An s is no glyph at all
DrawsLine("s4 c4", "fClef timeSigCommon noteQuarterUp");

// Time signatures: the two with a sign of their own, and every digit in the others
DrawsLine(@"\time 4/4 c4", "fClef timeSigCommon noteQuarterUp");
DrawsLine(@"\time 2/2 c4", "fClef timeSigCutCommon noteQuarterUp");
DrawsLine(@"\time 3/4 c4", "fClef timeSig3 timeSig4 noteQuarterUp");
DrawsLine(@"\time 5/8 c4", "fClef timeSig5 timeSig8 noteQuarterUp");
DrawsLine(@"\time 6/16 c4", "fClef timeSig6 timeSig1 noteQuarterUp");
DrawsLine(@"\time 7/32 c8", "fClef timeSig7 timeSig3 timeSig2 note8thUp");
DrawsLine(@"\time 9/64 c8", "fClef timeSig9 timeSig6 timeSig4 note8thUp");
DrawsLine(@"\time 10/1 c4", "fClef timeSig1 timeSig0 noteQuarterUp");

DrawsLine(@"\numericTimeSignature \time 4/4 c4", "fClef timeSig4 noteQuarterUp");
DrawsLine(@"\numericTimeSignature \time 2/2 c4", "fClef timeSig2 noteQuarterUp");

// Clefs are small where they change, and in full size on the next line, which bar 5 starts with its
// number
Draws(@"c1 \clef treble c c c c", "noteWhole gClefChange gClef five");
Draws(@"c1 \clef treble c \clef alto c c c", "noteWhole gClefChange cClefChange cClef five");
Draws(@"c1 \clef treble c \clef tenor c c c", "noteWhole gClefChange cClefChange cClef five");
Draws(@"c1 \clef treble c \clef bass c c c", "noteWhole gClefChange fClefChange five");

// The number at a clef
DrawsLine(@"\clef ""bass_8"" c1", "fClef clef8 timeSigCommon noteWhole");
DrawsLine(@"\clef ""bass^15"" c1", "fClef clef15 timeSigCommon noteWhole");

// Every accidental, also after a double one, and those of the keys
Draws("cis4 c ces", "accidentalSharp noteQuarterUp accidentalNatural accidentalFlat");
Draws("cisis4 cis", "accidentalDoubleSharp noteQuarterUp accidentalNaturalSharp");
Draws("ceses4 ces", "accidentalDoubleFlat noteQuarterUp accidentalNaturalFlat");
Draws("c?4", "accidentalParensLeft accidentalNatural accidentalParensRight noteQuarterUp");
// The rest for a whole bar is a whole one, or the longest that fits
Draws("R1", "restWhole");
DrawsLine(@"\time 6/1 R1*6", "fClef timeSig6 timeSig1 restLonga");
DrawsLine(@"\time 9/1 R1*9", "fClef timeSig9 timeSig1 restMaxima");
DrawsLine(@"\time 9/4 R1*9/4", "fClef timeSig9 timeSig4 restDoubleWhole");
DrawsLine(@"\time 7/4 R1*7/4", "fClef timeSig7 timeSig4 restWhole");
DrawsLine(@"\time 1/8 R8", "fClef timeSig1 timeSig8 restWhole");
DrawsLine(@"\key cis \major cis1", "fClef accidentalSharp timeSigCommon noteWhole");
DrawsLine(@"\key gis \major cis1",
    "fClef accidentalSharp accidentalDoubleSharp timeSigCommon noteWhole");
DrawsLine(@"\key fes \major ces1",
    "fClef accidentalFlat accidentalDoubleFlat timeSigCommon noteWhole");
// There is no sign for a triple sharp
Ask("a key with triple sharps", Missing, "drawn(" + LunaMusic.Part(@"\key disis \major r1") + ")");
DrawsLine(@"\key ces \major ces1 \key c \major c",
    "fClef accidentalFlat timeSigCommon noteWhole accidentalNatural");

// Each dynamic is one glyph; p and f have longer names than the others
Draws(@"c4\ppp", "noteQuarterUp dynamicPPP");
Draws(@"c4\pp", "noteQuarterUp dynamicPP");
Draws(@"c4\p", "noteQuarterUp dynamicPiano");
Draws(@"c4\mp", "noteQuarterUp dynamicMP");
Draws(@"c4\mf", "noteQuarterUp dynamicMF");
Draws(@"c4\f", "noteQuarterUp dynamicForte");
Draws(@"c4\ff", "noteQuarterUp dynamicFF");
Draws(@"c4\fff", "noteQuarterUp dynamicFFF");
Draws(@"c4\ppppp", "noteQuarterUp dynamicPPPPP");
Draws(@"c4\pppp", "noteQuarterUp dynamicPPPP");
Draws(@"c4\ffff", "noteQuarterUp dynamicFFFF");
Draws(@"c4\fffff", "noteQuarterUp dynamicFFFFF");
Draws(@"c4\sf", "noteQuarterUp dynamicSforzando1");
Draws(@"c4\sfz", "noteQuarterUp dynamicSforzato");
Draws(@"c4\fz", "noteQuarterUp dynamicForzando");
Draws(@"c4\rfz", "noteQuarterUp dynamicRinforzando2");
Draws(@"c4\fp", "noteQuarterUp dynamicFortePiano");
Draws(@"c4\sfp", "noteQuarterUp dynamicSforzandoPiano");

Articulation("-.", "articStaccato");
Articulation("-!", "articStaccatissimo");
Articulation("--", "articTenuto");
Articulation("-_", "articTenutoStaccato");
Articulation("->", "articAccent");
Articulation("-^", "articMarcato");
Draws(@"c4\fermata", "noteQuarterUp fermataAbove");
Draws(@"c4\shortfermata", "noteQuarterUp fermataShortAbove");
Draws(@"c4\longfermata", "noteQuarterUp fermataLongAbove");
Draws(@"c4\verylongfermata", "noteQuarterUp fermataVeryLongAbove");
Draws(@"c4_\shortfermata", "noteQuarterUp fermataShortBelow");
Draws(@"c4_\longfermata", "noteQuarterUp fermataLongBelow");
Draws(@"c4_\verylongfermata", "noteQuarterUp fermataVeryLongBelow");
Draws(@"c4\unaCorda", "noteQuarterUp u n a c o r d");
Draws(@"c4\sostenutoOn", "noteQuarterUp S o s t period P e d");
Draws(@"c4\cresc d\!", "noteQuarterUp noteQuarterDown c r e s period");
Draws(@"c4\decresc d\!", "noteQuarterUp noteQuarterDown d e c r s period");
Draws(@"c4\dim d\!", "noteQuarterUp noteQuarterDown d i m period");
Draws(@"c4\sustainOn", "noteQuarterUp keyboardPedalPed");
Draws(@"c4\sustainOn d\sustainOff",
    "noteQuarterUp noteQuarterDown keyboardPedalPed keyboardPedalUp");
Draws(@"c4 \breathe", "noteQuarterUp breathMarkComma");
Draws(@"c4 \caesura", "noteQuarterUp caesura");
Draws(@"\ottava 1 c'4 \ottava 2 c''4 \ottava 3 c'''4",
    "noteQuarterUp ottava quindicesima ventiduesima");
Draws("c4-0-1-2-3-4-5",
    "noteQuarterUp fingering0 fingering1 fingering2 fingering3 fingering4 fingering5");
// A tremolo is up to four lines; its note is drawn in parts
Draws("c4:8 r", "noteheadBlack tremolo1 restQuarter");
Draws("c4:16 r", "noteheadBlack tremolo2 restQuarter");
Draws("c4:32 r", "noteheadBlack tremolo3 restQuarter");
Draws("c4:64 r", "noteheadBlack tremolo4 restQuarter");
Draws(@"c4\downbow", "noteQuarterUp stringsDownBow");
Draws(@"c4\upbow", "noteQuarterUp stringsUpBow");
Draws(@"c4_\fermata_\downbow", "noteQuarterUp fermataBelow stringsDownBowTurned");
Draws(@"c4_\upbow", "noteQuarterUp stringsUpBowTurned");
Draws("c4^.^-^>^!", "noteQuarterUp articStaccatoAbove articTenutoAbove"
    + " articAccentAbove articStaccatissimoAbove");
Draws(@"c4\prall\mordent\turn\reverseturn\trill",
    "noteQuarterUp ornamentShortTrill ornamentMordent ornamentTurn ornamentTurnInverted"
    + " ornamentTrill");
Draws(@"c4\prallprall\prallmordent\upprall\downprall\prallup\pralldown\lineprall",
    "noteQuarterUp ornamentTremblement ornamentPrecompTrillWithMordent"
    + " ornamentPrecompSlideTrillDAnglebert ornamentPrecompMordentUpperPrefix"
    + " ornamentPrecompTrillSuffixDandrieu ornamentPrecompTrillLowerSuffix"
    + " ornamentPrecompAppoggTrill");
Draws(@"c4\upmordent\downmordent\slashturn\haydnturn",
    "noteQuarterUp ornamentPrecompSlideTrillBach ornamentPrecompInvertedMordentUpperPrefix"
    + " ornamentTurnSlash ornamentHaydn");
Draws(@"c1\startTrillSpan c1\stopTrillSpan",
    "noteWhole ornamentTrill wiggleTrill");
Draws(@"c4\open\stopped\snappizzicato\flageolet",
    "noteQuarterUp brassMuteOpen brassMuteClosed pluckedSnapPizzicatoAbove stringsHarmonic");
// Grace notes are the same glyphs, but smaller
Draws(@"\acciaccatura cis8 d4",
    "accidentalSharp noteheadBlack flag8thUp graceNoteSlashStemUp noteQuarterDown");
Draws(@"<< { r4 } \\ { \slashedGrace d8 c4 } >>",
    "restQuarter noteheadBlack flag8thDown graceNoteSlashStemDown noteQuarterDown");
Draws(@"\afterGrace c4 { cis16. }",
    "noteQuarterUp accidentalSharp noteheadBlack augmentationDot flag16thUp");
Draws(@"\repeat volta 2 { c1 } \alternative { { c1 } { c1 } }",
    "noteWhole repeatDot tuplet1 metAugmentationDot tuplet2");

// Titles are bold, and have accents too; the numbers of bars are plain
Ask("a title", "drawn",
    "titled(\"Żółć: Frédéric’s Вальс\", " + LunaMusic.Part("c1") + ")");
// The picker offers whole notes to sixteenths and their rests; its long rests have a line of their
// own, as there is no staff
Ask("the notes of the picker", "noteWhole noteHalfUp noteQuarterUp note8thUp note16thUp",
    "picked(&Symbol::NOTES)");
// The brace is the last to be drawn
Ask("Leland draws a piano", "fClef timeSigCommon restWhole brace",
    "drawn_for_piano(" + LunaMusic.Part("r1") + ")");
Ask("the rests of the picker",
    "restWholeLegerLine restHalfLegerLine restQuarter rest8th rest16th",
    "picked(&Symbol::RESTS)");

string[] crates =
{
    "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi", "body/diana_skrifa",
    SkrifaLine()
};
const string Rust = """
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
        diana_gfx::Engraver::new(diana_gfx::Fonts {
            music: named(diana_gfx::LELAND_OTF),
            text: named(diana_gfx::EDWIN_ROMAN_OTF),
            bold_text: named(diana_gfx::EDWIN_BOLD_OTF),
            italic_text: named(diana_gfx::EDWIN_ITALIC_OTF),
        })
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
        let piano = PianoStaff { first: 0, last: 1, name: InstrumentName::default() };
        drawn_with(events, 2, vec![piano])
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
            clef: Clef::BASS,
            key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
            time: Time { beats: 4, beat: Duration::Quarter },
            pickup: None,
            events: events.to_vec(),
        };
        Score { title: None, composer: None, staves: vec![staff; count], pianos }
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
        score.title = Some(words.to_string());
        score.composer = Some(words.to_string());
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
string[] answers = LunaMusic.Ask("font", crates, Rust, questions.ToArray());
for (int i = 0; i < answers.Length; i++) Check.Equal(names[i], expected[i], answers[i]);

return Check.Result();

// What is drawn after the clef and the time signature that every line here starts with
void Draws(string notes, string glyphs)
{
    DrawsLine(notes, "fClef timeSigCommon " + glyphs);
}

void DrawsLine(string notes, string glyphs)
{
    Ask("Leland draws " + notes, glyphs, "drawn(" + LunaMusic.Part(notes) + ")");
}

// It is on the side of the head where the stem is not: under c, and over g
void Articulation(string mark, string glyph)
{
    Draws("c4" + mark, glyph + "Below noteQuarterUp");
    Draws("g4" + mark, glyph + "Above noteQuarterDown");
}

// All from the first to the last, but not what Luna refuses: a quote, a backslash and a hyphen that
// is not seen
void Letters(char first, char last)
{
    string words = "";
    for (char letter = first; letter <= last; letter++)
    {
        if (letter != '"' && letter != '\\' && letter != '\u00AD') words += letter;
    }
    Words(words);
}

void Words(string words)
{
    // First with the bold letters and then with the others
    string music = LunaMusic.Part("\\tempo \"" + words + "\" c4^\"" + words + "\"");
    Ask("Edwin draws " + words, "true", "is_drawn(" + music + ")");
}

// They are all asked together at the end, in one Rust program
void Ask(string name, string answer, string question)
{
    names.Add(name);
    expected.Add(answer);
    questions.Add(question);
}

// The version of skrifa that Diana itself uses, as its Cargo.toml has it
string SkrifaLine()
{
    string manifest = Path.Combine(Project.Root, "body", "diana_skrifa", "Cargo.toml");
    foreach (string line in File.ReadAllLines(manifest))
    {
        if (line.StartsWith("skrifa = ")) return line;
    }
    throw new Exception("diana_skrifa does not use skrifa");
}
