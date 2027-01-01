//! The number of a tuplet, such as the 3 of a triplet, in a bracket unless a beam already
//! shows which notes belong together

use diana_music::{Side, Tuplet, TupletBracket};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, is_across};
use crate::{Engraver, smufl};

/// All in staff spaces: how far the ends of the bracket point to the notes,
/// and how far everything stays away from the notes and the staff
const HOOK: f32 = 0.7;
const CLEARANCE: f32 = 0.4;
const NUMBER_GAP: f32 = 0.3;
const DIGIT_GAP: f32 = 0.08;
const BRACKET_THICKNESS: f32 = 0.12;

impl Engraver {
    /// Draws the number of every tuplet in these events, which are those of one voice in the
    /// system, and makes their boxes reach it, so that one with others inside goes around those;
    /// None when the font does not have its digits
    pub(super) fn tuplets(
        &self,
        canvas: &mut Canvas,
        system: &System,
        events: &mut [EventBox],
    ) -> Option<()> {
        for is_inner in [true, false] {
            let mut start: Option<usize> = None;
            for index in 0..events.len() {
                let event = &events[index];
                let tuplet = if is_inner {
                    event.inner_tuplet
                } else {
                    event.tuplet
                };
                let Some(tuplet) = tuplet else {
                    continue;
                };
                let first = *start.get_or_insert(index);
                if tuplet.is_last {
                    let notes = &mut events[first..=index];
                    if !tuplet.is_part && (is_inner || !is_drawn_already(tuplet, notes)) {
                        self.tuplet(canvas, system, tuplet.notes, notes)?;
                    }
                    start = None;
                }
            }
        }
        Some(())
    }

    /// The number goes where the stems of most of the notes go, outside of the staves; at a beam
    /// between two staves it is next to that; the music may also say that it is over or under them
    fn tuplet(
        &self,
        canvas: &mut Canvas,
        system: &System,
        number: u32,
        notes: &mut [EventBox],
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let own_side = notes[0].tuplet_side;
        let above = match own_side {
            Some(side) => side == Side::Above,
            None => is_above(notes),
        };
        let mut low = f32::INFINITY;
        let mut high = f32::NEG_INFINITY;
        for note in notes.iter() {
            low = low.min(note.low).min(system.staves[note.staff]);
            high = high.max(note.high).max(system.top_line(note.staff));
        }
        let is_across = is_across(notes);
        let has_number = !notes[0].omits_tuplet_number;
        let has_bracket = !notes[0].omits_tuplet_bracket && is_in_bracket(notes);
        if !has_number && !has_bracket {
            return Some(());
        }
        let scale = notes[0].scale;
        let mut digits: Vec<char> = Vec::new();
        if has_number {
            digits = smufl::small_digits(number);
        }
        let mut width = -DIGIT_GAP * space;
        let mut half_digit = 0.0_f32;
        for &digit in &digits {
            let bounds = self.outline(digit)?.bounds;
            width += scale * (bounds.x_max - bounds.x_min) + DIGIT_GAP * space;
            half_digit = half_digit.max(scale * (bounds.y_max - bounds.y_min) / 2.0);
        }
        let away = CLEARANCE * space + half_digit.max(HOOK * space);
        let mut y = if above { high + away } else { low - away };
        if own_side.is_none() && is_between_staves(notes) {
            y = beside_beam(notes, CLEARANCE * space + half_digit);
        }

        let left = notes[0].left;
        let right = notes[notes.len() - 1].right;
        let middle = (left + right) / 2.0;
        let mut digit_x = middle - width / 2.0;
        canvas.dip(notes[0].tuplet_number_ink);
        for digit in digits {
            let bounds = self.outline(digit)?.bounds;
            let digit_y = y - scale * (bounds.y_min + bounds.y_max) / 2.0;
            canvas.scaled_glyph(self, digit, digit_x - scale * bounds.x_min, digit_y, scale)?;
            digit_x += scale * (bounds.x_max - bounds.x_min) + DIGIT_GAP * space;
        }
        canvas.hide(false);
        for note in notes.iter_mut() {
            if is_across {
                break;
            }
            note.include(if above {
                y + half_digit
            } else {
                y - half_digit
            });
            for sign in &note.signs_later {
                if sign.center < right {
                    note.room_between.push(ChangeBox {
                        left: sign.center - space,
                        right: sign.center + space,
                        low: y - half_digit,
                        high: y + half_digit,
                    });
                }
            }
        }
        if !has_bracket {
            return Some(());
        }

        let thickness = BRACKET_THICKNESS * space;
        let half_gap = if has_number {
            width / 2.0 + NUMBER_GAP * space
        } else {
            0.0
        };
        if middle - half_gap <= left {
            return Some(());
        }
        canvas.dip(notes[0].tuplet_bracket_ink);
        canvas.line(left, middle - half_gap, y, thickness);
        canvas.line(middle + half_gap, right, y, thickness);
        let hook = HOOK * space;
        let hook_y = if above { y - hook } else { y };
        canvas.rect(left, hook_y, thickness, hook);
        canvas.rect(right - thickness, hook_y, thickness, hook);
        canvas.hide(false);
        Some(())
    }
}

