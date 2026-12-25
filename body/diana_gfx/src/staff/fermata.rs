//! Fermatas, over everything else on their staff

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest};
use super::line::Lines;
use crate::Engraver;
use crate::smufl::FERMATA;

/// Between a fermata and what is under it, in staff spaces
const CLEARANCE: f32 = 0.45;
/// Two that are not this far apart stand at different heights
const GAP: f32 = 0.2;
/// Half of its width or a bit more, in staff spaces: it is wider than a head
pub(super) const FERMATA_REACH: f32 = 1.4;

/// Where a fermata is that was drawn already
struct Drawn {
    right: f32,
    low: f32,
    high: f32,
}

impl Engraver {
    /// Draws the fermatas of these events, which are those of one system on the staff whose bottom
    /// line is at `staff`, and makes the boxes under them reach them;
    /// None when the font has no fermata
    pub(super) fn fermatas(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        events: &mut [EventBox],
        changes: &[ChangeBox],
    ) -> Option<()> {
        let mut last: Option<Drawn> = None;
        for index in 0..events.len() {
            if !events[index].has_fermata {
                continue;
            }
            let bounds = self.outline(FERMATA)?.bounds;
            let center = events[index].center();
            let half_width = (bounds.x_max - bounds.x_min) / 2.0;
            let left = center - half_width;
            let right = center + half_width;

            let under = highest(events, changes, left, right).max(staff + lines.height());
            let height = bounds.y_max - bounds.y_min;
            let mut low = under + CLEARANCE * lines.space;
            if let Some(last) = &last
                && last.right + GAP * lines.space > left
                && last.high > low
                && last.low < low + height
            {
                low = last.high + CLEARANCE * lines.space;
            }
            let high = low + height;
            canvas.glyph(self, FERMATA, left - bounds.x_min, low - bounds.y_min)?;
            last = Some(Drawn { right, low, high });
            for event in events.iter_mut() {
                if event.left < right && event.right > left {
                    event.include(high);
                }
            }
        }
        Some(())
    }
}
