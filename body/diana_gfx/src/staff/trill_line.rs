//! Trills over several notes: tr with a wavy line up to the note that ends it

use diana_music::{Side, Technique};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use crate::{Engraver, smufl};

/// Between it and what is next to it, in staff spaces
const CLEARANCE: f32 = 0.45;
/// How far it stays away from the note that ends it, and from a barline
const BEFORE_NOTE: f32 = 0.8;
const BEFORE_BARLINE: f32 = 0.3;

/// A trill whose end is still to come
#[derive(Clone, Copy)]
pub(super) struct OpenTrill {
    side: Side,
    /// The staff that it is on
    staff: usize,
}

/// The part of a trill that is in one system
struct Part {
    trill: OpenTrill,
    /// The middle of the tr
    center: f32,
    right: f32,
}

impl Engraver {
    /// Draws the trills over these events, which are those of one voice in the system, beyond all
    /// that is in the `room` of their staff, and adds them to it; `open` is the one that comes from
    /// the system before, and `end` is where the last barline starts; returns the one that goes on
    /// in the next system
    ///
    /// The outer None is for a font without such glyphs
    pub(super) fn trill_lines(
        &self,
        canvas: &mut Canvas,
        system: &System,
        events: &[EventBox],
        room: &mut [Vec<ChangeBox>],
        open: Option<OpenTrill>,
        end: f32,
    ) -> Option<Option<OpenTrill>> {
        let space = system.lines.space;
        if events.is_empty() {
            return Some(open);
        }
        let mut parts: Vec<Part> = Vec::new();
        let mut open = open;
        let mut center = events[0].center();
        for (index, event) in events.iter().enumerate() {
            if event.ends_trill_line
                && let Some(trill) = open.take()
                // One that ends at the first note of a line was already drawn to its end
                && index > 0
            {
                let right = match event.barline_before {
                    Some(barline) => barline - BEFORE_BARLINE * space,
                    None => event.start.min(event.signs_left) - BEFORE_NOTE * space,
                };
                parts.push(Part {
                    trill,
                    center,
                    right,
                });
            }
            if let Some(side) = event.trill_line {
                open = Some(OpenTrill {
                    side,
                    staff: event.staff,
                });
                center = event.center();
            }
        }
        if let Some(trill) = open {
            parts.push(Part {
                trill,
                center,
                right: end - BEFORE_BARLINE * space,
            });
        }
        for part in parts {
            let staff = part.trill.staff;
            let taken = self.trill_line(canvas, system, &part, &room[staff])?;
            room[staff].push(taken);
        }
        Some(open)
    }

    /// Draws one; returns the room it takes
    fn trill_line(
        &self,
        canvas: &mut Canvas,
        system: &System,
        part: &Part,
        room: &[ChangeBox],
    ) -> Option<ChangeBox> {
        let space = system.lines.space;
        let trill = smufl::technique(Technique::Trill);
        let bounds = self.outline(trill)?.bounds;
        let width = bounds.x_max - bounds.x_min;
        let left = part.center - width / 2.0;
        let line_left = left + width;
        let wave = self.advance(smufl::TRILL_WAVE)?;
        // Only whole ones
        let waves = ((part.right - line_left) / wave).max(0.0) as usize;
        let right = line_left + waves as f32 * wave;

        let bottom_line = system.staves[part.trill.staff];
        let bottom = match part.trill.side {
            Side::Above => {
                let top_line = bottom_line + system.lines.height();
                highest(&[], room, left, right).max(top_line) + CLEARANCE * space
            }
            Side::Below => {
                let height = bounds.y_max - bounds.y_min;
                lowest(&[], room, left, right).min(bottom_line) - CLEARANCE * space - height
            }
        };
        // The font has the waves at the right height next to a tr on the same line
        let base = bottom - bounds.y_min;
        canvas.glyph(self, trill, left - bounds.x_min, base)?;
        for index in 0..waves {
            let x = line_left + index as f32 * wave;
            canvas.glyph(self, smufl::TRILL_WAVE, x, base)?;
        }
        Some(ChangeBox {
            left,
            right,
            low: bottom,
            high: base + bounds.y_max,
        })
    }
}
