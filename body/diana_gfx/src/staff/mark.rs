//! Rehearsal marks, such as A, B and C, over the barlines of the top staff

use std::collections::BTreeMap;

use diana_music::{Mark, MarkLine, MarkLook, MarkSide, TimeMark};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::ink::Ink;
use super::jump::lowest_of_all;
use super::part::all_events;
use super::text::TextSpace;
use super::{Part, PlaceMap, System};
use crate::Engraver;

/// They are this much larger than other words
const SCALE: f32 = 1.25;
/// In staff spaces: between a mark and what is under it
const CLEARANCE: f32 = 0.8;
const GAP: f32 = 0.4;
/// Between the lines of a column, which are closer to each other than those of other words
const LINE_SKIP: f32 = 2.0 / SCALE;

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
        let measure = TextSpace {
            space: SCALE * lines.space,
            staff_space: lines.space,
            line_skip: LINE_SKIP,
        };
        let top = system.top();
        let mut reach = system.barline_top(top);
        for (tick, (mark, look)) in marks(parts, system, false) {
            let words = mark.parts();
            let at_zero = self.parts(&mut Canvas::new(), &words, 0.0, 0.0, measure)?;
            let left = mark_left(system, places, tick, look, at_zero.right);
            let right = left + at_zero.right;
            let low = free_height(system, &parts[top], places, tick, left, right);
            let before = canvas.dip(Ink {
                offset: look.offset,
                ..Ink::PLAIN
            });
            let drawn = self.parts(canvas, &words, left, low - at_zero.low, measure)?;
            canvas.dip(before);
            parts[top].changes.push(ChangeBox {
                left,
                right,
                low,
                high: drawn.high,
            });
            reach = reach.max(drawn.high);
        }
        Some(reach)
    }

    /// The same for those under the bottom staff; `room` is what is under it already, and gets them
    /// too
    pub(super) fn marks_under(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        places: &PlaceMap,
        room: &mut Vec<ChangeBox>,
    ) -> Option<()> {
        let lines = system.lines;
        let measure = TextSpace {
            space: SCALE * lines.space,
            staff_space: lines.space,
            line_skip: LINE_SKIP,
        };
        let staff = system.staves[system.bottom()];
        for (tick, (mark, look)) in marks(parts, system, true) {
            let words = mark.parts();
            let at_zero = self.parts(&mut Canvas::new(), &words, 0.0, 0.0, measure)?;
            let left = mark_left(system, places, tick, look, at_zero.right);
            let right = left + at_zero.right;
            let gap = GAP * lines.space;
            let mut high = staff.min(lowest_of_all(parts, room, left - gap, right + gap));
            high -= CLEARANCE * lines.space;
            let before = canvas.dip(Ink {
                offset: look.offset,
                ..Ink::PLAIN
            });
            let drawn = self.parts(canvas, &words, left, high - at_zero.high, measure)?;
            canvas.dip(before);
            room.push(ChangeBox {
                left,
                right,
                low: drawn.low,
                high,
            });
        }
        Some(())
    }
}

/// Where a mark that is this wide starts, but not in front of the staff
fn mark_left(system: &System, places: &PlaceMap, tick: u32, look: MarkLook, width: f32) -> f32 {
    if let Some(place) = look.at_time
        && let Some(&time) = places.times.get(&tick)
    {
        let left = match place {
            TimeMark::Before => time - width,
            TimeMark::Over => time - width / 2.0,
            TimeMark::From => time,
        };
        return left.max(0.0);
    }
    let Some(side) = look.side else {
        return centered(system, places, tick, width);
    };
    let place = middle(system, places, tick).unwrap_or(places.start);
    let left = match side {
        MarkSide::Left => place - width,
        MarkSide::Middle => place - width / 2.0,
        MarkSide::Right => place,
    };
    left.max(0.0)
}

/// Where something this wide starts, so that it is in the middle of the barline or the start of the
/// note at this tick, but not in front of the staff; at the start of a line it is after the key
pub(super) fn centered(system: &System, places: &PlaceMap, tick: u32, width: f32) -> f32 {
    match middle(system, places, tick) {
        Some(middle) => (middle - width / 2.0).max(0.0),
        None => places.start,
    }
}

/// The middle of that barline or note start; None at the start of a line without a repeat sign
fn middle(system: &System, places: &PlaceMap, tick: u32) -> Option<f32> {
    let edge = if tick > system.start {
        places.edges.get(&tick)?
    } else {
        places.start_barline.as_ref()?
    };
    Some((edge.left + edge.right) / 2.0)
}

/// The height above which nothing is over the top staff between `left` and `right`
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
    under = under.max(system.barline_top(system.top()));
    if tick == system.start {
        let is_after_clef = left >= places.start;
        under = under.max(if is_after_clef {
            places.key_reach
        } else {
            places.start_reach
        });
    }
    under + CLEARANCE * space
}

/// The marks of all parts in this system that are under the staves, or over them, by their ticks,
/// those at the same tick only once
fn marks(parts: &[Part], system: &System, are_under: bool) -> BTreeMap<u32, (Mark, MarkLook)> {
    let all = all_events(parts);
    let first = all.iter().map(|(tick, _)| *tick).min();
    let mut marks: BTreeMap<u32, (Mark, MarkLook)> = BTreeMap::new();
    for (tick, placed) in all {
        let event = &placed.event;
        let look = event.mark_look();
        let is_here = if tick == system.start {
            look.line != MarkLine::Last || first == Some(tick)
        } else if tick == system.end {
            look.line != MarkLine::Next
        } else {
            tick > system.start && tick < system.end
        };
        if is_here && let Some(mark) = event.mark() {
            marks.insert(tick, (mark.clone(), look));
        }
        let end = tick + event.ticks();
        if end > system.start
            && end <= system.end
            && let Some(last) = event.end_mark()
        {
            marks.insert(end, (last.mark.clone(), last.look));
        }
    }
    marks.retain(|_, (_, look)| look.is_under == are_under);
    marks
}
