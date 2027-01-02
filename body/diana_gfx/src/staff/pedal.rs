//! Where the right pedal of a piano goes down, a Ped., and where it goes up again, a star

use diana_music::{Event, Pedal, PedalStyle};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, lowest};
use super::line::LineGroup;
use super::other_pedal::PedalMove;
use crate::{Engraver, smufl};

/// Between the signs and the staff or what is above them, in staff spaces
const CLEARANCE: f32 = 1.0;
const GAP: f32 = 0.2;

struct PedalMark {
    glyphs: Vec<char>,
    left: f32,
    right: f32,
}

/// The glyphs at this event, from left to right; none where the pedal does not move or is a line
pub(super) fn pedal_glyphs(event: &Event) -> Vec<char> {
    let mut glyphs: Vec<char> = Vec::new();
    if event.pedal_style() != PedalStyle::Text {
        return glyphs;
    }
    if event.lifts_pedal(Pedal::Sustain) {
        glyphs.push(smufl::PEDAL_UP);
    }
    if event.presses_pedal(Pedal::Sustain) {
        glyphs.push(smufl::PEDAL_DOWN);
    }
    glyphs
}

/// What the pedal does there when it is written as a line, and whether that starts with a Ped.
pub(super) fn sustain_line(event: &Event) -> Option<(PedalMove, bool)> {
    let has_word = match event.pedal_style() {
        PedalStyle::Text => return None,
        PedalStyle::Bracket => false,
        PedalStyle::Mixed => true,
    };
    PedalMove::of(event, Pedal::Sustain).map(|moves| (moves, has_word))
}

impl Engraver {
    pub(super) fn pedal_width(&self, lines: LineGroup, glyphs: &[char]) -> Option<f32> {
        let mut width = 0.0;
        for (index, &glyph) in glyphs.iter().enumerate() {
            if index > 0 {
                width += GAP * lines.space;
            }
            width += self.width(glyph)?;
        }
        Some(width)
    }

    /// Draws the pedal signs of these events, which are those of one system on the staff whose
    /// bottom line is at `staff`: all at one height, under everything else; adds their room to
    /// `changes`
    pub(super) fn pedals(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
    ) -> Option<()> {
        let mut marks: Vec<PedalMark> = Vec::new();
        let mut above = staff;
        for event in events {
            if event.pedal.is_empty() {
                continue;
            }
            let width = self.pedal_width(lines, &event.pedal)?;
            let left = event.pedal_left(width, event.sustain_alignment);
            let right = left + width;
            above = above.min(lowest(events, changes, left, right));
            marks.push(PedalMark {
                glyphs: event.pedal.clone(),
                left,
                right,
            });
        }

        let height = self.outline(smufl::PEDAL_DOWN)?.bounds.y_max;
        let y = above - CLEARANCE * lines.space - height;
        for mark in marks {
            let mut x = mark.left;
            for &glyph in &mark.glyphs {
                canvas.glyph(self, glyph, x, y)?;
                x += self.width(glyph)? + GAP * lines.space;
            }
            changes.push(ChangeBox {
                left: mark.left,
                right: mark.right,
                low: y,
                high: y + height,
            });
        }
        Some(())
    }
}