/// Whether an equal tuplet inside this one has all of its notes: they show it only once
fn is_drawn_already(tuplet: Tuplet, notes: &[EventBox]) -> bool {
    for (index, note) in notes.iter().enumerate() {
        let is_last = index == notes.len() - 1;
        if note.inner_tuplet != Some(Tuplet { is_last, ..tuplet }) {
            return false;
        }
    }
    true
}

/// Whether at least half of the notes have their stems up; the rests do not count; where some of
/// them are in one of several voices it is on the side of that one
fn is_above(notes: &[EventBox]) -> bool {
    for note in notes {
        if let Some(side) = note.side {
            return side == Side::Above;
        }
    }
    let mut up = 0;
    let mut down = 0;
    for note in notes {
        match note.stem_up {
            Some(true) => up += 1,
            Some(false) => down += 1,
            None => {}
        }
    }
    up >= down
}

/// Whether they have a beam of their own that their stems reach from two staves
fn is_between_staves(notes: &[EventBox]) -> bool {
    let mut up = false;
    let mut down = false;
    for note in notes {
        up |= note.stem_up == Some(true);
        down |= note.stem_up == Some(false);
    }
    up && down && has_own_beam(notes)
}

/// The height of a number this far from the middle of their beam, on the side where the stem that
/// is nearest to it is not
fn beside_beam(notes: &[EventBox], away: f32) -> f32 {
    let last = &notes[notes.len() - 1];
    let middle = (notes[0].left + last.right) / 2.0;
    let mut nearest = &notes[0];
    for note in notes {
        if (note.center() - middle).abs() < (nearest.center() - middle).abs() {
            nearest = note;
        }
    }
    let beam = (beam_end(&notes[0]) + beam_end(last)) / 2.0;
    if nearest.stem_up == Some(false) {
        beam - away
    } else {
        beam + away
    }
}

fn beam_end(note: &EventBox) -> f32 {
    if note.stem_up == Some(false) {
        note.low
    } else {
        note.high
    }
}

fn is_in_bracket(notes: &[EventBox]) -> bool {
    match notes[0].tuplet_bracket {
        TupletBracket::Usual => !has_own_beam(notes),
        TupletBracket::Never => false,
        TupletBracket::Always => true,
        TupletBracket::WithoutBeam => !are_under_one_beam(notes),
    }
}

fn are_under_one_beam(notes: &[EventBox]) -> bool {
    for (index, note) in notes.iter().enumerate() {
        match note.beam {
            Some(role) if index == 0 || !role.first => {}
            _ => return false,
        }
    }
    true
}

fn has_own_beam(notes: &[EventBox]) -> bool {
    for (index, note) in notes.iter().enumerate() {
        let is_first = index == 0;
        let is_last = index == notes.len() - 1;
        match note.beam {
            Some(role) if role.first == is_first && role.last == is_last => {}
            _ => return false,
        }
    }
    true
}
