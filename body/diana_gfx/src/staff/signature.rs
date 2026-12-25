//! The clefs and the key and time signatures at the start of a system, and changes of the clef and
//! the key

use diana_music::{Clef, Duration, FLATS_IN_ORDER, Key, SHARPS_IN_ORDER, Time};

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::{Part, System};
use crate::smufl::{
    C_CLEF, F_CLEF, FLAT, G_CLEF, NATURAL, SHARP, SMALL_C_CLEF, SMALL_F_CLEF, SMALL_G_CLEF,
};
use crate::{Engraver, smufl};

/// How a clef looks; all places are in steps above the bottom line
struct ClefLook {
    glyph: char,
    /// Where the clef changes
    small: char,
    /// The line that the clef names: G, C or F
    line: i32,
    /// Where a key signature puts its sharps: F C G D A E B
    sharps: [i32; 7],
    /// Where a key signature puts its flats: B E A D G C F
    flats: [i32; 7],
}

const TREBLE: ClefLook = ClefLook {
    glyph: G_CLEF,
    small: SMALL_G_CLEF,
    line: 2,
    sharps: [8, 5, 9, 6, 3, 7, 4],
    flats: [4, 7, 3, 6, 2, 5, 1],
};
const ALTO: ClefLook = ClefLook {
    glyph: C_CLEF,
    small: SMALL_C_CLEF,
    line: 4,
    sharps: [7, 4, 8, 5, 2, 6, 3],
    flats: [3, 6, 2, 5, 1, 4, 0],
};
/// Its sharps go up first, as F and G would be above the staff otherwise
const TENOR: ClefLook = ClefLook {
    glyph: C_CLEF,
    small: SMALL_C_CLEF,
    line: 6,
    sharps: [2, 6, 3, 7, 4, 8, 5],
    flats: [5, 8, 4, 7, 3, 6, 2],
};
const BASS: ClefLook = ClefLook {
    glyph: F_CLEF,
    small: SMALL_F_CLEF,
    line: 6,
    sharps: [6, 3, 7, 4, 1, 5, 2],
    flats: [2, 5, 1, 4, 0, 3, -1],
};

const fn look(clef: Clef) -> ClefLook {
    match clef {
        Clef::Treble => TREBLE,
        Clef::Alto => ALTO,
        Clef::Tenor => TENOR,
        Clef::Bass => BASS,
    }
}

/// Between the sharps or flats of a key signature
const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
const AFTER_KEY_SIGNATURE: f32 = 0.85;
const AFTER_TIME_SIGNATURE: f32 = 1.0;
/// Between the naturals that cancel the old key and the new one
const AFTER_NATURALS: f32 = 0.5;
/// Between a small clef and the barline, key signature or note after it
const AFTER_CLEF_CHANGE: f32 = 0.8;

/// A sharp, flat or natural of a key signature
struct KeySign {
    glyph: char,
    step: i32,
}

fn key_signs(clef: Clef, key: Key) -> Vec<KeySign> {
    let look = look(clef);
    let fifths = key.fifths();
    let glyph = if fifths >= 0 { SHARP } else { FLAT };
    let steps = if fifths >= 0 { look.sharps } else { look.flats };
    let mut signs: Vec<KeySign> = Vec::new();
    for &step in &steps[..fifths.unsigned_abs() as usize] {
        signs.push(KeySign { glyph, step });
    }
    signs
}

/// A natural for each sharp or flat of the old key that the new one does not have
fn naturals(clef: Clef, from: Key, to: Key) -> Vec<KeySign> {
    let order = if from.fifths() >= 0 {
        SHARPS_IN_ORDER
    } else {
        FLATS_IN_ORDER
    };
    let mut naturals: Vec<KeySign> = Vec::new();
    for (sign, letter) in key_signs(clef, from).iter().zip(order) {
        if from.alteration(letter) != to.alteration(letter) {
            naturals.push(KeySign {
                glyph: NATURAL,
                step: sign.step,
            });
        }
    }
    naturals
}

/// The lower number of a time signature for a beat `sixteenths` long:
/// a quarter, which is 4 sixteenths, is 4, and an eighth, which is 2, is 8
fn beat_number(sixteenths: u32) -> u32 {
    16 / sixteenths.max(1)
}

/// The sign that is drawn instead of the digits of this time signature, as in LilyPond: only 4/4
/// and 2/2 have one, and others that are as long, such as 8/8, do not
fn time_sign(time: Time) -> Option<char> {
    match (time.beats, time.beat) {
        (4, Duration::Quarter) => Some(smufl::COMMON_TIME),
        (2, Duration::Half) => Some(smufl::CUT_TIME),
        _ => None,
    }
}

