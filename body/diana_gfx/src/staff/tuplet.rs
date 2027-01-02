//! The number of a tuplet, such as the 3 of a triplet, in a bracket unless a beam already
//! shows which notes belong together

use diana_music::{Event, Omission, Side, Sign, Tuplet, TupletBracket};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, is_across};
use super::ink::Ink;
use super::slur::FROM_BEFORE;
use super::text::sized_text;
use crate::Engraver;

/// All in staff spaces: how far the ends of the bracket point to the notes,
/// and how far everything stays away from the notes and the staff
const HOOK: f32 = 0.7;
const CLEARANCE: f32 = 0.4;
const NUMBER_GAP: f32 = 0.3;
/// The height of a line of its letters
const NUMBER_SIZE: f32 = 1.75;
/// How much the bracket rises or falls for each staff space that its notes do outside of the staff
const SLANT: f32 = 0.75;
/// It rises or falls at least this much, or not at all
const LEAST_RISE: f32 = 0.2;
/// Notes inside the staff tilt it by [`LEAST_RISE`] when they rise or fall at least this much
const RISE_IN_STAFF: f32 = 1.5;
const BRACKET_THICKNESS: f32 = 0.12;

impl Engraver {
    /// Draws the number of every tuplet in these events, which are those of one voice in the
    /// system, and makes their boxes reach it, so that one with others inside goes around those;
    /// `open` are those that go on from the system before, and the ones that go on in the next one
    /// are returned: such a tuplet has its number in both; `end_x` is where the system ends; None
    /// when the font does not have its digits
    pub(super) fn tuplets(
        &self,
        canvas: &mut Canvas,
        system: &System,
        events: &mut [EventBox],
        open: [Option<TupletLook>; 2],
        end_x: f32,
    ) -> Option<[Option<TupletLook>; 2]> {
        let mut next_open: [Option<TupletLook>; 2] = [None; 2];
        for (place, from_before) in open.into_iter().enumerate() {
            let is_inner = place == 0;
            let mut look = from_before;
            let mut start: Option<usize> = None;
            for index in 0..events.len() {
                let event = &events[index];
                let Some(tuplet) = event.tuplet_at(is_inner) else {
                    look = None;
                    start = None;
                    continue;
                };
                let first = *start.get_or_insert(index);
                let its_look = *look.get_or_insert(event.tuplet_look);
                let goes_on = index + 1 == events.len() && !tuplet.is_last;
                if goes_on {
                    next_open[place] = Some(its_look);
                }
                if !tuplet.is_last && !goes_on {
                    continue;
                }
                let notes = &mut events[first..=index];
                let cuts = TupletCut {
                    before: first == 0 && from_before.is_some(),
                    after: goes_on.then_some(end_x),
                };
                if let Some((notes, cuts)) = own_notes(notes, is_inner, cuts)
                    && (is_inner || !is_drawn_already(notes))
                {
                    self.tuplet(canvas, system, is_inner, its_look, notes, cuts)?;
                }
                look = None;
                start = None;
            }
        }
        Some(next_open)
    }

