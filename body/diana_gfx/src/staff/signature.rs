//! The clefs and the key and time signatures at the start of a system, and changes of the clef and
//! the key

use diana_music::{
    Clef, ClefNumber, ClefSign, Duration, FLATS_IN_ORDER, Key, Letter, SHARPS_IN_ORDER, StaffSign,
    Time, TimeStyle,
};

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::line::Reading;
use super::part::ClefChange;
use super::sign_look::Look;
use super::{Part, System};
use crate::smufl::{
    C_CLEF, CLEF_8, CLEF_15, DOUBLE_FLAT, DOUBLE_G_CLEF, DOUBLE_SHARP, F_CLEF, FLAT, G_CLEF,
    LEFT_PARENTHESIS, NATURAL, PERCUSSION_BOX_CLEF, PERCUSSION_CLEF, RIGHT_PARENTHESIS, SHARP,
    SMALL_C_CLEF, SMALL_F_CLEF, SMALL_G_CLEF, TAB_CLEF,
};
use crate::{Engraver, smufl};

/// How a clef looks: its sign and, for some, a small number under or over it
struct ClefLook {
    sign: char,
    number: Option<char>,
    /// Where the middle of the number is, as a part of the width of the sign
    number_middle: f32,
    /// How large the sign is drawn: 1 for the size of its glyph
    scale: f32,
}

/// The font has only some of the small clefs, which are about this much smaller than the others
const SMALL_CLEF: f32 = 0.75;

/// Around the small number of a clef, all in staff spaces: how large its parentheses are, as a part
/// of those of an accidental, and how far they and its brackets are from it
const NUMBER_PARENTHESIS: f32 = 0.6;
const NUMBER_GAP: f32 = 0.12;
const NUMBER_BRACKET: f32 = 0.2;
const BRACKET_THICKNESS: f32 = 0.09;

/// The old sign for C on a tenor clef, all in staff spaces: over and under this height, which is
/// counted from the line of the clef, is a thick stroke, with a thin one from its end to a dot
const TENOR_MIDDLE: f32 = 2.0;
const TENOR_STROKE: f32 = 0.5;
const TENOR_LINE: f32 = 0.16;
const TENOR_HEIGHT: f32 = 2.6;
const TENOR_DOT: f32 = 0.25;
/// How far the thin strokes are behind the rest of the clef, and the dots behind these
const TENOR_AFTER: f32 = 0.2;

/// Where the clef changes, its sign `is_small`
const fn look(clef: Clef, is_small: bool) -> ClefLook {
    let is_under = clef.octaves < 0;
    let (sign, small, number_middle) = match clef.sign {
        ClefSign::G | ClefSign::TenorG => (G_CLEF, SMALL_G_CLEF, if is_under { 0.4 } else { 0.55 }),
        ClefSign::DoubleG => (DOUBLE_G_CLEF, DOUBLE_G_CLEF, 0.5),
        ClefSign::C => (C_CLEF, SMALL_C_CLEF, 0.5),
        ClefSign::Percussion => (PERCUSSION_CLEF, PERCUSSION_CLEF, 0.5),
        ClefSign::PercussionBox => (PERCUSSION_BOX_CLEF, PERCUSSION_BOX_CLEF, 0.5),
        ClefSign::Tab => (TAB_CLEF, TAB_CLEF, 0.5),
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
        scale: match clef.sign {
            ClefSign::Percussion | ClefSign::PercussionBox | ClefSign::DoubleG if is_small => {
                SMALL_CLEF
            }
            _ => 1.0,
        },
    }
}

/// Adds the old sign for C to the G clef between `from` and `to`, whose line is at `y`, and returns
/// where it ends
fn tenor_sign(canvas: &mut Canvas, (from, to): (f32, f32), y: f32, space: f32) -> f32 {
    let middle = y + TENOR_MIDDLE * space;
    let stroke = TENOR_STROKE * space;
    let line = TENOR_LINE * space;
    let radius = TENOR_DOT * space;
    let x = to + TENOR_AFTER * space;
    for toward in [1.0, -1.0] {
        let end = middle + toward * TENOR_HEIGHT * space;
        let near = middle + toward * stroke / 2.0;
        let low = near.min(near + toward * stroke);
        canvas.rect(from + stroke, low, x + line - from - stroke, stroke);
        canvas.rect(x, near.min(end), line, (end - near).abs());
        // A ring as thick as its radius is a dot
        canvas.circle((x + radius, end - toward * radius), radius / 2.0, radius);
    }
    x + 2.0 * radius
}