impl Engraver {
    /// Every staff's clef, from `x`; returns where the widest one ends
    pub(super) fn clefs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        x: f32,
    ) -> Option<f32> {
        let mut width = 0.0_f32;
        for (part, &staff) in parts.iter().zip(&system.staves) {
            let look = look(part.clef);
            let y = system.lines.y(staff, look.line);
            width = width.max(canvas.glyph(self, look.glyph, x, y)?);
        }
        Some(x + width)
    }

    /// The sharps or flats of every staff's key, from `x`; returns where the longest ones end
    pub(super) fn key_signatures(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let mut end = x;
        for (part, &staff) in parts.iter().zip(&system.staves) {
            let signs = key_signs(part.clef, part.key);
            let sign_x = self.signs(canvas, system, &signs, staff, x)?;
            if !signs.is_empty() {
                end = end.max(sign_x + AFTER_KEY_SIGNATURE * space);
            }
        }
        Some(end)
    }

    /// Draws these from `x` on the staff whose bottom line is at `staff`; returns where one after
    /// them would go
    fn signs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        signs: &[KeySign],
        staff: f32,
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        for sign in signs {
            let y = system.lines.y(staff, sign.step);
            let width = canvas.glyph(self, sign.glyph, end, y)?;
            end += width + KEY_ACCIDENTAL_GAP * system.lines.space;
        }
        Some(end)
    }

    /// The small clefs of the staves whose clef changes at this tick, from `x`; from here on the
    /// parts are in them
    ///
    /// Returns where what is after them goes, which is `x` when there are none
    pub(super) fn clef_changes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        for (part, &staff) in parts.iter_mut().zip(&system.staves) {
            let clef = part.clef_at(tick);
            if clef == part.clef {
                continue;
            }
            part.clef = clef;
            let look = look(clef);
            let y = system.lines.y(staff, look.line);
            let right = x + canvas.glyph(self, look.small, x, y)?;
            let bounds = self.outline(look.small)?.bounds;
            part.changes.push(ChangeBox {
                left: x,
                right,
                low: y + bounds.y_min,
                high: y + bounds.y_max,
            });
            end = end.max(right + AFTER_CLEF_CHANGE * system.lines.space);
        }
        Some(end)
    }

    /// The changes of key at this tick, from `x`: naturals for what the old key had, and then the
    /// new key; from here on the parts are in it
    ///
    /// Returns where what is after them goes, which is `x` when there is nothing to see, such as
    /// from C major to A minor
    pub(super) fn key_changes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let mut end = x;
        for (part, &staff) in parts.iter_mut().zip(&system.staves) {
            let Some(key) = part.key_at(tick) else {
                continue;
            };
            let naturals = naturals(part.clef, part.key, key);
            let signs = key_signs(part.clef, key);
            part.key = key;
            if naturals.is_empty() && signs.is_empty() {
                continue;
            }
            let mut sign_x = self.signs(canvas, system, &naturals, staff, x)?;
            if !naturals.is_empty() && !signs.is_empty() {
                sign_x += (AFTER_NATURALS - KEY_ACCIDENTAL_GAP) * space;
            }
            sign_x = self.signs(canvas, system, &signs, staff, sign_x)?;
            let mut change = ChangeBox {
                left: x,
                right: sign_x - KEY_ACCIDENTAL_GAP * space,
                low: f32::INFINITY,
                high: f32::NEG_INFINITY,
            };
            for sign in naturals.iter().chain(&signs) {
                let y = system.lines.y(staff, sign.step);
                let bounds = self.outline(sign.glyph)?.bounds;
                change.low = change.low.min(y + bounds.y_min);
                change.high = change.high.max(y + bounds.y_max);
            }
            end = end.max(change.right + AFTER_KEY_SIGNATURE * space);
            part.changes.push(change);
        }
        Some(end)
    }

    /// The time signature on every staff, from `x`: the number of beats in the upper half of the
    /// staff and the beat in the lower half, centered on each other, or a C in the middle for 4/4
    /// and 2/2; returns where what is after it goes
    pub(super) fn time_signature(
        &self,
        canvas: &mut Canvas,
        system: &System,
        time: Time,
        x: f32,
    ) -> Option<f32> {
        let height = system.lines.height();
        let after = AFTER_TIME_SIGNATURE * system.lines.space;
        if let Some(sign) = time_sign(time) {
            for &staff in &system.staves {
                canvas.glyph(self, sign, x, staff + 0.5 * height)?;
            }
            return Some(x + self.width(sign)? + after);
        }

        let beats = smufl::time_signature_digits(time.beats);
        let beat = smufl::time_signature_digits(beat_number(time.beat.sixteenths()));
        let widest = self.digits_width(&beats)?.max(self.digits_width(&beat)?);
        for &staff in &system.staves {
            self.centered_digits(canvas, &beats, x, widest, staff + 0.75 * height)?;
            self.centered_digits(canvas, &beat, x, widest, staff + 0.25 * height)?;
        }
        Some(x + widest + after)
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
