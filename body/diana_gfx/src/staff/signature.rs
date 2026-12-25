//! The clefs and the key and time signatures at the start of a system, and changes of the clef and
//! the key

use diana_music::{Clef, ClefSign, Duration, FLATS_IN_ORDER, Key, Letter, SHARPS_IN_ORDER, Time};

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::{Part, System};
use crate::smufl::{
    C_CLEF, CLEF_8, CLEF_15, DOUBLE_FLAT, DOUBLE_SHARP, F_CLEF, FLAT, G_CLEF, NATURAL, SHARP,
    SMALL_C_CLEF, SMALL_F_CLEF, SMALL_G_CLEF,
};
use crate::{Engraver, smufl};

/// How a clef looks: its sign and, for some, a small number under or over it
struct ClefLook {
    sign: char,
    number: Option<char>,
    /// Where the middle of the number is, as a part of the width of the sign
    number_middle: f32,
}

/// Where the clef changes, its sign `is_small`
const fn look(clef: Clef, is_small: bool) -> ClefLook {
    let is_under = clef.octaves < 0;
    let (sign, small, number_middle) = match clef.sign {
        // Next to the hook of the G, and to the end of the F
        ClefSign::G => (G_CLEF, SMALL_G_CLEF, if is_under { 0.4 } else { 0.55 }),
        ClefSign::C => (C_CLEF, SMALL_C_CLEF, 0.5),
        ClefSign::F => (F_CLEF, SMALL_F_CLEF, if is_under { 0.35 } else { 0.4 }),
    };
    ClefLook {
        sign: if is_small { small } else { sign },
        number: match clef.octaves {
            0 => None,
            -1 | 1 => Some(CLEF_8),
            _ => Some(CLEF_15),
        },
        number_middle,
    }
}

/// The highest place that a key signature puts a sharp at, and the highest one for a flat, in steps
/// above the bottom line; each sign is on the highest line or space of its letter up to there
///
/// They depend on which letter is on the bottom line, so the bass clef and the French one, which
/// both have a G there, are the same
const fn highest_signs(clef: Clef) -> (i32, i32) {
    match clef.bottom_line().rem_euclid(7) {
        // C, D, E and so on
        0 => (6, 6),
        1 => (8, 8),
        2 => (9, 7),
        3 => (8, 6),
        4 => (7, 5),
        5 => (6, 6),
        _ => (7, 5),
    }
}

/// Between a staff and the small number of a clef that does not reach past it, at least
const CLEF_NUMBER_FROM_STAFF: f32 = 0.3;
/// Between the sharps or flats of a key signature
const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
const AFTER_KEY_SIGNATURE: f32 = 0.85;
const AFTER_TIME_SIGNATURE: f32 = 1.0;
/// Between the naturals that cancel the old key and the new one
const AFTER_NATURALS: f32 = 0.5;
/// Between a small clef and the barline, key signature or note after it
const AFTER_CLEF_CHANGE: f32 = 0.8;

/// A sharp, flat or natural of a key signature, or a double one
struct KeySign {
    glyph: char,
    letter: Letter,
    step: i32,
}

/// The signs of a key from left to right: the double ones are the first of the usual order, but
/// come after the plain ones, so D sharp major is G D A E B and then F and C with double sharps
fn key_signs(clef: Clef, key: Key) -> Vec<KeySign> {
    let is_sharp = key.fifths() >= 0;
    let (highest_sharp, highest_flat) = highest_signs(clef);
    let highest = if is_sharp {
        highest_sharp
    } else {
        highest_flat
    };
    let letters = if is_sharp {
        SHARPS_IN_ORDER
    } else {
        FLATS_IN_ORDER
    };
    let plain = if is_sharp { SHARP } else { FLAT };
    let double = if is_sharp { DOUBLE_SHARP } else { DOUBLE_FLAT };

    let count = key.fifths().unsigned_abs() as usize;
    let doubles = count.saturating_sub(letters.len());
    let mut signs: Vec<KeySign> = Vec::new();
    for index in (doubles..count.min(letters.len())).chain(0..doubles) {
        let letter = letters[index];
        let step = letter as i32 - clef.bottom_line();
        signs.push(KeySign {
            glyph: if index < doubles { double } else { plain },
            letter,
            step: highest - (highest - step).rem_euclid(7),
        });
    }
    signs
}

