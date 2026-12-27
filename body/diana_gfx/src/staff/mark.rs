//! Rehearsal marks, such as A, B and C, over the barlines of the top staff

use std::collections::BTreeMap;

use diana_music::Mark;

use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::part::all_events;
use super::text::text;
use super::{Part, PlaceMap, System};
use crate::Engraver;

/// They are this much larger than other words
const SCALE: f32 = 1.25;
/// In staff spaces: between a mark and what is under it
const CLEARANCE: f32 = 0.8;
/// Between two marks next to each other
const GAP: f32 = 0.4;

impl Engraver {
    /// Draws the marks of this system, whichever staff they are written in, over everything else
    /// at the top staff; returns how high the marks reach, and None when a font has no such letter
    pub(super) fn marks(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        places: &PlaceMap,
    ) -> Option<f32> {
        let lines = system.lines;
        let size = SCALE * lines.space;
        let mut reach = system.staves[0] + lines.height();
        for (tick, mark) in marks(parts, system) {
            let font = match mark {
                Mark::Number(_) => self.fonts.bold_text.as_ref(),
                Mark::Words(_) => self.fonts.text.as_ref(),
            };
            let words = mark.text();
            let at_zero = text(&mut Canvas::new(), font, &words, 0.0, 0.0, size)?;
            let left = centered(system, places, tick, at_zero.right);
            let right = left + at_zero.right;
            let low = free_height(system, &parts[0], places, tick, left, right);
            let drawn = text(canvas, font, &words, left, low - at_zero.low, size)?;
            parts[0].changes.push(ChangeBox {
                left,
                right,
                low,
                high: drawn.high,
            });
            reach = reach.max(drawn.high);
        }
        Some(reach)
    }
}

/// Where something this wide starts, so that it is in the middle of the barline or the start of the
/// note at this tick, but not in front of the staff
pub(super) fn centered(system: &System, places: &PlaceMap, tick: u32, width: f32) -> f32 {
    match places.edges.get(&tick) {
        Some(edge) if tick > system.start => ((edge.left + edge.right - width) / 2.0).max(0.0),
        _ => 0.0,
    }
}

/// The height from which on there is nothing over the top staff between `left` and `right`
pub(super) fn free_height(
    system: &System,
    top: &Part,
    places: &PlaceMap,
    tick: u32,
    left: f32,
    right: f32,
) -> f32 {
    let space = system.lines.space;
    let gap = GAP * space;
    let mut under = highest(&top.voices[0].boxes, &top.changes, left - gap, right + gap);
    under = under.max(system.staves[0] + system.lines.height());
    if tick == system.start {
        under = under.max(places.start_reach);
    }
    under + CLEARANCE * space
}

/// The marks of all parts by their ticks, those at the same tick only once
fn marks(parts: &[Part], system: &System) -> BTreeMap<u32, Mark> {
    let mut marks: BTreeMap<u32, Mark> = BTreeMap::new();
    for (tick, placed) in all_events(parts) {
        if (system.start..system.end).contains(&tick)
            && let Some(mark) = placed.event.mark()
        {
            marks.insert(tick, mark.clone());
        }
    }
    marks
}
