#:include common/LunaMusic.cs

// Whether Leland, the real music font, has every glyph that Luna's music and the picker need, and
// whether it is the right one: the font has a name for each, such as accidentalSharp;
// the other drawing tests have a font of their own, where every glyph is the same box

using System;
using System.Collections.Generic;
using System.IO;

const string Missing = "a glyph is missing";

List<string> names = new List<string>();
List<string> expected = new List<string>();
List<string> questions = new List<string>();

// Each duration as Luna writes it, and what the font calls it
string[] durations = { "1", "2", "4", "8", "16", "32", "64" };
string[] fontDurations = { "Whole", "Half", "Quarter", "8th", "16th", "32nd", "64th" };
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
    if (duration == "64") continue;
    string beat = " metNote" + fontDurations[i] + (hasStem ? "Up" : "");
    Draws(@"\tempo " + duration + " = 123 c4", "noteQuarterUp" + beat + " tuplet1 tuplet2 tuplet3");
}
Draws("c4. r8", "noteQuarterUp augmentationDot rest8th");
Draws(@"\tuplet 3/2 { c4 d e }", "noteQuarterUp noteQuarterDown tuplet3");

// The other digits of tempo marks, and a dot
Draws(@"\tempo 4. = 456 c4",
    "noteQuarterUp metNoteQuarterUp metAugmentationDot tuplet4 tuplet5 tuplet6");
Draws(@"\tempo 4 = 789 c4 \tempo 4 = 100 c",
    "noteQuarterUp metNoteQuarterUp tuplet7 tuplet8 tuplet9 tuplet1 tuplet0");
// Luna refuses this one only because the glyph is missing: once the font has it, Luna can accept it
Ask("a tempo mark with a 64th", Missing,
    "drawn(&[Event::rest(Length::new(Duration::Quarter, 0))"
    + ".with_tempo(Tempo::new(Length::new(Duration::SixtyFourth, 0), 90))])");

// Time signatures: the two with a sign of their own, and every digit in the others
DrawsLine(@"\time 4/4 c4", "fClef timeSigCommon noteQuarterUp");
DrawsLine(@"\time 2/2 c4", "fClef timeSigCutCommon noteQuarterUp");
DrawsLine(@"\time 3/4 c4", "fClef timeSig3 timeSig4 noteQuarterUp");
DrawsLine(@"\time 5/8 c4", "fClef timeSig5 timeSig8 noteQuarterUp");
DrawsLine(@"\time 6/16 c4", "fClef timeSig6 timeSig1 noteQuarterUp");
DrawsLine(@"\time 7/32 c8", "fClef timeSig7 timeSig3 timeSig2 note8thUp");
DrawsLine(@"\time 9/64 c8", "fClef timeSig9 timeSig6 timeSig4 note8thUp");
DrawsLine(@"\time 10/1 c4", "fClef timeSig1 timeSig0 noteQuarterUp");

// Clefs are small where they change, and in full size on the next line, which bar 5 starts
Draws(@"c1 \clef treble c c c c", "noteWhole gClefChange gClef");
Draws(@"c1 \clef treble c \clef alto c c c", "noteWhole gClefChange cClefChange cClef");
Draws(@"c1 \clef treble c \clef tenor c c c", "noteWhole gClefChange cClefChange cClef");
Draws(@"c1 \clef treble c \clef bass c c c", "noteWhole gClefChange fClefChange");

// Every accidental, also after a double one, and those of the keys
Draws("cis4 c ces", "accidentalSharp noteQuarterUp accidentalNatural accidentalFlat");
Draws("cisis4 cis", "accidentalDoubleSharp noteQuarterUp accidentalNaturalSharp");
Draws("ceses4 ces", "accidentalDoubleFlat noteQuarterUp accidentalNaturalFlat");
DrawsLine(@"\key cis \major cis1", "fClef accidentalSharp timeSigCommon noteWhole");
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

Articulation("-.", "articStaccato");
Articulation("-!", "articStaccatissimo");
Articulation("--", "articTenuto");
Articulation("-_", "articTenutoStaccato");
Articulation("->", "articAccent");
Articulation("-^", "articMarcato");
Draws(@"c4\fermata", "noteQuarterUp fermataAbove");
Draws(@"\repeat volta 2 { c1 } \alternative { { c1 } { c1 } }",
    "noteWhole repeatDot tuplet1 metAugmentationDot tuplet2");

// The picker offers whole notes to sixteenths and their rests; its long rests have a line of their
// own, as there is no staff
Ask("the notes of the picker", "noteWhole noteHalfUp noteQuarterUp note8thUp note16thUp",
    "picked(&Symbol::NOTES)");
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

    /// Leland, but the path of a glyph is only its name, so the SVG says what was drawn
    struct NamedLeland {
        leland: Box<dyn GlyphSource>,
        font: skrifa::FontRef<'static>,
    }

    impl GlyphSource for NamedLeland {
        fn outline(&self, character: char) -> Option<Outline> {
            let outline = self.leland.outline(character)?;
            let glyph = self.font.charmap().map(character)?;
            let name = self.font.glyph_names().get(glyph)?;
            Some(Outline { svg_path: format!("<{name}>"), bounds: outline.bounds })
        }

        fn units_per_em(&self) -> f32 {
            self.leland.units_per_em()
        }
    }

    fn engraver() -> diana_gfx::Engraver {
        let bytes = diana_gfx::LELAND_OTF;
        diana_gfx::Engraver::new(Box::new(NamedLeland {
            leland: diana_skrifa::SkrifaFont::load(bytes).expect("Leland.otf is a font"),
            font: skrifa::FontRef::new(bytes).expect("Leland.otf is a font"),
        }))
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
        let staff = Staff {
            clef: Clef::Bass,
            key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
            time: Time { beats: 4, beat: Duration::Quarter },
            pickup: None,
            events: events.to_vec(),
        };
        let rastral = diana_rastral_spi::Rastral {
            staff_height_mm: 7.0,
            line_count: 5,
            line_thickness_mm: 0.15,
        };
        match engraver().score(&rastral, &Score { staves: vec![staff] }) {
            Some(drawing) => names(&drawing.svg),
            None => "a glyph is missing".to_string(),
        }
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
