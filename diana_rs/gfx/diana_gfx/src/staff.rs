use std::collections::{BTreeMap, HashMap};
use std::ops::Range;

use diana_music::{Duration, Event, Key, Length, Letter, Pitch, Time, split_by_bar};
use diana_rastral_spi::Rastral;

use crate::{
    Engraver,
    smufl::{self, AUGMENTATION_DOT, F_CLEF, FLAT, NATURAL, SHARP},
};

const PX_PER_MM: f32 = 96.0 / 25.4;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
const BARS_PER_SYSTEM: usize = 4;
const STAFF_DISTANCE: f32 = 9.0;
const SYSTEM_DISTANCE: f32 = 11.0;

const BASS_BOTTOM_LINE: Pitch = Pitch::natural(Letter::G, 2);

/// Where a bass clef key signature puts its sharps (F C G D A E B) and flats (B E A D G C F),
/// in steps above the bottom line: F sharp on the fourth line, B flat on the second
const BASS_SHARP_STEPS: [i32; 7] = [6, 3, 7, 4, 1, 5, 2];
const BASS_FLAT_STEPS: [i32; 7] = [2, 5, 1, 4, 0, 3, -1];
const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
const AFTER_KEY_SIGNATURE: f32 = 0.85;
const AFTER_TIME_SIGNATURE: f32 = 1.0;
const MAX_KEY_ACCIDENTALS: i32 = 7;

/// Room after a column whose next column is a quarter later, in staff spaces;
/// each doubling of that time adds half of it again,
/// each halving takes half of it away
const QUARTER_GAP: f32 = 1.5;
const SIXTY_FOURTHS_PER_QUARTER: f32 = 16.0;
/// The least room after a column, so sixteenths (where the halving reaches nothing) stay apart
const MIN_GAP: f32 = 0.6;

const DOT_GAP: f32 = 0.3;
const DOT_ADVANCE: f32 = 0.5;
/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;
const TIE_MAX_HEIGHT: f32 = 0.8;
const TIE_THICKNESS: f32 = 0.12;
/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;

