//! Breath marks: commas and caesuras around the top line of a staff, after their note

use std::collections::BTreeSet;

use diana_music::BreathMark;

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::{Part, System};
use crate::Engraver;
use crate::smufl::breath_mark;

/// Between one and what is after it, in staff spaces
const AFTER_BREATH: f32 = 0.5;

impl Engraver {
    /// The breath marks of the staves that have one at this tick, from `x`; where two voices have
    /// different ones they are side by side
    ///
    /// Returns where what is after them goes, which is `x` when there are none
    pub(super) fn breaths(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        let mut marks: BTreeSet<(usize, BreathMark)> = BTreeSet::new();
        for part in parts.iter() {
            marks.extend(part.breaths_at(tick));
        }
        let mut last_staff: Option<usize> = None;
        let mut left = x;
        for (index, mark) in marks {
            if last_staff != Some(index) {
                left = x;
                last_staff = Some(index);
            }
            let glyph = breath_mark(mark);
            let bounds = self.outline(glyph)?.bounds;
            let top = system.staves[index] + system.lines.height();
            // Half of it is over the line, and half of it under
            let y = top - (bounds.y_min + bounds.y_max) / 2.0;
            canvas.glyph(self, glyph, left - bounds.x_min, y)?;
            let right = left + bounds.x_max - bounds.x_min;
            parts[index].graces.push(ChangeBox {
                left,
                right,
                low: y + bounds.y_min,
                high: y + bounds.y_max,
            });
            left = right + AFTER_BREATH * system.lines.space;
            end = end.max(left);
        }
        Some(end)
    }
}
