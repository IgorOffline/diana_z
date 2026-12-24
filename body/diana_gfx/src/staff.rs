mod accidental;
mod beam;
mod canvas;
mod line;
mod note;
mod placed;
mod signature;

use std::collections::BTreeSet;

use diana_music::{Event, Key, Time, split_by_bar};
use diana_rastral_spi::Rastral;

use crate::Engraver;
use crate::smufl::{F_CLEF, NATURAL, SHARP};
use accidental::BarAccidentals;
use beam::BeamedNote;
use canvas::Canvas;
use line::Lines;
use note::{Spot, TieStart};
use placed::Placed;

const PX_PER_MM: f32 = 96.0 / 25.4;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
const BARS_PER_SYSTEM: usize = 4;
const STAFF_DISTANCE: f32 = 9.0;
const SYSTEM_DISTANCE: f32 = 11.0;

const MAX_KEY_ACCIDENTALS: i32 = 7;

/// Room after a column whose next column is a quarter later, in staff spaces;
/// twice as long until the next column adds half of this, and half as long takes half away
const QUARTER_GAP: f32 = 1.5;
const SIXTY_FOURTHS_PER_QUARTER: f32 = 16.0;
/// The least room after a column, so sixteenths (where the halving reaches nothing) stay apart
const MIN_GAP: f32 = 0.6;

/// A drawn score, and the size it should be shown at on the screen
pub struct Staff {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
}

/// Room after a column, in staff spaces, for `sixty_fourths` until the next one
fn gap(sixty_fourths: u32) -> f32 {
    let quarters = sixty_fourths.max(1) as f32 / SIXTY_FOURTHS_PER_QUARTER;
    (QUARTER_GAP * (1.0 + 0.5 * quarters.log2())).max(MIN_GAP)
}

/// One staff's music from start to end, and what is still open while it is drawn
struct Part {
    placed: Placed,
    /// A tie waiting for its note
    tie: Option<TieStart>,
    /// The notes of a beamed group so far
    beam: Vec<BeamedNote>,
}

/// One line of music, across all staves
struct System {
    index: usize,
    lines: Lines,
    key: Key,
    time: Time,
    /// The height of each staff's bottom line, from the top staff down
    staves: Vec<f32>,
    first_bar: usize,
    /// One past its last bar
    end_bar: usize,
    /// The music ends here
    is_last: bool,
}

impl Engraver {
    /// One or more staves in the bass clef, played together:
    /// notes that start at the same time stand in one column,
    /// with dots, ties and rests as written, four bars to a system;
    /// a note or rest that crosses a barline, or the middle of an even bar it does not start,
    /// is cut there
    ///
    /// Each system starts with the clef and the key signature, the first one also with the time
    /// signature; a note is given an accidental only where the key, or an earlier accidental in
    /// the same bar, does not already make it right
    ///
    /// Eighths and sixteenths in the same beat are beamed together, all stems one way;
    /// a lone one keeps its flag
    pub fn bass_score(
        &self,
        rastral: &Rastral,
        parts: &[&[Event]],
        key: Key,
        time: Time,
    ) -> Option<Staff> {
        let bar_length = time.bar_sixty_fourths();
        if rastral.line_count < 2
            || parts.is_empty()
            || bar_length == 0
            || key.fifths().abs() > MAX_KEY_ACCIDENTALS
        {
            return None;
        }
        let space = self.staff_space();
        let mm_per_unit = rastral.staff_height_mm / ((rastral.line_count - 1) as f32 * space);
        let lines = Lines {
            space,
            thickness: rastral.line_thickness_mm / mm_per_unit,
            count: rastral.line_count,
        };

        let mut open_parts: Vec<Part> = Vec::new();
        let mut total: u32 = 0;
        for part in parts {
            // A note that runs over a barline, or over the middle of a bar, becomes tied notes
            let split = split_by_bar(part, time);
            let placed = Placed::new(&split, time, lines.middle_position());
            total = total.max(placed.end);
            open_parts.push(Part {
                placed,
                tie: None,
                beam: Vec::new(),
            });
        }
        let bar_count = total.div_ceil(bar_length) as usize;
        if bar_count == 0 {
            return None;
        }

        let mut canvas = Canvas::new();
        let system_height = (parts.len() - 1) as f32 * STAFF_DISTANCE + SYSTEM_DISTANCE;
        for index in 0..bar_count.div_ceil(BARS_PER_SYSTEM) {
            let top = -(index as f32) * system_height * space;
            let mut staves: Vec<f32> = Vec::new();
            for part in 0..parts.len() {
                staves.push(top - part as f32 * STAFF_DISTANCE * space);
            }
            let first_bar = index * BARS_PER_SYSTEM;
            let end_bar = (first_bar + BARS_PER_SYSTEM).min(bar_count);
            let system = System {
                index,
                lines,
                key,
                time,
                staves,
                first_bar,
                end_bar,
                is_last: end_bar == bar_count,
            };
            self.system(&mut canvas, &system, &mut open_parts)?;
        }

        Some(Staff {
            svg: canvas.svg(),
            width_px: canvas.width() * mm_per_unit * PX_PER_MM,
            height_px: canvas.height() * mm_per_unit * PX_PER_MM,
        })
    }

