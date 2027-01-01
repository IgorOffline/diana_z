//! The fingers that pluck the notes of a guitar, as letters: beside the heads, or over
//! and under them

use super::canvas::Canvas;
use super::text::sized_text;
use crate::Engraver;

/// All in staff spaces
const LETTER_SIZE: f32 = 1.5;
/// How far the line that a letter stands on is under the middle of its head
const DROP: f32 = 0.35;

/// 1 is the thumb: pulgar, indice, medio, anular, and x for the little finger
fn letter(finger: u8) -> &'static str {
    match finger {
        1 => "p",
        2 => "i",
        3 => "m",
        4 => "a",
        _ => "x",
    }
}

impl Engraver {
    /// Draws one beside the head at this height, from `x` on
    pub(super) fn pluck_beside(
        &self,
        canvas: &mut Canvas,
        space: f32,
        finger: u8,
        (x, y): (f32, f32),
    ) -> Option<()> {
        self.pluck_letter(canvas, space, finger, (x, y - DROP * space))?;
        Some(())
    }

    /// How wide and high its letter is
    pub(super) fn pluck_size(&self, space: f32, finger: u8) -> Option<(f32, f32)> {
        let size = self.pluck_letter(&mut Canvas::new(), space, finger, (0.0, 0.0))?;
        Some((size.0, size.1 - size.2))
    }

    /// Draws one whose lower left corner is there
    pub(super) fn pluck_over_or_under(
        &self,
        canvas: &mut Canvas,
        space: f32,
        finger: u8,
        (left, bottom): (f32, f32),
    ) -> Option<()> {
        let (_, _, low) = self.pluck_letter(&mut Canvas::new(), space, finger, (0.0, 0.0))?;
        self.pluck_letter(canvas, space, finger, (left, bottom - low))?;
        Some(())
    }

    /// Draws one from `x`, on a line at `base`; returns where it ends, and how high and how low
    /// it reaches
    fn pluck_letter(
        &self,
        canvas: &mut Canvas,
        space: f32,
        finger: u8,
        (x, base): (f32, f32),
    ) -> Option<(f32, f32, f32)> {
        let font = self.fonts.italic_text.as_ref();
        let words = letter(finger);
        let drawn = sized_text(canvas, font, words, x, base, space, LETTER_SIZE)?;
        Some((drawn.right, drawn.high, drawn.low))
    }
}
