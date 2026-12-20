//! The key and time signatures at the start of a system

use super::System;
use super::canvas::Canvas;
use crate::smufl::{FLAT, SHARP};
use crate::{Engraver, smufl};

/// Where a bass clef key signature puts its sharps (F C G D A E B) and flats (B E A D G C F),
/// in steps above the bottom line: F sharp on the fourth line, B flat on the second
pub(super) const BASS_SHARP_STEPS: [i32; 7] = [6, 3, 7, 4, 1, 5, 2];
pub(super) const BASS_FLAT_STEPS: [i32; 7] = [2, 5, 1, 4, 0, 3, -1];
pub(super) const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
pub(super) const AFTER_KEY_SIGNATURE: f32 = 0.85;
pub(super) const AFTER_TIME_SIGNATURE: f32 = 1.0;

/// The lower number of a time signature for a beat `sixteenths` long:
/// a quarter (4) is 4, an eighth (2) is 8
pub(super) fn beat_number(sixteenths: u32) -> u32 {
    16 / sixteenths.max(1)
}

impl Engraver {
    /// The key's sharps or flats on every staff, from `x`; returns where they end
    pub(super) fn key_signature(
        &self,
        canvas: &mut Canvas,
        system: &System<'_>,
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let fifths = system.key.fifths();
        let (glyph, steps) = if fifths >= 0 {
            (SHARP, &BASS_SHARP_STEPS)
        } else {
            (FLAT, &BASS_FLAT_STEPS)
        };
        let mut x = x;
        for &step in steps.iter().take(fifths.unsigned_abs() as usize) {
            let mut width = 0.0_f32;
            for &staff in system.staves {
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

    /// The time signature on every staff, from `x`:
    /// the beats on the upper half of the staff,
    /// the beat below, each centered over the other;
    /// returns where it ends
    pub(super) fn time_signature(
        &self,
        canvas: &mut Canvas,
        system: &System<'_>,
        x: f32,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let beat = system.time.beat.sixteenths();
        let numbers = [(system.time.beats, 0.75), (beat_number(beat), 0.25)];
        let width_of = |digits: &[char]| -> Option<f32> {
            digits
                .iter()
                .map(|&digit| Some(self.outline(digit)?.1.x_max))
                .sum()
        };
        let mut widest = 0.0_f32;
        let mut rows = Vec::new();
        for (number, height) in numbers {
            let digits = smufl::time_signature_digits(number);
            let width = width_of(&digits)?;
            widest = widest.max(width);
            rows.push((digits, width, height));
        }
        for &staff in system.staves {
            for (digits, width, height) in &rows {
                let y = staff + height * lines.height();
                let mut digit_x = x + (widest - width) / 2.0;
                for &digit in digits {
                    digit_x += canvas.glyph(self, digit, digit_x, y)?;
                }
            }
        }
        Some(x + widest + AFTER_TIME_SIGNATURE * space)
    }
}