    /// Draws one line of music; None when the font is missing a glyph
    fn system(&self, canvas: &mut Canvas, system: &System, parts: &mut [Part]) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let mut x = 0.5 * space;
        let mut clef = 0.0_f32;
        for &staff in &system.staves {
            clef = clef.max(canvas.glyph(self, F_CLEF, x, staff + 3.0 * space)?);
        }
        x += clef + space;
        x = self.key_signature(canvas, system, x)?;
        if system.index == 0 {
            x = self.time_signature(canvas, system, x)?;
        }
        x += 0.5 * space;

        let mut end = x;
        for bar in system.first_bar..system.end_bar {
            x = self.bar(canvas, system, parts, bar, x)?;
            end = lines.barline(canvas, x, &system.staves, THIN_BARLINE);
            if system.is_last && bar == system.end_bar - 1 {
                x = end + THIN_THICK_SEPARATION * space;
                end = lines.barline(canvas, x, &system.staves, THICK_BARLINE);
            }
            x = end + space;
        }

        if system.staves.len() > 1 {
            lines.barline(canvas, 0.0, &system.staves, THIN_BARLINE);
        }
        for &staff in &system.staves {
            for line in 0..lines.count {
                canvas.line(0.0, end, staff + line as f32 * space, lines.thickness);
            }
        }
        Some(())
    }

    /// Draws the notes and rests of one bar from `x`; returns where its barline goes
    fn bar(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        bar: usize,
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let accidental_advance = self.width(SHARP)?.max(self.width(NATURAL)?) + 0.2 * space;
        let bar_length = system.time.bar_sixty_fourths();
        let bar_start = bar as u32 * bar_length;
        let bar_end = bar_start + bar_length;
        let columns = columns(parts, bar_start, bar_end);
        let mut written: Vec<BarAccidentals> = Vec::new();
        for _ in 0..parts.len() {
            written.push(BarAccidentals::new(system.key));
        }

        let mut x = x;
        for (index, &start) in columns.iter().enumerate() {
            let mut accidentals: Vec<Option<char>> = Vec::new();
            let mut has_accidental = false;
            for (part, written) in parts.iter().zip(&mut written) {
                let mut accidental: Option<char> = None;
                if let Some(&placed) = part.placed.events.get(&start) {
                    accidental = written.next(placed);
                }
                has_accidental = has_accidental || accidental.is_some();
                accidentals.push(accidental);
            }
            if has_accidental {
                x += accidental_advance;
            }

            let mut advance = 0.0_f32;
            for (staff, part) in parts.iter_mut().enumerate() {
                if let Some(&placed) = part.placed.events.get(&start) {
                    let at = Spot {
                        x,
                        staff: system.staves[staff],
                        accidental: accidentals[staff],
                        accidental_advance,
                    };
                    advance = advance.max(self.event(canvas, system, placed, at, part)?);
                }
            }
            let is_last = index == columns.len() - 1;
            let next = if is_last { bar_end } else { columns[index + 1] };
            x += advance + gap(next - start) * space;
        }
        Some(x - 0.5 * space)
    }
}

/// Every moment in the bar where some part starts a note or rest, in order
fn columns(parts: &[Part], bar_start: u32, bar_end: u32) -> Vec<u32> {
    let mut starts: BTreeSet<u32> = BTreeSet::new();
    for part in parts {
        for (&start, _) in part.placed.events.range(bar_start..bar_end) {
            starts.insert(start);
        }
    }
    Vec::from_iter(starts)
}