/// The highest place that a key signature puts a sharp at, and the highest one for a flat, in steps
/// above the bottom line; each sign is on the highest line or space of its letter up to there
const fn highest_signs(clef: Clef) -> (i32, i32) {
    match clef.bottom_line().rem_euclid(7) {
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
const KEY_ACCIDENTAL_GAP: f32 = 0.15;
/// Extra room between a key signature that has accidentals and the first note
const AFTER_KEY_SIGNATURE: f32 = 0.85;
/// Between the last accidental of a key and what comes next
pub(super) const AFTER_KEYS: f32 = KEY_ACCIDENTAL_GAP + AFTER_KEY_SIGNATURE;
const AFTER_TIME_SIGNATURE: f32 = 1.0;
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
    /// The clef of every staff that has one, from `x`; returns where what is after them goes
    pub(super) fn clefs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        for (staff, look) in system
            .looks(StaffSign::Clef, system.start)
            .into_iter()
            .enumerate()
        {
            if !parts[staff].is_rhythmic() && look != Look::Omitted {
                canvas.hide(look == Look::Hidden);
                let clef = self.clef(canvas, system, parts[staff].reading(), false, staff, x)?;
                canvas.hide(false);
                end = end.max(clef.right + system.lines.space);
            }
        }
        Some(end)
    }

    /// The clef of this staff, with its small number; returns how much room it takes
    fn clef(
        &self,
        canvas: &mut Canvas,
        system: &System,
        reading: Reading,
        is_small: bool,
        staff: usize,
        x: f32,
    ) -> Option<ChangeBox> {
        let clef = reading.clef;
        let look = look(clef, is_small);
        let y = system
            .lines_of(staff)
            .y(system.staves[staff], reading.clef_position());
        let width = canvas.scaled_glyph(self, look.sign, x, y, look.scale)?;
        let mut right = x + width;
        if clef.sign == ClefSign::TenorG {
            let space = if is_small { SMALL_CLEF } else { 1.0 } * system.lines.space;
            right = tenor_sign(canvas, (x, right), y, space);
        }
        let (low, high) = self.clef_reach(system, reading, is_small, staff)?;
        if let Some(number) = look.number {
            let bounds = self.outline(number)?.bounds;
            let middle = (bounds.x_min + bounds.x_max) / 2.0;
            let number_y = if clef.octaves < 0 {
                low - bounds.y_min
            } else {
                high - bounds.y_max
            };
            let number_x = x + look.number_middle * width - middle;
            canvas.glyph(self, number, number_x, number_y)?;
            let from = (number_x + bounds.x_min, number_y + bounds.y_min);
            let to = (number_x + bounds.x_max, number_y + bounds.y_max);
            self.around_number(canvas, clef.number, from, to, system.lines.space)?;
        }
        Some(ChangeBox {
            left: x,
            right,
            low,
            high,
        })
    }

    /// Draws what is around the small number of a clef, which is between these two corners
    fn around_number(
        &self,
        canvas: &mut Canvas,
        number: ClefNumber,
        (left, low): (f32, f32),
        (right, high): (f32, f32),
        space: f32,
    ) -> Option<()> {
        let gap = NUMBER_GAP * space;
        match number {
            ClefNumber::Plain => {}
            ClefNumber::InParentheses => {
                let y = (low + high) / 2.0;
                let scale = NUMBER_PARENTHESIS;
                let width = scale * self.width(LEFT_PARENTHESIS)?;
                canvas.scaled_glyph(self, LEFT_PARENTHESIS, left - gap - width, y, scale)?;
                canvas.scaled_glyph(self, RIGHT_PARENTHESIS, right + gap, y, scale)?;
            }
            ClefNumber::InBrackets => {
                let thickness = BRACKET_THICKNESS * space;
                let width = NUMBER_BRACKET * space;
                let heights = (low, high);
                let (from, to) = (left - gap, right + gap);
                canvas.bracket((from - width, from), heights, thickness);
                canvas.bracket((to + width, to), heights, thickness);
            }
        }
        Some(())
    }

    /// Where the lower end of a clef and its small number is, and the upper end
    pub(super) fn clef_reach(
        &self,
        system: &System,
        reading: Reading,
        is_small: bool,
        staff: usize,
    ) -> Option<(f32, f32)> {
        let clef = reading.clef;
        let look = look(clef, is_small);
        let sign = self.outline(look.sign)?.bounds;
        let y = system
            .lines_of(staff)
            .y(system.staves[staff], reading.clef_position());
        let mut low = y + look.scale * sign.y_min;
        let mut high = y + look.scale * sign.y_max;
        if let Some(number) = look.number {
            let bounds = self.outline(number)?.bounds;
            let height = bounds.y_max - bounds.y_min;
            let from_staff = CLEF_NUMBER_FROM_STAFF * system.lines.space;
            if clef.octaves < 0 {
                low = low.min(system.staves[staff] - from_staff) - height;
            } else {
                high = high.max(system.top_line(staff) + from_staff) + height;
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
        for (index, look) in system
            .looks(StaffSign::KeySignature, system.start)
            .into_iter()
            .enumerate()
        {
            let part = &parts[index];
            if !part.has_pitches() || look == Look::Omitted {
                continue;
            }
            let signs = key_signs(part.clef, part.key);
            let sign_x = self.signs(canvas, system, &signs, (index, look), x)?;
            if !signs.is_empty() {
                end = end.max(sign_x + AFTER_KEY_SIGNATURE * space);
            }
        }
        Some(end)
    }

    /// How high the clef, if it counts, and the key at the start of the top staff reach
    pub(super) fn start_reach(&self, system: &System, top: &Part, has_clef: bool) -> Option<f32> {
        let index = system.top();
        if top.is_rhythmic() {
            return Some(system.barline_top(index));
        }
        let staff = system.staves[index];
        let mut reach = system.top_line(index);
        if has_clef && system.look(index, StaffSign::Clef, system.start) != Look::Omitted {
            reach = self.clef_reach(system, top.reading(), false, index)?.1;
        }
        let look = system.look(index, StaffSign::KeySignature, system.start);
        if look == Look::Omitted || !top.has_pitches() {
            return Some(reach);
        }
        for sign in key_signs(top.clef, top.key) {
            let bounds = self.outline(sign.glyph)?.bounds;
            reach = reach.max(system.lines.y(staff, sign.step) + bounds.y_max);
        }
        Some(reach)
    }

    /// Draws these from `x` on this staff, unless it hides them; returns where one after them would
    /// go
    fn signs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        signs: &[KeySign],
        (staff, look): (usize, Look),
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        canvas.hide(look == Look::Hidden);
        for sign in signs {
            let y = system.lines.y(system.staves[staff], sign.step);
            let width = canvas.glyph(self, sign.glyph, end, y)?;
            end += width + KEY_ACCIDENTAL_GAP * system.lines.space;
        }
        canvas.hide(false);
        Some(end)
    }

    /// The small clefs of the staves whose clef changes at this tick, from `x`; from here on the
    /// parts are in them
    pub(super) fn clef_changes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        for (staff, part) in parts.iter_mut().enumerate() {
            let clef = part.clef_at(tick);
            // The clef of a staff that comes here, unless it is in front of the barline already
            let is_first = system.looks.comes_at(staff, tick) && part.clef_left_at(tick).is_none();
            if clef == part.clef && !is_first {
                continue;
            }
            part.clef = clef;
            let look = system.look(staff, StaffSign::Clef, tick);
            if look == Look::Omitted {
                continue;
            }
            canvas.hide(look == Look::Hidden);
            let change = self.clef(canvas, system, part.reading(), true, staff, x)?;
            canvas.hide(false);
            end = end.max(change.right + AFTER_CLEF_CHANGE * system.lines.space);
            part.clef_change = Some(ClefChange {
                tick,
                left: change.left,
            });
            part.changes.push(change);
        }
        Some(end)
    }

    /// The changes of key at this tick, from `x`: naturals for what the old key had, and then the
    /// new key; from here on the parts are in it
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
        for (staff, part) in parts.iter_mut().enumerate() {
            let mut key = part.key_at(tick);
            if system.looks.comes_at(staff, tick) {
                key = key.or(Some(part.key));
                part.key = key.unwrap_or(part.key);
            }
            let Some(key) = key else {
                continue;
            };
            let naturals_look = system.look(staff, StaffSign::KeyCancellation, tick);
            let look = system.look(staff, StaffSign::KeySignature, tick);
            let mut naturals = naturals(part.clef, part.key, key);
            let mut signs = key_signs(part.clef, key);
            if naturals_look == Look::Omitted {
                naturals.clear();
            }
            if look == Look::Omitted {
                signs.clear();
            }
            part.key = key;
            if naturals.is_empty() && signs.is_empty() {
                continue;
            }
            let mut sign_x = self.signs(canvas, system, &naturals, (staff, naturals_look), x)?;
            if !naturals.is_empty() && !signs.is_empty() {
                sign_x += (AFTER_NATURALS - KEY_ACCIDENTAL_GAP) * space;
            }
            sign_x = self.signs(canvas, system, &signs, (staff, look), sign_x)?;
            let mut change = ChangeBox {
                left: x,
                right: sign_x - KEY_ACCIDENTAL_GAP * space,
                low: f32::INFINITY,
                high: f32::NEG_INFINITY,
            };
            for sign in naturals.iter().chain(&signs) {
                let y = system.lines.y(system.staves[staff], sign.step);
                let bounds = self.outline(sign.glyph)?.bounds;
                change.low = change.low.min(y + bounds.y_min);
                change.high = change.high.max(y + bounds.y_max);
            }
            end = end.max(change.right + AFTER_KEY_SIGNATURE * space);
            part.changes.push(change);
        }
        Some(end)
    }

    /// The time signature that starts at `tick` on every staff, from `x`: the number of beats
    /// right over the middle line and the beat right under it, centered on each other, or a C in
    /// the middle for 4/4 and 2/2 unless the music asks for something else; returns where what is
    /// after it goes
    pub(super) fn time_signature(
        &self,
        canvas: &mut Canvas,
        system: &System,
        time: Time,
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let after = AFTER_TIME_SIGNATURE * system.lines.space;
        let mut looks = system.looks(StaffSign::TimeSignature, tick);
        if system.time_at(tick).is_none() {
            // It is only new for the staves that come here
            for (staff, look) in looks.iter_mut().enumerate() {
                if !system.looks.comes_at(staff, tick) {
                    *look = Look::Omitted;
                }
            }
        }
        if looks.iter().all(|&look| look == Look::Omitted) {
            return Some(x);
        }
        let mut widest = 0.0_f32;
        for (index, &staff) in system.staves.iter().enumerate() {
            let middle = staff + system.lines_of(index).height() / 2.0;
            canvas.hide(looks[index] != Look::Shown);
            let style = system.time_style(index, tick);
            widest = widest.max(self.staff_time(canvas, time, style, (x, middle), space)?);
        }
        canvas.hide(false);
        Some(x + widest + after)
    }

    /// The one of a single staff from `x`, around the `middle` of it; returns how wide it is
    fn staff_time(
        &self,
        canvas: &mut Canvas,
        time: Time,
        style: TimeStyle,
        (x, middle): (f32, f32),
        space: f32,
    ) -> Option<f32> {
        if style == TimeStyle::Letters
            && let Some(sign) = time_sign(time)
        {
            canvas.glyph(self, sign, x, middle)?;
            return self.width(sign);
        }
        let beats = smufl::time_signature_digits(time.beats);
        let mut widest = self.digits_width(&beats)?;
        if style == TimeStyle::BeatsOnly {
            self.centered_digits(canvas, &beats, x, widest, middle)?;
            return Some(widest);
        }
        let beat = smufl::time_signature_digits(time.beat.number());
        widest = widest.max(self.digits_width(&beat)?);
        self.centered_digits(canvas, &beats, x, widest, middle + space)?;
        self.centered_digits(canvas, &beat, x, widest, middle - space)?;
        Some(widest)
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
