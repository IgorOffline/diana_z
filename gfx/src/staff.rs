use diana_audio::{Letter, Pitch};

use crate::{
    Engraver,
    smufl::{F_CLEF, QUARTER_DOWN, SHARP},
};

const RASTRAL_II: &str = include_str!("../../asset/rastral/II.xml");

const PX_PER_MM: f32 = 96.0 / 25.4;

const BASS_BOTTOM_LINE: Pitch = Pitch::natural(Letter::G, 2);

struct Rastral {
    staff_height_mm: f32,
    line_count: usize,
    line_thickness_mm: f32,
}

impl Rastral {
    fn parse(xml: &str) -> Option<Self> {
        let document = roxmltree::Document::parse(xml).ok()?;
        let root = document.root_element();
        let text = |name: &str| {
            root.children()
                .find(|node| node.has_tag_name(name))
                .map(|node| (node.attribute("unit"), node.text().unwrap_or("").trim()))
        };
        let millimetres = |name: &str| match text(name)? {
            (Some("mm"), value) => value.parse().ok(),
            _ => None,
        };

        Some(Self {
            staff_height_mm: millimetres("staff_height")?,
            line_count: text("line_count")?.1.parse().ok()?,
            line_thickness_mm: millimetres("line_thickness")?,
        })
    }
}

pub struct Staff {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
}

struct Canvas {
    paths: Vec<String>,
    min_x: f32,
    min_y: f32,
    max_x: f32,
    max_y: f32,
}

impl Canvas {
    fn new() -> Self {
        Self {
            paths: Vec::new(),
            min_x: f32::INFINITY,
            min_y: f32::INFINITY,
            max_x: f32::NEG_INFINITY,
            max_y: f32::NEG_INFINITY,
        }
    }

    fn include(&mut self, x: f32, y: f32) {
        self.min_x = self.min_x.min(x);
        self.min_y = self.min_y.min(y);
        self.max_x = self.max_x.max(x);
        self.max_y = self.max_y.max(y);
    }

    fn glyph(&mut self, engraver: &Engraver, character: char, x: f32, y: f32) -> Option<f32> {
        let (path, bounds) = engraver.outline(character)?;
        self.paths.push(format!(
            r#"<path transform="translate({x} {y})" d="{path}"/>"#
        ));
        self.include(x + bounds.x_min, y + bounds.y_min);
        self.include(x + bounds.x_max, y + bounds.y_max);
        Some(bounds.x_max)
    }

    fn line(&mut self, from_x: f32, to_x: f32, y: f32, thickness: f32) {
        let bottom = y - thickness / 2.0;
        self.paths.push(format!(
            r#"<rect x="{from_x}" y="{bottom}" width="{}" height="{thickness}"/>"#,
            to_x - from_x
        ));
        self.include(from_x, bottom);
        self.include(to_x, bottom + thickness);
    }

    fn finish(self) -> (String, f32, f32) {
        let (width, height) = (self.max_x - self.min_x, self.max_y - self.min_y);
        // Flip: Fonts measure y upwards and SVG measures it downwards
        let svg = format!(
            r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{} {} {width} {height}"><g transform="scale(1 -1)" fill="currentColor">{}</g></svg>"#,
            self.min_x,
            -self.max_y,
            self.paths.concat(),
        );
        (svg, width, height)
    }
}

impl Engraver {
    pub fn bass_staff(&self, pitches: &[Pitch]) -> Option<Staff> {
        let rastral = Rastral::parse(RASTRAL_II)?;
        let space = self.staff_space();
        let mm_per_unit = rastral.staff_height_mm / ((rastral.line_count - 1) as f32 * space);
        let thickness = rastral.line_thickness_mm / mm_per_unit;
        let top_line = 2 * (rastral.line_count as i32 - 1);

        let mut canvas = Canvas::new();
        let mut x = 0.5 * space;
        x += canvas.glyph(self, F_CLEF, x, 3.0 * space)? + 1.5 * space;

        for &pitch in pitches {
            let position = pitch.diatonic_index() - BASS_BOTTOM_LINE.diatonic_index();
            let y = position as f32 * space / 2.0;

            if pitch.sharp {
                x += canvas.glyph(self, SHARP, x, y)? + 0.2 * space;
            }

            let head = canvas.glyph(self, QUARTER_DOWN, x, y)?;
            let ledgers = (top_line + 2..=position).chain(position..=-2);
            for ledger in ledgers.filter(|ledger| ledger % 2 == 0) {
                let ledger_y = ledger as f32 * space / 2.0;
                canvas.line(x - 0.4 * space, x + head + 0.4 * space, ledger_y, thickness);
            }

            x += head + 1.5 * space;
        }

        for line in 0..rastral.line_count {
            canvas.line(0.0, x - 0.5 * space, line as f32 * space, thickness);
        }

        let (svg, width, height) = canvas.finish();
        Some(Staff {
            svg,
            width_px: width * mm_per_unit * PX_PER_MM,
            height_px: height * mm_per_unit * PX_PER_MM,
        })
    }
}
