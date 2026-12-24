//! The key and time signatures at the start of a system

use super::System;
use super::canvas::Canvas;
use crate::smufl::{FLAT, SHARP};
use crate::{Engraver, smufl};

/// Where a bass clef key signature puts its sharps (F C G D A E B) and flats (B E A D G C F),
/// in steps above the bottom line: F sharp on the fourth line, B flat on the second
const BASS_SHARP_STEPS: [i32; 7] = [6, 3, 7, 4, 1, 5, 2];
const BASS_FLAT_STEPS: [i32; 7] = [2, 5, 1, 4, 0, 3, -1];
/// Between the sharps or flats of a key signature
const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
const AFTER_KEY_SIGNATURE: f32 = 0.85;
const AFTER_TIME_SIGNATURE: f32 = 1.0;

/// The lower number of a time signature for a beat `sixteenths` long:
/// a quarter, which is 4 sixteenths, is 4, and an eighth, which is 2, is 8
fn beat_number(sixteenths: u32) -> u32 {
    16 / sixteenths.max(1)
}

impl Engraver {
    /// The key's sharps or flats on every staff, from `x`; returns where they end
    pub(super) fn key_signature(
        &self,
        canvas: &mut Canvas,
        system: &System,
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let fifths = system.key.fifths();
        let glyph = if fifths >= 0 { SHARP } else { FLAT };
        let steps = if fifths >= 0 {
            BASS_SHARP_STEPS
        } else {
            BASS_FLAT_STEPS
        };
        let count = fifths.unsigned_abs() as usize;
        let mut x = x;
        for &step in &steps[..count] {
            let mut width = 0.0_f32;
            for &staff in &system.staves {
                let y = staff + step as f32 * space / 2.0;
                width = width.max(canvas.glyph(self, glyph, x, y)?);
            }
            x += width + KEY_ACCIDENTAL_GAP * space;
        }
        if fifths != 0 {
            x += AFTER_KEY_SIGNATURE * space;
        }
        Some(x)
    }

    /// The time signature on every staff, from `x`: the number of beats in the upper half of the
    /// staff and the beat in the lower half, centered on each other;
    /// returns where it ends
    pub(super) fn time_signature(
        &self,
        canvas: &mut Canvas,
        system: &System,
        x: f32,
    ) -> Option<f32> {
        let height = system.lines.height();
        let beats = smufl::time_signature_digits(system.time.beats);
        let beat = smufl::time_signature_digits(beat_number(system.time.beat.sixteenths()));
        let widest = self.digits_width(&beats)?.max(self.digits_width(&beat)?);
        for &staff in &system.staves {
            self.centered_digits(canvas, &beats, x, widest, staff + 0.75 * height)?;
            self.centered_digits(canvas, &beat, x, widest, staff + 0.25 * height)?;
        }
        Some(x + widest + AFTER_TIME_SIGNATURE * system.lines.space)
    }

    fn digits_width(&self, digits: &[char]) -> Option<f32> {
        let mut width = 0.0_f32;
        for &digit in digits {
            width += self.width(digit)?;
        }
        Some(width)
    }

    /// The digits next to each other, in the middle of `widest`
    fn centered_digits(
        &self,
        canvas: &mut Canvas,
        digits: &[char],
        x: f32,
        widest: f32,
        y: f32,
    ) -> Option<()> {
        let mut digit_x = x + (widest - self.digits_width(digits)?) / 2.0;
        for &digit in digits {
            digit_x += canvas.glyph(self, digit, digit_x, y)?;
        }
        Some(())
    }
}
