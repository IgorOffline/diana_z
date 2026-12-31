//! Breath marks: commas and caesuras around the top line of a staff, after their note

use std::collections::BTreeSet;

use super::ink::Ink;
use diana_music::BreathMark;

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::size::scale;
use super::{Part, System};
use crate::Engraver;
use crate::smufl::breath_mark;

const AFTER_BREATH: f32 = 0.5;

#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub(super) struct Breath {
    pub(super) staff: usize,
    pub(super) mark: BreathMark,
    pub(super) size: i8,
    pub(super) ink: Ink,
}

impl Engraver {
    /// The breath marks of the staves that have one at this tick, from `x`; where two voices have
    /// different ones they are side by side
    pub(super) fn breaths(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        let mut marks: BTreeSet<Breath> = BTreeSet::new();
        for part in parts.iter() {
            marks.extend(part.breaths_at(tick));
        }
        let mut last_staff: Option<usize> = None;
        let mut left = x;
        for breath in marks {
            let staff = breath.staff;
            if last_staff != Some(staff) {
                left = x;
                last_staff = Some(staff);
            }
            let glyph = breath_mark(breath.mark);
            let bounds = self.outline(glyph)?.bounds;
            let scale = scale(breath.size);
            let top = system.top_line(staff);
            let y = top - scale * (bounds.y_min + bounds.y_max) / 2.0;
            canvas.dip(breath.ink.hidden_if(system.lines_of(staff).is_row()));
            canvas.scaled_glyph(self, glyph, left - scale * bounds.x_min, y, scale)?;
            canvas.hide(false);
            let right = left + scale * (bounds.x_max - bounds.x_min);
            parts[staff].graces.push(ChangeBox {
                left,
                right,
                low: y + scale * bounds.y_min,
                high: y + scale * bounds.y_max,
            });
            left = right + AFTER_BREATH * system.lines.space;
            end = end.max(left);
        }
        Some(end)
    }
}
