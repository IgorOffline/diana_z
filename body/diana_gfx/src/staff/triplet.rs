//! The 3 of a triplet, in a bracket unless a beam already shows which notes belong together

use diana_music::TripletPart;

use super::canvas::Canvas;
use super::event_box::EventBox;
use super::line::Lines;
use crate::Engraver;
use crate::smufl::TRIPLET_DIGIT;

/// All in staff spaces: how far the ends of the bracket point to the notes,
/// and how far everything stays away from the notes and the staff
const HOOK: f32 = 0.7;
const CLEARANCE: f32 = 0.4;
/// Between the 3 and the bracket on both sides of it
const DIGIT_GAP: f32 = 0.3;
const BRACKET_THICKNESS: f32 = 0.12;

impl Engraver {
    /// Draws the 3 of every triplet in these events, which are those of one system on the staff
    /// whose bottom line is at `staff`, and makes their boxes reach it;
    /// None when the font has no 3
    pub(super) fn triplets(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        events: &mut [EventBox],
    ) -> Option<()> {
        let mut start: Option<usize> = None;
        for index in 0..events.len() {
            if events[index].triplet.is_none() {
                continue;
            }
            let first = *start.get_or_insert(index);
            if events[index].triplet == Some(TripletPart::Last) {
                self.triplet(canvas, lines, staff, &mut events[first..=index])?;
                start = None;
            }
        }
        Some(())
    }

    /// The 3 goes where the stems of most of the notes go, outside of the staff
    fn triplet(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        notes: &mut [EventBox],
    ) -> Option<()> {
        let space = lines.space;
        let above = is_above(notes);
        let mut low = staff;
        let mut high = staff + lines.height();
        for note in notes.iter() {
            low = low.min(note.low);
            high = high.max(note.high);
        }
        let bounds = self.outline(TRIPLET_DIGIT)?.bounds;
        let half_digit = (bounds.y_max - bounds.y_min) / 2.0;
        let away = CLEARANCE * space + half_digit.max(HOOK * space);
        let y = if above { high + away } else { low - away };

        let left = notes[0].left;
        let right = notes[notes.len() - 1].right;
        let middle = (left + right) / 2.0;
        let digit_x = middle - (bounds.x_min + bounds.x_max) / 2.0;
        let digit_y = y - (bounds.y_min + bounds.y_max) / 2.0;
        canvas.glyph(self, TRIPLET_DIGIT, digit_x, digit_y)?;
        for note in notes.iter_mut() {
            note.include(if above {
                y + half_digit
            } else {
                y - half_digit
            });
        }
        if has_own_beam(notes) {
            return Some(());
        }

        let thickness = BRACKET_THICKNESS * space;
        let half_gap = (bounds.x_max - bounds.x_min) / 2.0 + DIGIT_GAP * space;
        if middle - half_gap > left {
            canvas.line(left, middle - half_gap, y, thickness);
            canvas.line(middle + half_gap, right, y, thickness);
        }
        let hook = HOOK * space;
        let hook_y = if above { y - hook } else { y };
        canvas.rect(left, hook_y, thickness, hook);
        canvas.rect(right - thickness, hook_y, thickness, hook);
        Some(())
    }
}

/// Whether at least half of the notes have their stems up; the rests do not count
fn is_above(notes: &[EventBox]) -> bool {
    let mut up = 0;
    let mut down = 0;
    for note in notes {
        match note.stem_up {
            Some(true) => up += 1,
            Some(false) => down += 1,
            None => {}
        }
    }
    up >= down
}

/// Whether one beam joins all of these notes and no others
fn has_own_beam(notes: &[EventBox]) -> bool {
    for (index, note) in notes.iter().enumerate() {
        let is_first = index == 0;
        let is_last = index == notes.len() - 1;
        match note.beam {
            Some(role) if role.first == is_first && role.last == is_last => {}
            _ => return false,
        }
    }
    true
}
