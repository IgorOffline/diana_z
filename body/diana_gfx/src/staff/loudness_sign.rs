//! What is written for a dynamic: its letters, or words such as più f in place of them

use diana_music::{Dynamic, Event, TextPart};

use super::canvas::Canvas;
use super::text::{TextBox, TextSpace};
use crate::{Engraver, smufl};

#[derive(Clone)]
pub(super) enum LoudnessSign {
    Letters(Dynamic),
    Words(Vec<TextPart>),
}

impl LoudnessSign {
    pub(super) fn of(event: &Event) -> Option<LoudnessSign> {
        if !event.dynamic_text().is_empty() {
            return Some(LoudnessSign::Words(event.dynamic_text().to_vec()));
        }
        event.dynamic().map(LoudnessSign::Letters)
    }

    /// Whether the notes beside it make room for it: words may be under them instead
    pub(super) fn has_room(&self) -> bool {
        matches!(self, LoudnessSign::Letters(_))
    }
}

impl Engraver {
    /// The room of a sign that starts at 0 and stands on a line at 0
    pub(super) fn loudness_box(
        &self,
        staff_space: f32,
        sign: &LoudnessSign,
        scale: f32,
    ) -> Option<TextBox> {
        self.draw_loudness(&mut Canvas::new(), staff_space, sign, (0.0, 0.0), scale)
    }

    /// Draws it from this place on, `scale` times as large as usual
    pub(super) fn draw_loudness(
        &self,
        canvas: &mut Canvas,
        staff_space: f32,
        sign: &LoudnessSign,
        (left, y): (f32, f32),
        scale: f32,
    ) -> Option<TextBox> {
        let dynamic = match sign {
            LoudnessSign::Letters(dynamic) => *dynamic,
            LoudnessSign::Words(words) => {
                return self.parts(canvas, words, left, y, TextSpace::new(scale * staff_space));
            }
        };
        let bounds = self.dynamic_bounds(dynamic)?;
        let mut x = left - scale * bounds.x_min;
        for glyph in smufl::dynamic(dynamic).chars() {
            canvas.scaled_glyph(self, glyph, x, y, scale)?;
            x += scale * self.advance(glyph)?;
        }
        Some(TextBox {
            left,
            right: left + scale * (bounds.x_max - bounds.x_min),
            low: y + scale * bounds.y_min,
            high: y + scale * bounds.y_max,
        })
    }
}
