mod accidental;
mod beam;
mod canvas;
mod lines;
mod note;
mod placed;
mod signature;

use std::collections::HashMap;
use std::ops::Range;

use diana_music::{Event, Key, Time, split_by_bar};
use diana_rastral_spi::Rastral;

use crate::Engraver;
use crate::smufl::{F_CLEF, NATURAL, SHARP};
use accidental::accidental;
use beam::BeamedNote;
use canvas::Canvas;
use lines::Lines;
use note::{Spot, TieStart};
use placed::{Placed, PlacedEvent};

const PX_PER_MM: f32 = 96.0 / 25.4;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
const BARS_PER_SYSTEM: usize = 4;
const STAFF_DISTANCE: f32 = 9.0;
const SYSTEM_DISTANCE: f32 = 11.0;

const MAX_KEY_ACCIDENTALS: i32 = 7;

/// Room after a column whose next column is a quarter later, in staff spaces;
/// each doubling of that time adds half of it again,
/// each halving takes half of it away
const QUARTER_GAP: f32 = 1.5;
const SIXTY_FOURTHS_PER_QUARTER: f32 = 16.0;
/// The least room after a column, so sixteenths (where the halving reaches nothing) stay apart
const MIN_GAP: f32 = 0.6;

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

/// What stays open from one column to the next, per part: a tie waiting for its note,
/// and the notes of a beamed group so far
struct Open<'a> {
    ties: &'a mut [Option<TieStart>],
    beams: &'a mut [Vec<BeamedNote>],
}

struct System<'a> {
    index: usize,
    lines: &'a Lines,
    parts: &'a [Placed],
    key: Key,
    time: Time,
    bar_length: u32,
    staves: &'a [f32],
}

impl System<'_> {
    /// Every moment in `bar` where some part starts a note or rest, in order
    fn columns(&self, bar: Range<u32>) -> Vec<u32> {
        let mut columns: Vec<u32> = self
            .parts
            .iter()
            .flat_map(|part| part.events.range(bar.clone()).map(|(&start, _)| start))
            .collect();
        columns.sort_unstable();
        columns.dedup();
        columns
    }
}

impl Engraver {
    /// Two or more staves in the bass clef, played together:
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

        // A note that runs over a barline, or over the middle of the bar, is written as tied notes
        let placed: Vec<Placed> = parts
            .iter()
            .map(|part| Placed::new(&split_by_bar(part, time), time, lines.middle_position()))
            .collect();
        let total = placed.iter().map(|part| part.end).max()?;
        let bar_count = total.div_ceil(bar_length) as usize;
        if bar_count == 0 {
            return None;
        }

        let mut canvas = Canvas::new();
        let mut ties: Vec<Option<TieStart>> = vec![None; parts.len()];
        let mut beams: Vec<Vec<BeamedNote>> = vec![Vec::new(); parts.len()];
        let system_height = (parts.len() - 1) as f32 * STAFF_DISTANCE + SYSTEM_DISTANCE;
        for (index, first_bar) in (0..bar_count).step_by(BARS_PER_SYSTEM).enumerate() {
            let bars = first_bar..(first_bar + BARS_PER_SYSTEM).min(bar_count);
            let top = -(index as f32) * system_height * space;
            let staves: Vec<f32> = (0..parts.len())
                .map(|part| top - part as f32 * STAFF_DISTANCE * space)
                .collect();
            let is_last = bars.end == bar_count;
            let system = System {
                index,
                lines: &lines,
                parts: &placed,
                key,
                time,
                bar_length,
                staves: &staves,
            };
            let open = Open {
                ties: &mut ties,
                beams: &mut beams,
            };
            self.system(&mut canvas, &system, open, bars, is_last)?;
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
        open: Open<'_>,
        bars: Range<usize>,
        is_last: bool,
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let widest_accidental = self
            .outline(SHARP)?
            .1
            .x_max
            .max(self.outline(NATURAL)?.1.x_max);
        let accidental_advance = widest_accidental + 0.2 * space;

        let mut x = 0.5 * space;
        let mut clef = 0.0_f32;
        for &staff in system.staves {
            clef = clef.max(canvas.glyph(self, F_CLEF, x, staff + 3.0 * space)?);
        }
        x += clef + space;
        x = self.key_signature(canvas, system, x)?;
        if system.index == 0 {
            x = self.time_signature(canvas, system, x)?;
        }
        x += 0.5 * space;

        let mut end = x;
        let last_bar = bars.end - 1;
        for bar in bars {
            let bar_start = bar as u32 * system.bar_length;
            let bar_end = bar_start + system.bar_length;
            let columns = system.columns(bar_start..bar_end);
            // Accidentals written so far in this bar, per staff: a barline cancels them
            let mut written: Vec<HashMap<(u8, i32), i32>> =
                vec![HashMap::new(); system.parts.len()];
            for (column, &start) in columns.iter().enumerate() {
                let events: Vec<Option<&PlacedEvent>> = system
                    .parts
                    .iter()
                    .map(|part| part.events.get(&start))
                    .collect();
                let accidentals: Vec<Option<char>> = events
                    .iter()
                    .zip(written.iter_mut())
                    .map(|(placed, written)| {
                        placed.and_then(|placed| accidental(placed, system.key, written))
                    })
                    .collect();
                if accidentals.iter().any(Option::is_some) {
                    x += accidental_advance;
                }

                let mut advance = 0.0_f32;
                for ((((placed, &staff), tie), beam), &accidental) in events
                    .iter()
                    .zip(system.staves)
                    .zip(open.ties.iter_mut())
                    .zip(open.beams.iter_mut())
                    .zip(&accidentals)
                {
                    if let Some(placed) = placed {
                        let at = Spot {
                            x,
                            staff,
                            accidental,
                            accidental_advance,
                        };
                        let width = self.event(canvas, system, placed, at, tie, beam)?;
                        advance = advance.max(width);
                    }
                }
                let next = columns.get(column + 1).copied().unwrap_or(bar_end);
                x += advance + gap(next.saturating_sub(start)) * space;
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
}
