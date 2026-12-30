//! The signs that play again what was before them: percent signs and slashes

use diana_music::{AgainSign, Bar, Event};

use super::canvas::Canvas;
use super::line::LineGroup;
use super::rest::rest_glyph;
use super::size::{rest_scale, scale_of};
use super::{Part, System};
use crate::{Engraver, smufl};

/// From one slash to the next, in staff spaces
const SLASH_ADVANCE: f32 = 0.9;

impl Engraver {
    /// Draws a sign from `x`, with the middle line of the staff at `y`; returns its width
    pub(super) fn again(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        event: &Event,
        x: f32,
        y: f32,
    ) -> Option<f32> {
        let mut width = 0.0;
        for index in 0..slashes(event) {
            let left = f32::from(index) * SLASH_ADVANCE * lines.space;
            width = left
                + canvas.scaled_glyph(self, rest_glyph(event), x + left, y, rest_scale(event))?;
        }
        Some(width)
    }

    /// The width of a rest or sign, before its dots
    pub(super) fn rest_width(&self, lines: LineGroup, event: &Event) -> Option<f32> {
        Some(rest_scale(event) * self.width(rest_glyph(event))? + self.more_slashes(lines, event))
    }

    /// How much wider a sign is than one slash
    pub(super) fn more_slashes(&self, lines: LineGroup, event: &Event) -> f32 {
        f32::from(slashes(event) - 1) * SLASH_ADVANCE * lines.space
    }

    /// Draws the signs for two bars that have the end of this one between them, in the middle of
    /// their barline
    pub(super) fn two_bar_signs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        bar: Bar,
        barline: f32,
    ) -> Option<()> {
        let glyph = smufl::REPEAT_TWO_BARS;
        for part in parts {
            for voice in &part.voices {
                let Some(placed) = voice.placed.ended_at(bar.end) else {
                    continue;
                };
                let Some(again) = placed.event.again_sign() else {
                    continue;
                };
                if again.sign == AgainSign::TwoBars {
                    let middle =
                        system.staves[placed.staff] + system.lines_of(placed.staff).height() / 2.0;
                    let scale = scale_of(&placed.event);
                    let left = barline - scale * self.width(glyph)? / 2.0;
                    canvas.scaled_glyph(self, glyph, left, middle, scale)?;
                }
            }
        }
        Some(())
    }
}

/// How often its glyph is drawn: only slashes are drawn more than once
fn slashes(event: &Event) -> u8 {
    match event.again_sign() {
        Some(again) => match again.sign {
            AgainSign::Slashes(count) => count.max(1),
            _ => 1,
        },
        None => 1,
    }
}

pub(super) fn again_glyph(sign: AgainSign) -> char {
    match sign {
        AgainSign::Slashes(_) => smufl::REPEAT_SLASH,
        AgainSign::Bar => smufl::REPEAT_BAR,
        AgainSign::Mixed | AgainSign::TwoBars | AgainSign::TwoBarsEnd => smufl::REPEAT_TWO_BARS,
    }
}
