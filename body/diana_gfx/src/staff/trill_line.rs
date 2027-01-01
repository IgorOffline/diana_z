//! Trills over several notes: tr with a wavy line up to the note that ends it, which can be a small
//! one

use diana_music::{Side, Technique};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, SmallNote, highest, lowest};
use crate::{Engraver, smufl};

const CLEARANCE: f32 = 0.45;
/// How far it stays away from the note that ends it, and from a barline
const BEFORE_NOTE: f32 = 0.8;
const BEFORE_BARLINE: f32 = 0.3;

#[derive(Clone, Copy)]
pub(super) struct OpenTrill {
    side: Side,
    staff: usize,
    /// How large its sign and its line are
    scale: f32,
    /// How much earlier the line ends than usual, in hundredths of a staff space
    padding: i32,
}

impl OpenTrill {
    /// Where its line ends that would end at `x`
    fn end(&self, x: f32, space: f32) -> f32 {
        x - self.padding as f32 / 100.0 * space
    }
}

struct Part {
    trill: OpenTrill,
    center: f32,
    right: f32,
}

fn trill_end(notes: &[SmallNote]) -> Option<&SmallNote> {
    notes.iter().find(|small| small.event.ends_trill_line())
}

impl Engraver {
    /// Draws the trills over these events, which are those of one voice in the system, beyond all
    /// that is in the `room` of their staff, and adds them to it; `open` is the one that comes from
    /// the system before, and `end` is where the last barline starts; returns the one that goes on
    /// in the next system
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
            if let Some(small) = trill_end(&event.grace_notes)
                && let Some(trill) = open.take()
                && index > 0
            {
                parts.push(Part {
                    trill,
                    center,
                    right: trill.end(small.room.left - BEFORE_NOTE * space, space),
                });
            }
            if event.ends_trill_line
                && let Some(trill) = open.take()
                && index > 0
            {
                let right = match event.barline_before {
                    Some(barline) => barline - BEFORE_BARLINE * space,
                    None => event.start.min(event.signs_left) - BEFORE_NOTE * space,
                };
                parts.push(Part {
                    trill,
                    center,
                    right: trill.end(right, space),
                });
            }
            if let Some(side) = event.trill_line {
                open = Some(OpenTrill {
                    side,
                    staff: event.staff,
                    scale: event.scale,
                    padding: event.trill_padding,
                });
                center = event.center();
            }
            if let Some(small) = trill_end(&event.small_notes)
                && let Some(trill) = open.take()
            {
                parts.push(Part {
                    trill,
                    center,
                    right: trill.end(small.room.left - BEFORE_NOTE * space, space),
                });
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

    fn trill_line(
        &self,
        canvas: &mut Canvas,
        system: &System,
        part: &Part,
        room: &[ChangeBox],
    ) -> Option<ChangeBox> {
        let space = system.lines.space;
        let trill = smufl::technique(Technique::Trill)?;
        let bounds = self.outline(trill)?.bounds;
        let scale = part.trill.scale;
        let width = scale * (bounds.x_max - bounds.x_min);
        let left = part.center - width / 2.0;
        let line_left = left + width;
        let wave = scale * self.advance(smufl::TRILL_WAVE)?;
        let waves = ((part.right - line_left) / wave).max(0.0) as usize;
        let right = line_left + waves as f32 * wave;

        let bottom_line = system.staves[part.trill.staff];
        let bottom = match part.trill.side {
            Side::Above => {
                let top_line = system.top_line(part.trill.staff);
                highest(&[], room, left, right).max(top_line) + CLEARANCE * space
            }
            Side::Below => {
                let height = scale * (bounds.y_max - bounds.y_min);
                lowest(&[], room, left, right).min(bottom_line) - CLEARANCE * space - height
            }
        };
        let base = bottom - scale * bounds.y_min;
        canvas.scaled_glyph(self, trill, left - scale * bounds.x_min, base, scale)?;
        for index in 0..waves {
            let x = line_left + index as f32 * wave;
            canvas.scaled_glyph(self, smufl::TRILL_WAVE, x, base, scale)?;
        }
        Some(ChangeBox {
            left,
            right,
            low: bottom,
            high: base + scale * bounds.y_max,
        })
    }
}
