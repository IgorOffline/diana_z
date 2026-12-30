//! The second note of a trill: a small head without a stem, in parentheses, after its own note

use diana_music::{Event, Pitch};

use super::accidental::AccidentalMemory;
use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::layout::Layout;
use super::line::{LineGroup, Reading, staff_position};
use super::note::{Spot, ledger_lines};
use super::parentheses::Parentheses;
use crate::{Engraver, smufl};

/// How large the head and its accidental are next to others
const SIZE: f32 = 0.63;
/// Between the note and the left parenthesis, and between the accidental and the head, in staff
/// spaces
const GAP: f32 = 0.3;
const ACCIDENTAL_GAP: f32 = 0.2;
/// Those of several voices are side by side when they are not this many staff positions apart
const HEIGHT: i32 = 4;

pub(super) struct TrillHead {
    position: i32,
    /// From the column of its note
    x: f32,
    /// These are from `x`
    accidental: Option<(char, f32)>,
    head_x: f32,
    parentheses: Parentheses,
    /// How large the head and its accidental are
    size: f32,
}

impl TrillHead {
    pub(super) fn end(&self) -> f32 {
        self.x + self.parentheses.end
    }
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// The one after this event, which ends at `heads_end` with all that belongs to it; `glyph` is
    /// its accidental, if it has one; `scale` is how large its note is
    pub(super) fn trill_head(
        &self,
        lines: LineGroup,
        position: i32,
        glyph: Option<char>,
        heads_end: f32,
        scale: f32,
    ) -> Option<TrillHead> {
        let size = scale * SIZE;
        let left = -self.pair_around(lines, (0.0, 0.0), position, scale)?.left;
        let mut head_x = left;
        let mut accidental: Option<(char, f32)> = None;
        if let Some(glyph) = glyph {
            accidental = Some((glyph, left));
            head_x += size * self.width(glyph)? + ACCIDENTAL_GAP * lines.space;
        }
        let right = head_x + size * self.width(smufl::NOTEHEAD_BLACK)?;
        Some(TrillHead {
            position,
            x: heads_end + GAP * lines.space,
            accidental,
            head_x,
            parentheses: self.pair_around(lines, (left, right), position, scale)?,
            size,
        })
    }

    /// Puts those of all voices after the heads and dots of all of them
    pub(super) fn place_shared_trill_heads(
        &self,
        lines: LineGroup,
        notes: &mut [&mut Layout],
    ) -> Option<()> {
        let mut heads_end = 0.0_f32;
        for note in notes.iter() {
            let dots_end = self.dots_end(lines, &note.placed.event, note.dots_left);
            let end = note.heads_end.max(dots_end.unwrap_or(0.0));
            heads_end = heads_end.max(note.x + end.max(note.plucks.end));
        }
        // The position of each one, and where it ends
        let mut placed: Vec<(i32, f32)> = Vec::new();
        for note in notes {
            let Some(trill) = &mut note.trill_head else {
                continue;
            };
            let mut left = heads_end;
            for &(position, end) in &placed {
                if (position - trill.position).abs() < HEIGHT {
                    left = left.max(end);
                }
            }
            trill.x = left + GAP * lines.space - note.x;
            placed.push((trill.position, note.x + trill.end()));
            note.marks_end = note.marks_end.max(trill.end());
        }
        Some(())
    }

    /// Draws the one of a note whose column is at `at`; returns the room that it takes
    pub(super) fn draw_trill_head(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        trill: &TrillHead,
        at: Spot,
    ) -> Option<ChangeBox> {
        let x = at.x + trill.x;
        let y = lines.y(at.staff, trill.position);
        let half_height = lines.space / 2.0;
        let size = trill.size;
        let mut room = ChangeBox {
            left: x,
            right: at.x + trill.end(),
            low: y - half_height,
            high: y + half_height,
        };
        if let Some((glyph, sign_x)) = trill.accidental {
            canvas.scaled_glyph(self, glyph, x + sign_x, y, size)?;
            let bounds = self.outline(glyph)?.bounds;
            room.include(y + size * bounds.y_min);
            room.include(y + size * bounds.y_max);
        }
        let head = size * self.width(smufl::NOTEHEAD_BLACK)?;
        let head_x = x + trill.head_x;
        ledger_lines(canvas, lines, head_x, at.staff, trill.position, head, size);
        canvas.scaled_glyph(self, smufl::NOTEHEAD_BLACK, head_x, y, size)?;
        self.draw_parentheses(
            canvas,
            lines,
            &trill.parentheses,
            Spot { x, staff: at.staff },
            1.0,
        )?;
        Some(room)
    }
}

/// The place of the second note of this event's trill, and its accidental if it needs one, which
/// then holds for later notes too, unless a note of the event is on the same line or space; None
/// without such a note
///
/// `before` has the accidentals before the event, and `written` those with its own
pub(super) fn trill_sign(
    event: &Event,
    reading: Reading,
    before: &AccidentalMemory,
    written: &mut AccidentalMemory,
) -> Option<(i32, Option<char>)> {
    let note = event.trill_note()?;
    let glyph = before.trill_sign(note.pitch, note.shows_accidental);
    if !has_same_line(event.pitches(), note.pitch) {
        written.add_trill_note(note.pitch, event.ticks());
    }
    Some((staff_position(reading, note.pitch), glyph))
}

pub(super) fn has_same_line(pitches: &[Pitch], wanted: Pitch) -> bool {
    for pitch in pitches {
        if pitch.diatonic_index() == wanted.diatonic_index() {
            return true;
        }
    }
    false
}
