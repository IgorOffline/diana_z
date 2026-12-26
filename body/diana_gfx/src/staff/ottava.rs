//! The brackets over notes that are written lower than they sound, or under those written higher:
//! an 8 for one octave, 15 for two and 22 for three

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::line::LineGroup;
use crate::{Engraver, smufl};

/// All in staff spaces: how far the end of the bracket points to the notes, and how far
/// everything stays away from the notes and the staff
const HOOK: f32 = 0.8;
const CLEARANCE: f32 = 0.5;
/// Between the number and the first dash
const NUMBER_GAP: f32 = 0.3;
const DASH: f32 = 0.6;
const DASH_GAP: f32 = 0.4;
const THICKNESS: f32 = 0.12;

/// The part of a bracket that is in one system
struct Bracket {
    /// How many octaves lower the notes are written; below 0 they are written higher
    octaves: i32,
    left: f32,
    right: f32,
    has_hook: bool,
}

impl Engraver {
    /// Draws the brackets of these events, which are those of one system on the staff whose bottom
    /// line is at `staff`, and adds their room to `changes`; `open_end` is where the last one ends
    /// if it goes on in the next system, else None; None when the font does not have the numbers
    pub(super) fn ottavas(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
        open_end: Option<f32>,
    ) -> Option<()> {
        let space = lines.space;
        let thickness = THICKNESS * space;
        for bracket in brackets(events, open_end) {
            let number = smufl::ottava(bracket.octaves)?;
            let bounds = self.outline(number)?.bounds;
            let height = bounds.y_max - bounds.y_min;
            let first_dash = bracket.left + bounds.x_max - bounds.x_min + NUMBER_GAP * space;
            // Over a short note there is still one dash
            let right = bracket.right.max(first_dash + DASH * space);

            let half_height = (height / 2.0).max(HOOK * space);
            let away = CLEARANCE * space + half_height;
            let above = bracket.octaves > 0;
            let y = if above {
                let top = staff + lines.height();
                highest(events, changes, bracket.left, right).max(top) + away
            } else {
                lowest(events, changes, bracket.left, right).min(staff) - away
            };
            let number_y = y - (bounds.y_min + bounds.y_max) / 2.0;
            canvas.glyph(self, number, bracket.left - bounds.x_min, number_y)?;
            let mut x = first_dash;
            while x < right {
                canvas.line(x, (x + DASH * space).min(right), y, thickness);
                x += (DASH + DASH_GAP) * space;
            }
            if bracket.has_hook {
                let hook = HOOK * space;
                let hook_y = if above { y - hook } else { y };
                canvas.rect(right - thickness, hook_y, thickness, hook);
            }
            changes.push(ChangeBox {
                left: bracket.left,
                right,
                low: y - half_height,
                high: y + half_height,
            });
        }
        Some(())
    }
}

/// One for all events in a row that are under the same sign, from left to right
fn brackets(events: &[EventBox], open_end: Option<f32>) -> Vec<Bracket> {
    let mut brackets: Vec<Bracket> = Vec::new();
    let mut is_open = false;
    for column in events.chunk_by(|one, other| one.column == other.column) {
        let octaves = column[0].octaves;
        if octaves == 0 {
            is_open = false;
            continue;
        }
        // Two voices share the sign, whichever of them has it
        let mut starts = false;
        let mut left = f32::INFINITY;
        let mut right = f32::NEG_INFINITY;
        for event in column {
            starts = starts || event.starts_octaves;
            left = left.min(event.graces_left);
            right = right.max(event.graces_right);
        }
        if is_open
            && !starts
            && let Some(last) = brackets.last_mut()
        {
            last.right = right;
        } else {
            brackets.push(Bracket {
                octaves,
                left,
                right,
                has_hook: true,
            });
        }
        is_open = true;
    }
    if is_open
        && let Some(end) = open_end
        && let Some(last) = brackets.last_mut()
    {
        last.right = end;
        last.has_hook = false;
    }
    brackets
}
