//! Dynamics, such as p and mf, and hairpins, under their notes

use diana_music::{Dynamic, Hairpin};

use super::canvas::{Canvas, Wedge};
use super::event_box::EventBox;
use super::line::Lines;
use crate::{Engraver, smufl};

/// All in staff spaces: from the bottom line of the staff down to the line the letters stand on;
/// farther when something else is there
const FROM_STAFF: f32 = 2.8;
/// How far everything stays away from what is above it
const CLEARANCE: f32 = 0.4;
/// The middle of a hairpin is this far above the line the letters stand on
const HAIRPIN_MIDDLE: f32 = 0.5;
/// How far its lines are apart at the open end
const HAIRPIN_OPEN: f32 = 1.2;
const HAIRPIN_THICKNESS: f32 = 0.13;
/// Between a hairpin and what comes before and after it
const HAIRPIN_GAP: f32 = 0.4;
/// Every hairpin has room to be at least this long
const MIN_HAIRPIN: f32 = 1.8;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// How much room a hairpin needs after the note it starts at
pub(super) const HAIRPIN_ROOM: f32 = MIN_HAIRPIN + 2.0 * HAIRPIN_GAP;

/// The letters of a dynamic
struct Letters {
    glyph: char,
    left: f32,
    right: f32,
    /// How far they reach under the line they stand on, so below 0
    low: f32,
}

/// Dynamics and hairpins that follow each other, all at one height
struct Row {
    letters: Vec<Letters>,
    wedges: Vec<Wedge>,
}

/// A hairpin whose end is still to come
struct Open {
    hairpin: Hairpin,
    from_x: f32,
    /// Whether it comes from the system before
    is_from_before: bool,
}

/// Where a system ends
#[derive(Clone, Copy)]
pub(super) struct SystemEnd {
    pub(super) x: f32,
    /// Whether the first event of the next system ends a hairpin
    pub(super) ends_hairpin: bool,
}

impl Engraver {
    /// Draws the dynamics and hairpins of these events, which are those of one system on the staff
    /// whose bottom line is at `staff`, and makes their boxes reach them;
    /// `open` is the hairpin that comes from the system before, and the one that goes on in the
    /// next is returned; the outer None is for a font without such glyphs
    pub(super) fn dynamics(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        events: &mut [EventBox],
        open: Option<Hairpin>,
        end: SystemEnd,
    ) -> Option<Option<Hairpin>> {
        if events.is_empty() {
            return Some(open);
        }
        let space = lines.space;
        let gap = HAIRPIN_GAP * space;
        let mut open: Option<Open> = open.map(|hairpin| Open {
            hairpin,
            from_x: events[0].left - FROM_BEFORE * space,
            is_from_before: true,
        });
        let mut row = Row {
            letters: Vec::new(),
            wedges: Vec::new(),
        };
        for index in 0..events.len() {
            let event = &events[index];
            let letters = match event.dynamic {
                Some(dynamic) => Some(self.letters(dynamic, event.center())?),
                None => None,
            };
            if event.ends_hairpin
                && let Some(ended) = open.take()
            {
                let to_x = match &letters {
                    Some(letters) => letters.left - gap,
                    None if event.hairpin.is_some() => event.left - gap,
                    // The silence is no part of it
                    None if event.is_rest() => event.left,
                    None => event.right,
                };
                // One that ends at the first note of a line was already drawn to its end
                if !(ended.is_from_before && index == 0) {
                    row.wedges.push(wedge(&ended, to_x, true, space));
                }
            }
            let mut from_x = event.left;
            if let Some(letters) = letters {
                from_x = letters.right + gap;
                row.letters.push(letters);
            }
            if let Some(hairpin) = event.hairpin {
                open = Some(Open {
                    hairpin,
                    from_x,
                    is_from_before: false,
                });
            }
            if open.is_none() {
                self.row(canvas, lines, staff, events, &row)?;
                row.letters.clear();
                row.wedges.clear();
            }
        }
        if let Some(open) = &open {
            row.wedges
                .push(wedge(open, end.x - gap, end.ends_hairpin, space));
            self.row(canvas, lines, staff, events, &row)?;
        }
        Some(open.map(|open| open.hairpin))
    }

    /// The letters of a dynamic, with their middle at `center`
    fn letters(&self, dynamic: Dynamic, center: f32) -> Option<Letters> {
        let glyph = smufl::dynamic(dynamic);
        let bounds = self.outline(glyph)?.bounds;
        let half_width = (bounds.x_max - bounds.x_min) / 2.0;
        Some(Letters {
            glyph,
            left: center - half_width,
            right: center + half_width,
            low: bounds.y_min,
        })
    }

    /// Draws a row as high as it can be under the events
    fn row(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        staff: f32,
        events: &mut [EventBox],
        row: &Row,
    ) -> Option<()> {
        let space = lines.space;
        // The f is the tallest letter: with room for it everywhere, all of them stand equally low
        // under equal notes
        let letter_height = self.outline(smufl::dynamic(Dynamic::F))?.bounds.y_max;
        let wedge_low = (HAIRPIN_MIDDLE - HAIRPIN_OPEN / 2.0) * space;
        // From where to where each thing is, and how far it reaches under the line
        let mut things: Vec<(f32, f32, f32)> = Vec::new();
        for letters in &row.letters {
            things.push((letters.left, letters.right, letters.low));
        }
        for wedge in &row.wedges {
            things.push((wedge.from_x, wedge.to_x, wedge_low));
        }

        let mut y = staff - FROM_STAFF * space;
        for event in events.iter() {
            for &(left, right, _) in &things {
                if event.left < right && event.right > left {
                    y = y.min(event.low - CLEARANCE * space - letter_height);
                }
            }
        }
        for letters in &row.letters {
            let bounds = self.outline(letters.glyph)?.bounds;
            canvas.glyph(self, letters.glyph, letters.left - bounds.x_min, y)?;
        }
        for wedge in &row.wedges {
            let middle = y + HAIRPIN_MIDDLE * space;
            canvas.hairpin(wedge, middle, HAIRPIN_THICKNESS * space);
        }
        for event in events.iter_mut() {
            for &(left, right, low) in &things {
                if event.left < right && event.right > left {
                    event.include(y + low);
                }
            }
        }
        Some(())
    }
}

/// The part of a hairpin that is in this system: a line break leaves it open there,
/// a third or two thirds as far as at its open end
fn wedge(open: &Open, to_x: f32, ends_here: bool, space: f32) -> Wedge {
    let from = if open.is_from_before { 1.0 / 3.0 } else { 0.0 };
    let to = if ends_here { 1.0 } else { 2.0 / 3.0 };
    let (from, to) = match open.hairpin {
        Hairpin::Crescendo => (from, to),
        Hairpin::Decrescendo => (1.0 - from, 1.0 - to),
    };
    Wedge {
        from_x: open.from_x,
        to_x,
        from_open: from * HAIRPIN_OPEN * space,
        to_open: to * HAIRPIN_OPEN * space,
    }
}
