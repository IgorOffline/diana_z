//! Breath marks: commas and caesuras around the top line of a staff, after their note

use std::collections::BTreeSet;

use diana_music::BreathMark;

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::size::scale;
use super::{Part, System};
use crate::Engraver;
use crate::smufl::breath_mark;

const AFTER_BREATH: f32 = 0.5;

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
        let mut marks: BTreeSet<(usize, BreathMark, i8)> = BTreeSet::new();
        for part in parts.iter() {
            marks.extend(part.breaths_at(tick));
        }
        let mut last_staff: Option<usize> = None;
        let mut left = x;
        for (index, mark, size) in marks {
            if last_staff != Some(index) {
                left = x;
                last_staff = Some(index);
            }
            let glyph = breath_mark(mark);
            let bounds = self.outline(glyph)?.bounds;
            let scale = scale(size);
            let top = system.staves[index] + system.lines.height();
            let y = top - scale * (bounds.y_min + bounds.y_max) / 2.0;
            canvas.scaled_glyph(self, glyph, left - scale * bounds.x_min, y, scale)?;
            let right = left + scale * (bounds.x_max - bounds.x_min);
            parts[index].graces.push(ChangeBox {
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
