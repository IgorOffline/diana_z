//! Notes and rests: their glyphs, ledger lines, dots and ties

use diana_music::{Duration, Length, Pitch};

use super::beam::{BeamedNote, STEM_FROM_HEAD, STEM_THICKNESS, beam_group};
use super::canvas::Canvas;
use super::line::{Lines, staff_position};
use super::placed::PlacedEvent;
use super::{Part, System};
use crate::smufl::AUGMENTATION_DOT;
use crate::{Engraver, smufl};

/// Between a head or rest and its first dot, in staff spaces
const DOT_GAP: f32 = 0.3;
/// From one dot to the next
const DOT_ADVANCE: f32 = 0.5;
/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;

/// Where a tie begins: after the tied note's head (or dots), at the height of its head
#[derive(Clone, Copy)]
pub(super) struct TieStart {
    x: f32,
    y: f32,
    stem_up: bool,
    system: usize,
}

/// Where a note or rest goes, and the accidental in front of it
#[derive(Clone, Copy)]
pub(super) struct Spot {
    pub(super) x: f32,
    pub(super) staff: f32,
    pub(super) accidental: Option<char>,
    pub(super) accidental_advance: f32,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// Draws one note or rest with its dots, and the tie that ends or starts at it;
    /// returns how far it reaches to the right of `at.x`
    pub(super) fn event(
        &self,
        canvas: &mut Canvas,
        system: &System,
        placed: PlacedEvent,
        at: Spot,
        part: &mut Part,
    ) -> Option<f32> {
        let length = placed.event.length();
        match placed.event.pitch() {
            Some(pitch) => self.note(canvas, system, placed, pitch, at, part),
            None => self.rest(canvas, system.lines, length, at),
        }
    }

    /// A beamed note waits in the part until the last of its group draws the stems and beams
    fn note(
        &self,
        canvas: &mut Canvas,
        system: &System,
        placed: PlacedEvent,
        pitch: Pitch,
        at: Spot,
        part: &mut Part,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let length = placed.event.length();
        let position = staff_position(pitch);
        let y = at.staff + position as f32 * space / 2.0;
        if let Some(accidental) = at.accidental {
            canvas.glyph(self, accidental, at.x - at.accidental_advance, y)?;
        }

        // Below the middle line the stem goes up, on it or above it down, so it stays on the staff;
        // a beamed group goes the way its note farthest from the middle line needs
        let stem_up = match placed.beam {
            Some(role) => role.stem_up,
            None => position < lines.middle_position(),
        };
        let notehead = smufl::notehead(length.duration);
        let head = self.width(notehead)?;
        let mut width;
        if let Some(role) = placed.beam {
            canvas.glyph(self, notehead, at.x, y)?;
            width = head;
            part.beam
                .push(beamed_note(at.x, y, head, stem_up, length, space));
            if role.last {
                beam_group(canvas, lines, at.staff, &part.beam, stem_up);
                part.beam.clear();
            }
        } else {
            let note = smufl::staff_note(length.duration, stem_up);
            width = canvas.glyph(self, note, at.x, y)?;
        }
        ledger_lines(canvas, lines, at, position, head);

        // The next tie starts after the dots, or over the head when there are none
        let mut tie_x = at.x + 0.75 * head;
        if length.dots > 0 {
            // A dot sits in a space: a note on a line has its dot moved up into the space above
            let is_on_line = position % 2 == 0;
            let dot_y = if is_on_line { y + space / 2.0 } else { y };
            let end = self.dots(canvas, length, at.x + head + DOT_GAP * space, dot_y, space)?;
            width = width.max(end - at.x);
            tie_x = end;
        }

        if placed.tied_from_before {
            if let Some(start) = part.tie {
                end_tie(canvas, system, start, at.x + 0.25 * head, y, stem_up);
            }
            part.tie = None;
        }
        if placed.event.is_tied() {
            part.tie = Some(TieStart {
                x: tie_x,
                y,
                stem_up,
                system: system.index,
            });
        }
        Some(width)
    }

    fn rest(&self, canvas: &mut Canvas, lines: Lines, length: Length, at: Spot) -> Option<f32> {
        let space = lines.space;
        let middle = at.staff + lines.height() / 2.0;
        // A whole rest hangs from the line above the middle; the others are centered on it
        let y = if length.duration == Duration::Whole {
            middle + space
        } else {
            middle
        };
        let width = canvas.glyph(self, smufl::staff_rest(length.duration), at.x, y)?;
        if length.dots == 0 {
            return Some(width);
        }
        let dot_x = at.x + width + DOT_GAP * space;
        let end = self.dots(canvas, length, dot_x, middle + space / 2.0, space)?;
        Some(width.max(end - at.x))
    }

    /// Draws the length's dots from `x`; returns where the last one ends
    fn dots(&self, canvas: &mut Canvas, length: Length, x: f32, y: f32, space: f32) -> Option<f32> {
        let mut end = x;
        for dot in 0..length.dots {
            let dot_x = x + dot as f32 * DOT_ADVANCE * space;
            end = dot_x + canvas.glyph(self, AUGMENTATION_DOT, dot_x, y)?;
        }
        Some(end)
    }
}

/// Where the stem of a beamed note starts, when its head is at `x` and `y`
fn beamed_note(x: f32, y: f32, head: f32, stem_up: bool, length: Length, space: f32) -> BeamedNote {
    let sixteenth = length.duration == Duration::Sixteenth;
    if stem_up {
        BeamedNote {
            stem_x: x + head - STEM_THICKNESS * space,
            stem_y: y + STEM_FROM_HEAD * space,
            sixteenth,
        }
    } else {
        BeamedNote {
            stem_x: x,
            stem_y: y + -STEM_FROM_HEAD * space,
            sixteenth,
        }
    }
}

/// The short lines that lead to a note above or below the staff
fn ledger_lines(canvas: &mut Canvas, lines: Lines, at: Spot, position: i32, head: f32) {
    // The first line above the staff, and the first one below it
    for ledger in lines.top_position() + 2..=position {
        ledger_line(canvas, lines, at, ledger, head);
    }
    for ledger in position..=-2 {
        ledger_line(canvas, lines, at, ledger, head);
    }
}

fn ledger_line(canvas: &mut Canvas, lines: Lines, at: Spot, ledger: i32, head: f32) {
    // Lines are at the even positions, and spaces at the odd ones
    if ledger % 2 != 0 {
        return;
    }
    let space = lines.space;
    canvas.line(
        at.x - 0.4 * space,
        at.x + head + 0.4 * space,
        at.staff + ledger as f32 * space / 2.0,
        lines.thickness,
    );
}

/// The tie from `start` to the note at `to_x` and `y`
fn end_tie(
    canvas: &mut Canvas,
    system: &System,
    start: TieStart,
    to_x: f32,
    y: f32,
    stem_up: bool,
) {
    let space = system.lines.space;
    // It curves away from the stems: below when both notes' stems are up, above otherwise
    let above = !(start.stem_up && stem_up);
    let from_head = if above { TIE_FROM_HEAD } else { -TIE_FROM_HEAD };
    let from_y = start.y + from_head * space;
    if start.system == system.index {
        canvas.tie(start.x, to_x, from_y, space, above);
    } else {
        let to_y = y + from_head * space;
        canvas.tie(start.x, start.x + HALF_TIE * space, from_y, space, above);
        canvas.tie(to_x - HALF_TIE * space, to_x, to_y, space, above);
    }
}