/// Beamed notes are drawn as a notehead and a stem;
/// the stem leaves the head this far above or
/// below its middle, at its right edge going up and its left edge going down
const STEM_THICKNESS: f32 = 0.12;
const STEM_FROM_HEAD: f32 = 0.17;
/// The shortest stem of a beamed note,
/// from its head to the outer edge of the beam
const STEM_LENGTH: f32 = 3.5;
const BEAM_THICKNESS: f32 = 0.5;
/// From the outer edge of one beam to the outer edge of the next one in
const BEAM_DISTANCE: f32 = 0.75;
/// The most a beam rises or falls from its first note to its last
const MAX_BEAM_SLANT: f32 = 1.0;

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

    /// A tie: an arch from (from_x, y) to (to_x, y), thickest in the middle,
    /// bulging up when `above`, down otherwise
    fn tie(&mut self, from_x: f32, to_x: f32, y: f32, space: f32, above: bool) {
        let up = if above { 1.0 } else { -1.0 };
        let height = up * (0.3 * space + 0.05 * (to_x - from_x)).min(TIE_MAX_HEIGHT * space);
        let middle = (from_x + to_x) / 2.0;
        let outer = y + 2.0 * height;
        let inner = outer - up * 2.0 * TIE_THICKNESS * space;
        self.paths.push(format!(
            r#"<path d="M {from_x} {y} Q {middle} {outer} {to_x} {y} Q {middle} {inner} {from_x} {y} Z"/>"#
        ));
        self.include(from_x, y);
        self.include(to_x, y + height);
    }

    /// A beam: a band from (from_x, from_y) to (to_x, to_y), `thickness` thick below that edge,
    /// or above it when `thickness` is negative
    fn beam(&mut self, from: (f32, f32), to: (f32, f32), thickness: f32) {
        let ((from_x, from_y), (to_x, to_y)) = (from, to);
        let (inner_from, inner_to) = (from_y - thickness, to_y - thickness);
        self.paths.push(format!(
            r#"<path d="M {from_x} {from_y} L {to_x} {to_y} L {to_x} {inner_to} L {from_x} {inner_from} Z"/>"#
        ));
        for (x, y) in [
            (from_x, from_y),
            (to_x, to_y),
            (from_x, inner_from),
            (to_x, inner_to),
        ] {
            self.include(x, y);
        }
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

    fn middle_position(&self) -> i32 {
        self.top_position() / 2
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

    /// Draws one note or rest with its dots, and the tie that ends or starts at it;
    /// a beamed note waits in `beam` until the last of its group draws the stems and beams;
    /// returns how far it reaches to the right of `at.x`
    fn event(
        &self,
        canvas: &mut Canvas,
        system: &System<'_>,
        placed: &PlacedEvent,
        at: Spot,
        tie: &mut Option<TieStart>,
        beam: &mut Vec<BeamedNote>,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let (pitch, length) = match placed.event {
            Event::Note(pitch, length) | Event::TiedNote(pitch, length) => (pitch, length),
            Event::Rest(length) => return self.rest(canvas, lines, length, at),
        };

        let position = staff_position(pitch);
        let y = at.staff + position as f32 * space / 2.0;
        if let Some(accidental) = at.accidental {
            canvas.glyph(self, accidental, at.x - at.accidental_advance, y)?;
        }

        // Below the middle line the stem goes up, on it or above it down, so it stays on the staff;
        // a beamed group goes the way its note farthest from the middle line needs
        let stem_up = placed
            .beam
            .map_or(position < lines.middle_position(), |role| role.stem_up);
        let (note, notehead) = smufl::staff_note(length.duration, stem_up);
        let head = self.outline(notehead)?.1.x_max;
        let width = match placed.beam {
            Some(role) => {
                canvas.glyph(self, notehead, at.x, y)?;
                let stem_x = if stem_up {
                    at.x + head - STEM_THICKNESS * space
                } else {
                    at.x
                };
                let from_head = if stem_up {
                    STEM_FROM_HEAD
                } else {
                    -STEM_FROM_HEAD
                };
                beam.push(BeamedNote {
                    stem_x,
                    stem_y: y + from_head * space,
                    sixteenth: length.duration == Duration::Sixteenth,
                });
                if role.last {
                    beam_group(canvas, lines, at.staff, beam, stem_up);
                    beam.clear();
                }
                head
            }
            None => canvas.glyph(self, note, at.x, y)?,
        };
        let ledgers = (lines.top_position() + 2..=position).chain(position..=-2);
        for ledger in ledgers.filter(|ledger| ledger % 2 == 0) {
            let ledger_y = at.staff + ledger as f32 * space / 2.0;
            canvas.line(
                at.x - 0.4 * space,
                at.x + head + 0.4 * space,
                ledger_y,
                lines.thickness,
            );
        }

        // A dot sits in a space: a note on a line has its dot moved up into the space above
        let on_line = position % 2 == 0;
        let dot_y = if on_line { y + space / 2.0 } else { y };
        let dots = self.dots(canvas, length, at.x + head + DOT_GAP * space, dot_y, space)?;

        // A tie curves away from the stems: below when both notes' stems are up, above otherwise
        if placed.tied_from_before
            && let Some(start) = tie.take()
        {
            let above = !(start.stem_up && stem_up);
            let offset = if above { TIE_FROM_HEAD } else { -TIE_FROM_HEAD } * space;
            let (from_y, to_y) = (start.y + offset, y + offset);
            let to_x = at.x + 0.25 * head;
            if start.system == system.index {
                canvas.tie(start.x, to_x, from_y, space, above);
            } else {
                canvas.tie(start.x, start.x + HALF_TIE * space, from_y, space, above);
                canvas.tie(to_x - HALF_TIE * space, to_x, to_y, space, above);
            }
        }
        if matches!(placed.event, Event::TiedNote(..)) {
            let from_x = dots.unwrap_or(at.x + 0.75 * head);
            *tie = Some(TieStart {
                x: from_x,
                y,
                stem_up,
                system: system.index,
            });
        }
        Some(dots.map_or(width, |end| width.max(end - at.x)))
    }

    /// The key's sharps or flats on every staff, from `x`; returns where they end
    fn key_signature(&self, canvas: &mut Canvas, system: &System<'_>, x: f32) -> Option<f32> {
        let space = system.lines.space;
        let fifths = system.key.fifths();
        let (glyph, steps) = if fifths >= 0 {
            (SHARP, &BASS_SHARP_STEPS)
        } else {
            (FLAT, &BASS_FLAT_STEPS)
        };
        let mut x = x;
        for &step in steps.iter().take(fifths.unsigned_abs() as usize) {
            let mut width = 0.0_f32;
            for &staff in system.staves {
                let y = staff + step as f32 * space / 2.0;
                width = width.max(canvas.glyph(self, glyph, x, y)?);
            }
            x += width + KEY_ACCIDENTAL_GAP * space;
        }
        if fifths != 0 {
            x += AFTER_KEY_SIGNATURE * space;
        }
        Some(x)
    }

    /// The time signature on every staff, from `x`:
    /// the beats on the upper half of the staff,
    /// the beat below, each centred over the other;
    /// returns where it ends
    fn time_signature(&self, canvas: &mut Canvas, system: &System<'_>, x: f32) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let beat = system.time.beat.sixteenths();
        let numbers = [(system.time.beats, 0.75), (beat_number(beat), 0.25)];
        let width_of = |digits: &[char]| -> Option<f32> {
            digits
                .iter()
                .map(|&digit| Some(self.outline(digit)?.1.x_max))
                .sum()
        };
        let mut widest = 0.0_f32;
        let mut rows = Vec::new();
        for (number, height) in numbers {
            let digits = smufl::time_signature_digits(number);
            let width = width_of(&digits)?;
            widest = widest.max(width);
            rows.push((digits, width, height));
        }
        for &staff in system.staves {
            for (digits, width, height) in &rows {
                let y = staff + height * lines.height();
                let mut digit_x = x + (widest - width) / 2.0;
                for &digit in digits {
                    digit_x += canvas.glyph(self, digit, digit_x, y)?;
                }
            }
        }
        Some(x + widest + AFTER_TIME_SIGNATURE * space)
    }

    fn rest(&self, canvas: &mut Canvas, lines: &Lines, length: Length, at: Spot) -> Option<f32> {
        let space = lines.space;
        let middle = at.staff + lines.height() / 2.0;
        // A whole rest hangs from the line above the middle; the others are centred on it
        let y = match length.duration {
            diana_music::Duration::Whole => middle + space,
            _ => middle,
        };
        let width = canvas.glyph(self, smufl::staff_rest(length.duration), at.x, y)?;
        let dots = self.dots(
            canvas,
            length,
            at.x + width + DOT_GAP * space,
            middle + space / 2.0,
            space,
        )?;
        Some(dots.map_or(width, |end| width.max(end - at.x)))
    }

    /// Draws the length's dots from `x`; returns where the last one ends, None when there are none
    fn dots(
        &self,
        canvas: &mut Canvas,
        length: Length,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<Option<f32>> {
        let mut end = None;
        for dot in 0..length.dots {
            let dot_x = x + dot as f32 * DOT_ADVANCE * space;
            end = Some(dot_x + canvas.glyph(self, AUGMENTATION_DOT, dot_x, y)?);
        }
        Some(end)
    }
}

/// The accidental a note needs, if any: one is written when the note differs from what the key,
/// or an earlier accidental on the same line or space in this bar, already gives it
///
/// A note tied from the bar before keeps its pitch without one
fn accidental(
    placed: &PlacedEvent,
    key: Key,
    written: &mut HashMap<(u8, i32), i32>,
) -> Option<char> {
    let pitch = match placed.event {
        Event::Note(pitch, _) | Event::TiedNote(pitch, _) if !placed.tied_from_before => pitch,
        _ => return None,
    };
    let place = (pitch.letter as u8, pitch.octave);
    let wanted = pitch.sharp as i32;
    let current = written
        .get(&place)
        .copied()
        .unwrap_or(key.alteration(pitch.letter));
    if wanted == current {
        return None;
    }
    written.insert(place, wanted);
    Some(if wanted == 1 { SHARP } else { NATURAL })
}

/// Steps above the bottom line of the bass staff: 0 is G2 on the bottom line, 1 is A2 above it
fn staff_position(pitch: Pitch) -> i32 {
    pitch.diatonic_index() - BASS_BOTTOM_LINE.diatonic_index()
}

/// Stems for a beamed group and the beams that join them: the primary beam over every stem,
/// slanting with the first and last notes but never more than [`MAX_BEAM_SLANT`], every stem at
/// least [`STEM_LENGTH`] and reaching the middle line; a second beam joins neighbouring
/// sixteenths, and a lone sixteenth gets a short one pointing into the group
fn beam_group(canvas: &mut Canvas, lines: &Lines, staff: f32, notes: &[BeamedNote], up: bool) {
    let (Some(first), Some(last)) = (notes.first(), notes.last()) else {
        return;
    };
    let space = lines.space;
    let toward = if up { 1.0 } else { -1.0 };
    let stem = STEM_THICKNESS * space;
    let reach = |note: &BeamedNote| note.stem_y + toward * STEM_LENGTH * space;
    let slant = (reach(last) - reach(first)).clamp(-MAX_BEAM_SLANT * space, MAX_BEAM_SLANT * space);
    let run = (last.stem_x - first.stem_x).max(f32::EPSILON);
    let line = |x: f32, lift: f32| reach(first) + lift + slant * (x - first.stem_x) / run;
    // Lift the whole beam until no stem is too short and every stem reaches the middle line
    let middle = staff + lines.height() / 2.0;
    let lift = notes
        .iter()
        .map(|note| {
            let at = line(note.stem_x, 0.0);
            (toward * (reach(note) - at)).max(toward * (middle - at))
        })
        .fold(0.0_f32, f32::max)
        * toward;

    for note in notes {
        let end = line(note.stem_x, lift);
        canvas.rect(
            note.stem_x,
            note.stem_y.min(end),
            stem,
            (end - note.stem_y).abs(),
        );
    }
    let band = |canvas: &mut Canvas, from_x: f32, to_x: f32, level: f32| {
        let inward = -toward * level * BEAM_DISTANCE * space;
        let edge = |x: f32| (x, line(x, lift) + inward);
        canvas.beam(edge(from_x), edge(to_x), toward * BEAM_THICKNESS * space);
    };
    band(canvas, first.stem_x, last.stem_x + stem, 0.0);

    // Each run of sixteenths shares one second beam; a run of one gets a short one,
    // pointing back at the end of the group and on into it elsewhere
    let partial = (last.stem_x - first.stem_x) / (notes.len() - 1).max(1) as f32 / 2.0;
    let mut index = 0;
    while index < notes.len() {
        if !notes[index].sixteenth {
            index += 1;
            continue;
        }
        let run_end = (index..notes.len())
            .find(|&after| !notes[after].sixteenth)
            .unwrap_or(notes.len());
        let (from, to) = (notes[index].stem_x, notes[run_end - 1].stem_x);
        if run_end - index > 1 {
            band(canvas, from, to + stem, 1.0);
        } else if run_end == notes.len() {
            band(canvas, from + stem - partial, from + stem, 1.0);
        } else {
            band(canvas, from, from + partial, 1.0);
        }
        index = run_end;
    }
}

/// The lower number of a time signature for a beat `sixteenths` long:
/// a quarter (4) is 4, an eighth (2) is 8
fn beat_number(sixteenths: u32) -> u32 {
    16 / sixteenths.max(1)
}

/// Room after a column, in staff spaces, for `sixty_fourths` until the next one
fn gap(sixty_fourths: u32) -> f32 {
    let quarters = sixty_fourths.max(1) as f32 / SIXTY_FOURTHS_PER_QUARTER;
    (QUARTER_GAP * (1.0 + 0.5 * quarters.log2())).max(MIN_GAP)
}

/// A part's events by the 64th note they start on
struct Placed {
    events: BTreeMap<u32, PlacedEvent>,
    end: u32,
}

struct PlacedEvent {
    event: Event,
    /// The note before this one is tied to it: no accidental again, and the tie ends here
    tied_from_before: bool,
    beam: Option<BeamRole>,
}

/// A note's place in a beamed group
#[derive(Clone, Copy)]
struct BeamRole {
    stem_up: bool,
    /// The group ends here, so its stems and beams are drawn
    last: bool,
}

impl Placed {
    /// The part's events by start, eighths and sixteenths that share a beat grouped for beams;
    /// `middle` is the staff position of the middle line
    fn new(part: &[Event], time: Time, middle: i32) -> Self {
        let mut placed = Vec::with_capacity(part.len());
        let mut position = 0;
        let mut tied_from_before = false;
        for &event in part {
            placed.push((
                position,
                PlacedEvent {
                    event,
                    tied_from_before,
                    beam: None,
                },
            ));
            tied_from_before = matches!(event, Event::TiedNote(..));
            position += length_of(event).sixty_fourths();
        }

        let beat = BeatWindows::new(time);
        let mut start = 0;
        while start < placed.len() {
            let Some(window) = beat.beamable(placed[start].0, placed[start].1.event) else {
                start += 1;
                continue;
            };
            let end = if beat.fills_half_bar(&placed[start..]) {
                start + EIGHTHS_IN_HALF_BAR
            } else {
                (start + 1..placed.len())
                    .find(|&index| {
                        beat.beamable(placed[index].0, placed[index].1.event) != Some(window)
                    })
                    .unwrap_or(placed.len())
            };
            if end - start >= 2 {
                let steps: Vec<i32> = placed[start..end]
                    .iter()
                    .filter_map(|(_, placed)| match placed.event {
                        Event::Note(pitch, _) | Event::TiedNote(pitch, _) => {
                            Some(staff_position(pitch) - middle)
                        }
                        Event::Rest(_) => None,
                    })
                    .collect();
                let (lowest, highest) = (steps.iter().min(), steps.iter().max());
                // Equally far above and below: stems down, as for a note on the middle line
                let stem_up = matches!((lowest, highest), (Some(low), Some(high)) if -low > *high);
                for (index, (_, note)) in placed[start..end].iter_mut().enumerate() {
                    note.beam = Some(BeamRole {
                        stem_up,
                        last: start + index + 1 == end,
                    });
                }
            }
            start = end;
        }

        Self {
            events: placed.into_iter().collect(),
            end: position,
        }
    }
}

fn length_of(event: Event) -> Length {
    match event {
        Event::Note(_, length) | Event::TiedNote(_, length) | Event::Rest(length) => length,
    }
}

/// The stretches of a bar that beams may span: a beat,
/// or a dotted quarter in 6/8, 9/8 and 12/8, or a quarter in other eighth meters
///
/// In 4/4 four plain eighths that fill half the bar share one beam, and in 2/4 a whole bar
struct BeatWindows {
    bar: u32,
    window: u32,
    /// How long the half bar is, in meters where four eighths may fill it under one beam
    half_bar: Option<u32>,
}

const EIGHTHS_IN_HALF_BAR: usize = 4;

impl BeatWindows {
    fn new(time: Time) -> Self {
        let window = match time.beat {
            Duration::Eighth if time.beats % 3 == 0 => 24,
            Duration::Eighth | Duration::Sixteenth => 16,
            beat => beat.sixteenths() * 4,
        };
        let bar = time.bar_sixty_fourths().max(1);
        let half_bar = (time.beat == Duration::Quarter && matches!(time.beats, 2 | 4))
            .then_some(Length::new(Duration::Half, 0).sixty_fourths());
        Self {
            bar,
            window,
            half_bar,
        }
    }

    /// Whether `placed` begins with four undotted eighth notes that start a half bar,
    /// which then make one group
    fn fills_half_bar(&self, placed: &[(u32, PlacedEvent)]) -> bool {
        let (Some(half_bar), Some((start, _))) = (self.half_bar, placed.first()) else {
            return false;
        };
        let plain_eighth = Length::new(Duration::Eighth, 0);
        (start % self.bar).is_multiple_of(half_bar)
            && placed.len() >= EIGHTHS_IN_HALF_BAR
            && placed[..EIGHTHS_IN_HALF_BAR].iter().all(|(_, placed)| {
                matches!(
                    placed.event,
                    Event::Note(_, length) | Event::TiedNote(_, length) if length == plain_eighth
                )
            })
    }

    /// Which window an eighth or sixteenth note starting at `start` lies in, as (bar, window);
    /// None for anything else, or for one that runs out of its window
    fn beamable(&self, start: u32, event: Event) -> Option<(u32, u32)> {
        let length = match event {
            Event::Note(_, length) | Event::TiedNote(_, length)
                if matches!(length.duration, Duration::Eighth | Duration::Sixteenth) =>
            {
                length
            }
            _ => return None,
        };
        let window = |at: u32| (at / self.bar, at % self.bar / self.window);
        let last = start + length.sixty_fourths() - 1;
        (window(start) == window(last)).then(|| window(start))
    }
}

/// Where a beamed note's stem begins, waiting for the rest of its group
#[derive(Clone, Copy)]
struct BeamedNote {
    stem_x: f32,
    stem_y: f32,
    sixteenth: bool,
}

/// What stays open from one column to the next, per part: a tie waiting for its note,
/// and the notes of a beamed group so far
struct Open<'a> {
    ties: &'a mut [Option<TieStart>],
    beams: &'a mut [Vec<BeamedNote>],
}

#[derive(Clone, Copy)]
/// Where a tie begins: after the tied note's head (or dots), at the height of its head
struct TieStart {
    x: f32,
    y: f32,
    stem_up: bool,
    system: usize,
}

#[derive(Clone, Copy)]
struct Spot {
    x: f32,
    staff: f32,
    accidental: Option<char>,
    accidental_advance: f32,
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
