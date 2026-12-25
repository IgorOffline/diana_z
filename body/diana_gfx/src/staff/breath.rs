//! Breath marks: commas around the top line of a staff, after the note that a breath follows

use std::collections::BTreeSet;

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::{Part, System};
use crate::Engraver;
use crate::smufl::BREATH_MARK;

/// Between one and what is after it, in staff spaces
const AFTER_BREATH: f32 = 0.5;

impl Engraver {
    /// The breath marks of the staves that have one at this tick, from `x`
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
        let mut staves: BTreeSet<usize> = BTreeSet::new();
        for part in parts.iter() {
            staves.extend(part.breath_at(tick));
        }
        for index in staves {
            let bounds = self.outline(BREATH_MARK)?.bounds;
            let top = system.staves[index] + system.lines.height();
            // Half of it is over the line, and half of it under
            let y = top - (bounds.y_min + bounds.y_max) / 2.0;
            canvas.glyph(self, BREATH_MARK, x - bounds.x_min, y)?;
            let right = x + bounds.x_max - bounds.x_min;
            parts[index].graces.push(ChangeBox {
                left: x,
                right,
                low: y + bounds.y_min,
                high: y + bounds.y_max,
            });
            end = end.max(right + AFTER_BREATH * system.lines.space);
        }
        Some(end)
    }
}
