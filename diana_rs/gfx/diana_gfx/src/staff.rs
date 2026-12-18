use std::ops::Range;

use diana_music::{Letter, Pitch};
use diana_rastral_spi::Rastral;

use crate::{
    Engraver,
    smufl::{F_CLEF, QUARTER_DOWN, SHARP},
};

const PX_PER_MM: f32 = 96.0 / 25.4;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
const BARS_PER_SYSTEM: usize = 4;
const STAFF_DISTANCE: f32 = 9.0;
const SYSTEM_DISTANCE: f32 = 11.0;

const BASS_BOTTOM_LINE: Pitch = Pitch::natural(Letter::G, 2);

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

    fn rect(&mut self, x: f32, y: f32, width: f32, height: f32) {
        self.paths.push(format!(
            r#"<rect x="{x}" y="{y}" width="{width}" height="{height}"/>"#
        ));
        self.include(x, y);
        self.include(x + width, y + height);
    }

    fn line(&mut self, from_x: f32, to_x: f32, y: f32, thickness: f32) {
        self.rect(from_x, y - thickness / 2.0, to_x - from_x, thickness);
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

struct Lines {
    space: f32,
    thickness: f32,
    count: usize,
}

impl Lines {
    fn top_position(&self) -> i32 {
        2 * (self.count as i32 - 1)
    }

    fn height(&self) -> f32 {
        (self.count - 1) as f32 * self.space
    }

    fn barline(&self, canvas: &mut Canvas, x: f32, staves: &[f32], width: f32) -> f32 {
        let top = staves.iter().copied().fold(f32::NEG_INFINITY, f32::max) + self.height();
        let bottom = staves.iter().copied().fold(f32::INFINITY, f32::min);
        canvas.rect(
            x,
            bottom - self.thickness / 2.0,
            width * self.space,
            top - bottom + self.thickness,
        );
        x + width * self.space
    }
}

impl Engraver {
    pub fn bass_score(
        &self,
        rastral: &Rastral,
        parts: &[&[Pitch]],
        bar_length: usize,
    ) -> Option<Staff> {
        if rastral.line_count < 2 || parts.is_empty() || bar_length == 0 {
            return None;
        }
        let space = self.staff_space();
        let mm_per_unit = rastral.staff_height_mm / ((rastral.line_count - 1) as f32 * space);
        let lines = Lines {
            space,
            thickness: rastral.line_thickness_mm / mm_per_unit,
            count: rastral.line_count,
        };

        let mut canvas = Canvas::new();
        let bar_count = parts
            .iter()
            .map(|part| part.len().div_ceil(bar_length))
            .max()?;
        let system_height = (parts.len() - 1) as f32 * STAFF_DISTANCE + SYSTEM_DISTANCE;
        for (index, first_bar) in (0..bar_count).step_by(BARS_PER_SYSTEM).enumerate() {
            let bars = first_bar..(first_bar + BARS_PER_SYSTEM).min(bar_count);
            let top = -(index as f32) * system_height * space;
            let staves: Vec<f32> = (0..parts.len())
                .map(|part| top - part as f32 * STAFF_DISTANCE * space)
                .collect();
            let is_last = bars.end == bar_count;
            let system = System {
                lines: &lines,
                parts,
                bar_length,
                staves: &staves,
            };
            self.system(&mut canvas, &system, bars, is_last)?;
        }

        let (svg, width, height) = canvas.finish();
        Some(Staff {
            svg,
            width_px: width * mm_per_unit * PX_PER_MM,
            height_px: height * mm_per_unit * PX_PER_MM,
        })
    }

    fn system(
        &self,
        canvas: &mut Canvas,
        system: &System<'_>,
        bars: Range<usize>,
        is_last: bool,
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let sharp_advance = self.outline(SHARP)?.1.x_max + 0.2 * space;

        let mut x = 0.5 * space;
        let mut clef = 0.0_f32;
        for &staff in system.staves {
            clef = clef.max(canvas.glyph(self, F_CLEF, x, staff + 3.0 * space)?);
        }
        x += clef + 1.5 * space;

        let mut end = x;
        let last_bar = bars.end - 1;
        for bar in bars {
            for beat in bar * system.bar_length..(bar + 1) * system.bar_length {
                let column: Vec<Option<Pitch>> = system
                    .parts
                    .iter()
                    .map(|part| part.get(beat).copied())
                    .collect();
                if column.iter().flatten().any(|pitch| pitch.sharp) {
                    x += sharp_advance;
                }

                let mut head = 0.0_f32;
                for (pitch, &staff) in column.iter().zip(system.staves) {
                    if let Some(pitch) = pitch {
                        head =
                            head.max(self.note(canvas, lines, *pitch, x, staff, sharp_advance)?);
                    }
                }
                x += head + 1.5 * space;
            }
            x -= 0.5 * space;

            end = if is_last && bar == last_bar {
                x = lines.barline(canvas, x, system.staves, THIN_BARLINE);
                x += THIN_THICK_SEPARATION * space;
                lines.barline(canvas, x, system.staves, THICK_BARLINE)
            } else {
                lines.barline(canvas, x, system.staves, THIN_BARLINE)
            };
            x = end + space;
        }

        if system.staves.len() > 1 {
            lines.barline(canvas, 0.0, system.staves, THIN_BARLINE);
        }
        for &staff in system.staves {
            for line in 0..lines.count {
                canvas.line(0.0, end, staff + line as f32 * space, lines.thickness);
            }
        }
        Some(())
    }

    fn note(
        &self,
        canvas: &mut Canvas,
        lines: &Lines,
        pitch: Pitch,
        x: f32,
        staff: f32,
        sharp_advance: f32,
    ) -> Option<f32> {
        let space = lines.space;
        let position = pitch.diatonic_index() - BASS_BOTTOM_LINE.diatonic_index();
        let y = staff + position as f32 * space / 2.0;

        if pitch.sharp {
            canvas.glyph(self, SHARP, x - sharp_advance, y)?;
        }

        let head = canvas.glyph(self, QUARTER_DOWN, x, y)?;
        let ledgers = (lines.top_position() + 2..=position).chain(position..=-2);
        for ledger in ledgers.filter(|ledger| ledger % 2 == 0) {
            let ledger_y = staff + ledger as f32 * space / 2.0;
            canvas.line(
                x - 0.4 * space,
                x + head + 0.4 * space,
                ledger_y,
                lines.thickness,
            );
        }
        Some(head)
    }
}

struct System<'a> {
    lines: &'a Lines,
    parts: &'a [&'a [Pitch]],
    bar_length: usize,
    staves: &'a [f32],
}
