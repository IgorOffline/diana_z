//! The numbers of frets on the lines of a staff for strings

use diana_music::{Duration, HeadShape};

use super::canvas::Canvas;
use super::text::sized_text;
use crate::{Engraver, smufl};

/// How large the digits are, in staff spaces, how high they are then, and how wide each one is
const DIGIT_SIZE: f32 = 1.75;
const DIGIT_HEIGHT: f32 = 1.2;
/// How far the staff line stops in front of the number and starts again after it
const LINE_GAP: f32 = 0.12;
/// The brackets around the fret of a harmonic, all in staff spaces: how wide they are, how far they
/// reach over and under the middle of the number, how thick they are and how far they are from it
const BRACKET: f32 = 0.35;
const BRACKET_HEIGHT: f32 = 0.7;
const BRACKET_THICKNESS: f32 = 0.12;
const BRACKET_GAP: f32 = 0.15;

/// Whether this is what a staff for strings has in place of heads
pub(super) fn is_on_string(shape: HeadShape) -> bool {
    matches!(
        shape,
        HeadShape::Fret(_) | HeadShape::HarmonicFret(_) | HeadShape::MutedString
    )
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    pub(super) fn fret_width(&self, shape: HeadShape) -> Option<f32> {
        let space = self.staff_space();
        match shape {
            HeadShape::Fret(fret) => self.number_width(fret),
            HeadShape::HarmonicFret(fret) => {
                Some(self.number_width(fret)? + 2.0 * (BRACKET + BRACKET_GAP) * space)
            }
            _ => self.width(cross()?),
        }
    }

    /// How wide the digits of this fret are together
    fn number_width(&self, fret: u8) -> Option<f32> {
        let font = self.fonts.bold_text.as_ref();
        let mut width = 0.0;
        for digit in fret.to_string().chars() {
            width += font.advance(digit)?;
        }
        Some(width * DIGIT_SIZE * self.staff_space() / font.units_per_em())
    }

    /// Draws a number or an x from `x` on the string at the height `y`, whose line has a gap there
    pub(super) fn fret(
        &self,
        canvas: &mut Canvas,
        shape: HeadShape,
        (x, y): (f32, f32),
        scale: f32,
    ) -> Option<()> {
        let space = scale * self.staff_space();
        let width = scale * self.fret_width(shape)?;
        let gap = LINE_GAP * space;
        canvas.leave_gap((x - gap, x + width + gap), y);
        match shape {
            HeadShape::Fret(fret) => self.fret_number(canvas, fret, (x, y), space),
            HeadShape::HarmonicFret(fret) => {
                let start = x + (BRACKET + BRACKET_GAP) * space;
                self.fret_number(canvas, fret, (start, y), space)?;
                let height = BRACKET_HEIGHT * space;
                let thickness = BRACKET_THICKNESS * space;
                for (point, toward) in [(x, 1.0), (x + width, -1.0)] {
                    let end = point + toward * BRACKET * space;
                    canvas.slide((point, y), (end, y + height), thickness);
                    canvas.slide((point, y), (end, y - height), thickness);
                }
                Some(())
            }
            _ => {
                canvas.scaled_glyph(self, cross()?, x, y, scale)?;
                Some(())
            }
        }
    }

    fn fret_number(
        &self,
        canvas: &mut Canvas,
        fret: u8,
        (x, y): (f32, f32),
        space: f32,
    ) -> Option<()> {
        let font = self.fonts.bold_text.as_ref();
        let base = y - DIGIT_HEIGHT / 2.0 * space;
        sized_text(canvas, font, &fret.to_string(), x, base, space, DIGIT_SIZE)?;
        Some(())
    }
}

fn cross() -> Option<char> {
    smufl::shaped_notehead(Duration::Quarter, HeadShape::Cross)
}
