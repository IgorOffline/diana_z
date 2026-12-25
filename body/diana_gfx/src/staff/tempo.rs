//! Tempo marks, such as a quarter note = 90, over the top staff

use diana_music::Tempo;

use super::Part;
use super::canvas::Canvas;
use super::event_box::highest;
use super::line::Lines;
use crate::{Engraver, smufl};

/// The note of a mark is this much smaller than the font has it
const NOTE_SCALE: f32 = 0.75;
/// All in staff spaces: between a mark and what is under it
const CLEARANCE: f32 = 0.8;
/// From the middle of the note's head down to the line that the digits stand on
const DIGITS_UNDER_HEAD: f32 = 0.5;
/// Between the note, its dots, the = and the number
const GAP: f32 = 0.5;
const DOT_GAP: f32 = 0.25;
const DIGIT_GAP: f32 = 0.08;
/// The two lines of the =
const EQUALS_WIDTH: f32 = 1.0;
const EQUALS_OPEN: f32 = 0.45;
const EQUALS_THICKNESS: f32 = 0.13;

/// A tempo that starts in the system that is being drawn
struct Mark {
    x: f32,
    tempo: Tempo,
}

/// Where a mark is that was drawn already
struct Drawn {
    /// Its note, which is the tallest part of it
    note_right: f32,
    note_high: f32,
    /// Its number, and the = in front of it
    right: f32,
    digits_high: f32,
}

impl Drawn {
    /// How high it reaches from `x` on; None when it does not get that far
    fn high_from(&self, x: f32) -> Option<f32> {
        if self.note_right > x {
            Some(self.note_high)
        } else if self.right > x {
            Some(self.digits_high)
        } else {
            None
        }
    }
}

impl Engraver {
    /// Draws every tempo that starts in this system, whichever staff it is written in, over the
    /// top staff, whose bottom line is at `staff`; `times` is where the time signatures are, as a
    /// tempo that starts together with one is over it; returns how high the marks reach, and None
    /// when the font has no such glyph
    pub(super) fn tempos(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        parts: &[Part],
        times: &[f32],
    ) -> Option<f32> {
        let space = lines.space;
        let mut reach = staff + lines.height();
        let mut drawn: Vec<Drawn> = Vec::new();
        for mark in marks(parts, times) {
            let width = self.tempo(&mut Canvas::new(), mark.tempo, mark.x, 0.0, space)? - mark.x;
            let right = mark.x + width;
            let top = &parts[0];
            let mut under =
                highest(&top.boxes, &top.changes, mark.x, right).max(staff + lines.height());
            for before in &drawn {
                if let Some(high) = before.high_from(mark.x - GAP * space) {
                    under = under.max(high);
                }
            }
            // The head reaches lower than the digits
            let note = self
                .outline(smufl::tempo_note(mark.tempo.beat.duration))?
                .bounds;
            let y = under + CLEARANCE * space - NOTE_SCALE * note.y_min;
            self.tempo(canvas, mark.tempo, mark.x, y, space)?;
            let digit = self
                .outline(smufl::small_digits(mark.tempo.per_minute)[0])?
                .bounds;
            let digits_high = y - DIGITS_UNDER_HEAD * space + digit.y_max;
            let note_high = y + NOTE_SCALE * note.y_max;
            reach = reach.max(note_high).max(digits_high);
            drawn.push(Drawn {
                note_right: mark.x + NOTE_SCALE * note.x_max,
                note_high,
                right,
                digits_high,
            });
        }
        Some(reach)
    }

    /// Draws one mark from `x`, with the head of its note at `y`; returns where it ends
    fn tempo(&self, canvas: &mut Canvas, tempo: Tempo, x: f32, y: f32, space: f32) -> Option<f32> {
        let note = smufl::tempo_note(tempo.beat.duration);
        let mut end = x + canvas.scaled_glyph(self, note, x, y, NOTE_SCALE)?;
        for _ in 0..tempo.beat.dots {
            let dot_x = end + DOT_GAP * space;
            end = dot_x + canvas.scaled_glyph(self, smufl::TEMPO_DOT, dot_x, y, NOTE_SCALE)?;
        }

        let base = y - DIGITS_UNDER_HEAD * space;
        let digits = smufl::small_digits(tempo.per_minute);
        let middle = base + self.outline(digits[0])?.bounds.y_max / 2.0;
        let equals = end + GAP * space;
        end = equals + EQUALS_WIDTH * space;
        for line in [
            middle - EQUALS_OPEN / 2.0 * space,
            middle + EQUALS_OPEN / 2.0 * space,
        ] {
            canvas.line(equals, end, line, EQUALS_THICKNESS * space);
        }

        end += GAP * space;
        for digit in digits {
            end += canvas.glyph(self, digit, end, base)? + DIGIT_GAP * space;
        }
        Some(end - DIGIT_GAP * space)
    }
}

/// The tempos of all parts from left to right, those at the same place only once
fn marks(parts: &[Part], times: &[f32]) -> Vec<Mark> {
    let mut marks: Vec<Mark> = Vec::new();
    for part in parts {
        let mut last_left = f32::NEG_INFINITY;
        for event in &part.boxes {
            if let Some(tempo) = event.tempo {
                let mut x = event.left;
                for &time in times {
                    if last_left < time && time < event.left {
                        x = time;
                    }
                }
                marks.push(Mark { x, tempo });
            }
            last_left = event.left;
        }
    }
    marks.sort_by(|mark, other| mark.x.total_cmp(&other.x));
    marks.dedup_by(|mark, before| mark.x == before.x);
    marks
}