    /// The number goes where the stems of most of the notes go, outside of the staves; at a beam
    /// between two staves it is next to that; the music may also say that it is over or under them
    fn tuplet(
        &self,
        canvas: &mut Canvas,
        system: &System,
        is_inner: bool,
        look: TupletLook,
        notes: &mut [EventBox],
        cuts: TupletCut,
    ) -> Option<()> {
        let notes = under_own_beam(notes, cuts);
        let lines = system.lines;
        let space = lines.space;
        let own_side = look.side;
        let above = match own_side {
            Some(side) => side == Side::Above,
            None => is_above(notes, is_inner),
        };
        let is_across = is_across(notes);
        let has_number = !look.omits_number;
        let has_bracket = !look.omits_bracket && is_in_bracket(look, notes, cuts);
        if !has_number && !has_bracket {
            return Some(());
        }
        let scale = look.scale;
        let font = self.fonts.italic_text.as_ref();
        let mut number = String::new();
        if has_number {
            number = notes[0].tuplet_at(is_inner)?.notes.to_string();
        }
        let size = scale * NUMBER_SIZE;
        let drawn = sized_text(&mut Canvas::new(), font, &number, 0.0, 0.0, space, size)?;
        let width = drawn.right;
        let half_digit = drawn.high / 2.0;
        let away = CLEARANCE * space + half_digit.max(HOOK * space);

        let left = if cuts.before {
            notes[0].left - FROM_BEFORE * space
        } else {
            notes[0].left
        };
        let right = cuts.after.unwrap_or(notes[notes.len() - 1].right);
        let middle = (left + right) / 2.0;
        let mut line = TupletLine::beyond(system, notes, above, (left, right), away);
        if is_across || cuts.before || cuts.after.is_some() {
            line = TupletLine::flat_beyond(system, notes, above, left, away);
        }
        if own_side.is_none() && is_between_staves(notes, cuts) {
            line.y = beside_beam(notes, CLEARANCE * space + half_digit);
            line.slope = 0.0;
        }
        canvas.dip(look.number_ink);
        let number_y = match look.place {
            Some(place) => {
                let staff = system.staves[notes[0].staff];
                staff + system.lines_of(notes[0].staff).height() / 2.0 + place * space
            }
            None => line.at(middle),
        };
        let base = number_y - half_digit;
        sized_text(
            canvas,
            font,
            &number,
            middle - width / 2.0,
            base,
            space,
            size,
        )?;
        canvas.hide(false);
        if look.place.is_some() && has_number {
            // Slurs and words stay where they are without it
            notes[0].room_between.push(ChangeBox {
                left: middle - width / 2.0,
                right: middle + width / 2.0,
                low: number_y - half_digit,
                high: number_y + half_digit,
            });
        }
        for note in notes.iter_mut() {
            if is_across || look.place.is_some() && !has_bracket {
                break;
            }
            let y = line.at(note.center());
            note.include(if above {
                y + half_digit
            } else {
                y - half_digit
            });
            for sign in &note.signs_later {
                if sign.center < right {
                    let y = line.at(sign.center);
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
        canvas.dip(look.bracket_ink);
        for (from, to) in [(left, middle - half_gap), (middle + half_gap, right)] {
            canvas.tilted_line((from, line.at(from)), (to, line.at(to)), thickness);
        }
        let hook = HOOK * space;
        let hook_down = if above { hook } else { 0.0 };
        if !cuts.before {
            canvas.rect(left, line.at(left) - hook_down, thickness, hook);
        }
        if cuts.after.is_none() {
            canvas.rect(
                right - thickness,
                line.at(right) - hook_down,
                thickness,
                hook,
            );
        }
        canvas.hide(false);
        Some(())
    }
}

struct TupletLine {
    left: f32,
    y: f32,
    slope: f32,
}

impl TupletLine {
    /// One that rises or falls with the notes from `left` to `right`, but less than they do, and is
    /// `away` from all of them and the staff
    fn beyond(
        system: &System,
        notes: &[EventBox],
        above: bool,
        (left, right): (f32, f32),
        away: f32,
    ) -> TupletLine {
        let space = system.lines.space;
        let mut played = notes.iter().filter(|note| !note.is_rest());
        let mut rise = 0.0;
        if let Some(first) = played.next()
            && let Some(last) = played.next_back()
        {
            let from = outer_edge(first, above);
            let to = outer_edge(last, above);
            rise = SLANT * (beyond_staff(system, last, above) - beyond_staff(system, first, above));
            if rise.abs() < LEAST_RISE * space {
                rise = 0.0;
                if (to - from).abs() >= RISE_IN_STAFF * space {
                    rise = (LEAST_RISE * space).copysign(to - from);
                }
            }
        }
        let mut line = TupletLine {
            left,
            y: 0.0,
            slope: rise / (right - left).max(f32::EPSILON),
        };
        line.move_beyond(system, notes, above, away);
        line
    }

    fn flat_beyond(
        system: &System,
        notes: &[EventBox],
        above: bool,
        left: f32,
        away: f32,
    ) -> TupletLine {
        let mut line = TupletLine {
            left,
            y: 0.0,
            slope: 0.0,
        };
        line.move_beyond(system, notes, above, away);
        line
    }

    fn move_beyond(&mut self, system: &System, notes: &[EventBox], above: bool, away: f32) {
        let mut farthest = f32::NEG_INFINITY;
        let toward = if above { 1.0 } else { -1.0 };
        for note in notes {
            let end = beyond_staff(system, note, above) + toward * away;
            farthest = farthest.max(toward * (end - self.at(note.center())));
        }
        self.y += toward * farthest;
    }

    fn at(&self, x: f32) -> f32 {
        self.y + self.slope * (x - self.left)
    }
}

/// The end of this note and its stem on one side
fn outer_edge(note: &EventBox, above: bool) -> f32 {
    if above { note.high } else { note.low }
}

/// The same, or the edge of its staff when that is farther out
fn beyond_staff(system: &System, note: &EventBox, above: bool) -> f32 {
    if above {
        note.high.max(system.top_line(note.staff))
    } else {
        note.low.min(system.staves[note.staff])
    }
}

/// How a tuplet looks, as the music says where it starts
#[derive(Clone, Copy)]
pub(super) struct TupletLook {
    scale: f32,
    /// Where its number is, if the music says so
    side: Option<Side>,
    /// How far the middle of its number is over the middle line, in staff spaces
    place: Option<f32>,
    omits_number: bool,
    omits_bracket: bool,
    /// When it has one otherwise
    bracket: TupletBracket,
    number_ink: Ink,
    bracket_ink: Ink,
}

impl TupletLook {
    pub(super) fn of(event: &Event, scale: f32) -> TupletLook {
        TupletLook {
            scale,
            side: event.side(Sign::Tuplet),
            place: event
                .tuplet_number_place()
                .map(|place| place as f32 / 100.0),
            omits_number: event.omits(Omission::TupletNumber),
            omits_bracket: event.omits(Omission::TupletBracket),
            bracket: event.tuplet_bracket(),
            number_ink: Ink::of(event, Omission::TupletNumber),
            bracket_ink: Ink::of(event, Omission::TupletBracket),
        }
    }
}

/// Where a system has only a part of a tuplet
#[derive(Clone, Copy)]
struct TupletCut {
    /// Whether it starts in the system before
    before: bool,
    /// Where this system ends, when it goes on in the next one
    after: Option<f32>,
}

impl EventBox {
    fn tuplet_at(&self, is_inner: bool) -> Option<Tuplet> {
        if is_inner {
            self.inner_tuplet
        } else {
            self.tuplet
        }
    }

    /// Whether it is in the same voice as the tuplet itself, not in one inside of it
    fn is_own(&self, is_inner: bool) -> bool {
        self.tuplet_at(is_inner)
            .is_some_and(|tuplet| !tuplet.is_part)
    }
}

/// From the first to the last of these notes that are in the same voice as the tuplet itself; None
/// when all of them are in voices inside of it
fn own_notes(
    notes: &mut [EventBox],
    is_inner: bool,
    cuts: TupletCut,
) -> Option<(&mut [EventBox], TupletCut)> {
    let first = notes.iter().position(|note| note.is_own(is_inner))?;
    let last = notes.iter().rposition(|note| note.is_own(is_inner))?;
    let own_cuts = TupletCut {
        before: cuts.before && first == 0,
        after: cuts.after.filter(|_| last + 1 == notes.len()),
    };
    Some((&mut notes[first..=last], own_cuts))
}

/// Whether an equal tuplet inside this one has all of its notes: they show it only once
fn is_drawn_already(notes: &[EventBox]) -> bool {
    notes.iter().all(|note| note.inner_tuplet == note.tuplet)
}

/// Whether at least half of the notes have their stems up; the rests do not count; where some of
/// them are in one of several voices it is on the side of that one
fn is_above(notes: &[EventBox], is_inner: bool) -> bool {
    let own = || notes.iter().filter(|note| note.is_own(is_inner));
    for note in own() {
        if let Some(side) = note.side {
            return side == Side::Above;
        }
    }
    let mut up = 0;
    let mut down = 0;
    for note in own() {
        match note.stem_up {
            Some(true) => up += 1,
            Some(false) => down += 1,
            None => {}
        }
    }
    up >= down
}

/// All of them, or only what can be seen of them when that has a beam of its own
fn under_own_beam(notes: &mut [EventBox], cuts: TupletCut) -> &mut [EventBox] {
    let Some(start) = notes.iter().position(|note| !note.is_skip) else {
        return notes;
    };
    let end = notes
        .iter()
        .rposition(|note| !note.is_skip)
        .unwrap_or(start)
        + 1;
    if has_own_beam(&notes[start..end], cuts) {
        &mut notes[start..end]
    } else {
        notes
    }
}

/// Whether they have a beam of their own that their stems reach from two staves
fn is_between_staves(notes: &[EventBox], cuts: TupletCut) -> bool {
    let mut up = false;
    let mut down = false;
    for note in notes {
        up |= note.stem_up == Some(true);
        down |= note.stem_up == Some(false);
    }
    up && down && has_own_beam(notes, cuts)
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

fn is_in_bracket(look: TupletLook, notes: &[EventBox], cuts: TupletCut) -> bool {
    match look.bracket {
        TupletBracket::Usual => !has_own_beam(notes, cuts),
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

/// One that goes on in another line has a bracket in both, also under a beam
fn has_own_beam(notes: &[EventBox], cuts: TupletCut) -> bool {
    if cuts.before || cuts.after.is_some() {
        return false;
    }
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