/// A natural for each sharp or flat of the old key that the new one does not have; one that only
/// becomes double needs none, but a double one that becomes plain does
fn naturals(clef: Clef, from: Key, to: Key) -> Vec<KeySign> {
    let mut naturals: Vec<KeySign> = Vec::new();
    for sign in key_signs(clef, from) {
        let old = from.alteration(sign.letter);
        let new = to.alteration(sign.letter);
        if new.signum() != old.signum() || new.abs() < old.abs() {
            naturals.push(KeySign {
                glyph: NATURAL,
                ..sign
            });
        }
    }
    naturals
}

/// The sign that is drawn instead of the digits of this time signature: only 4/4 and 2/2 have
/// one, and others that are as long, such as 8/8, do not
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
            width = width.max(self.clef(canvas, system, part.clef, false, staff, x)?.right - x);
        }
        Some(x + width)
    }

    /// A clef on the staff whose bottom line is at `staff`, with its small number; returns how much
    /// room it takes
    fn clef(
        &self,
        canvas: &mut Canvas,
        system: &System,
        clef: Clef,
        is_small: bool,
        staff: f32,
        x: f32,
    ) -> Option<ChangeBox> {
        let look = look(clef, is_small);
        let y = system.lines.y(staff, clef.line);
        let width = canvas.glyph(self, look.sign, x, y)?;
        let (low, high) = self.clef_reach(system, clef, is_small, staff)?;
        if let Some(number) = look.number {
            let bounds = self.outline(number)?.bounds;
            let middle = (bounds.x_min + bounds.x_max) / 2.0;
            let number_y = if clef.octaves < 0 {
                low - bounds.y_min
            } else {
                high - bounds.y_max
            };
            canvas.glyph(
                self,
                number,
                x + look.number_middle * width - middle,
                number_y,
            )?;
        }
        Some(ChangeBox {
            left: x,
            right: x + width,
            low,
            high,
        })
    }

    /// Where the lower end of a clef and its small number is, and the upper end
    pub(super) fn clef_reach(
        &self,
        system: &System,
        clef: Clef,
        is_small: bool,
        staff: f32,
    ) -> Option<(f32, f32)> {
        let look = look(clef, is_small);
        let sign = self.outline(look.sign)?.bounds;
        let y = system.lines.y(staff, clef.line);
        let mut low = y + sign.y_min;
        let mut high = y + sign.y_max;
        if let Some(number) = look.number {
            let bounds = self.outline(number)?.bounds;
            let height = bounds.y_max - bounds.y_min;
            let from_staff = CLEF_NUMBER_FROM_STAFF * system.lines.space;
            if clef.octaves < 0 {
                low = low.min(staff - from_staff) - height;
            } else {
                high = high.max(staff + system.lines.height() + from_staff) + height;
            }
        }
        Some((low, high))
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

    /// How high the clef and the key at the start of the top staff reach
    pub(super) fn start_reach(&self, system: &System, top: &Part) -> Option<f32> {
        let staff = system.staves[0];
        let (_, mut reach) = self.clef_reach(system, top.clef, false, staff)?;
        for sign in key_signs(top.clef, top.key) {
            let bounds = self.outline(sign.glyph)?.bounds;
            reach = reach.max(system.lines.y(staff, sign.step) + bounds.y_max);
        }
        Some(reach)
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
            let change = self.clef(canvas, system, clef, true, staff, x)?;
            end = end.max(change.right + AFTER_CLEF_CHANGE * system.lines.space);
            part.changes.push(change);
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

    /// The time signature that starts at `tick` on every staff, from `x`: the number of beats in
    /// the upper half of the staff and the beat in the lower half, centered on each other, or a C
    /// in the middle for 4/4 and 2/2 unless the music asks for numbers; returns where what is
    /// after it goes
    pub(super) fn time_signature(
        &self,
        canvas: &mut Canvas,
        system: &System,
        time: Time,
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let height = system.lines.height();
        let after = AFTER_TIME_SIGNATURE * system.lines.space;
        if !system.has_numeric_time(tick)
            && let Some(sign) = time_sign(time)
        {
            for &staff in &system.staves {
                canvas.glyph(self, sign, x, staff + 0.5 * height)?;
            }
            return Some(x + self.width(sign)? + after);
        }

        let beats = smufl::time_signature_digits(time.beats);
        let beat = smufl::time_signature_digits(time.beat.number());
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
