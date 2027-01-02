//! Articulations at the end of a stem, and fingers, ornaments, fermatas and other signs, which are
//! over or under everything else at their note

use super::ink::Ink;
use diana_music::{Articulation, Event, Fermata, Side, Sign, THUMB, Technique};

use super::articulation::{articulations_on, is_small};
use super::canvas::Canvas;
use super::drawn_sign::DrawnSign;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::layout::{Layout, NATURAL_GAP};
use super::line::LineGroup;
use super::note::has_stem_on;
use crate::{Engraver, smufl};

const CLEARANCE: f32 = 0.45;
/// Two that are not this far apart stand at different heights
const GAP: f32 = 0.2;

/// The number of a string, all in staff spaces: how large its circle is, and how high the number
/// may be in it and how wide
const CIRCLE: f32 = 1.75;
const CIRCLE_THICKNESS: f32 = 0.12;
const NUMBER_HEIGHT: f32 = 1.0;
const NUMBER_WIDTH: f32 = 1.2;

/// How large an accidental is there, beside one in front of a note
const ACCIDENTAL_SCALE: f32 = 0.8;

#[derive(Clone, Copy)]
pub(super) enum OuterMark {
    Glyph(char),
    Accidental {
        glyph: char,
        has_natural: bool,
    },
    Finger(char),
    Technique(Technique),
    Drawn(DrawnSign),
    Thumb,
    /// The letter of a finger that plucks
    Pluck(u8),
    /// In a circle, so that it is not taken for a finger
    StringNumber(u8),
}

/// Which of them are drawn
#[derive(Clone, Copy, PartialEq)]
pub(super) enum MarkChoice {
    AtStem,
    Beyond,
}

/// Where one of them is; both heights grow away from the staff, so under it they are negative
pub(super) struct Place {
    pub(super) side: Side,
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) near: f32,
    pub(super) far: f32,
}

/// Half of the width of a fermata or a bit more, in staff spaces: it is wider than a head
pub(super) const fn fermata_reach(fermata: Fermata) -> f32 {
    match fermata {
        Fermata::VeryLong => 1.8,
        _ => 1.4,
    }
}

impl Place {
    pub(super) fn at(self, near: f32) -> Place {
        Place {
            near,
            far: near + self.far - self.near,
            ..self
        }
    }
}

impl Engraver {
    /// Draws these marks of the events, which are those of one system on the staff whose bottom
    /// line is at `staff`, and makes the boxes next to them reach them; None when the font has no
    /// such glyph
    pub(super) fn outer_marks(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &mut [EventBox],
        changes: &[ChangeBox],
        which: MarkChoice,
    ) -> Option<()> {
        let mut drawn: Vec<Place> = Vec::new();
        for index in 0..events.len() {
            let mut center = events[index].center();
            let mut marks: Vec<(OuterMark, Side)> = Vec::new();
            if which == MarkChoice::Beyond {
                for &mark in &events[index].marks_over {
                    marks.push((mark, Side::Above));
                }
                for &mark in &events[index].marks_under {
                    marks.push((mark, Side::Below));
                }
            } else {
                let above = events[index].stem_up == Some(true);
                let side = if above { Side::Above } else { Side::Below };
                for &each in &events[index].stem_marks {
                    marks.push((OuterMark::Glyph(smufl::articulation(each, above)), side));
                }
                if let [Articulation::Staccato | Articulation::Staccatissimo] =
                    events[index].stem_marks[..]
                {
                    center = events[index].stem_x(lines);
                }
            }
            let scale = events[index].scale;
            let script_ink = events[index].script_ink;
            let finger_ink = events[index].finger_ink;
            let finger_padding = events[index].finger_padding;
            let finger_scale = scale * events[index].finger_scale;
            let script_padding = events[index].script_padding;
            for (mark, side) in marks {
                let scale = if is_finger(mark) { finger_scale } else { scale };
                let (width, height) = self.mark_size(lines.space, mark)?;
                let (width, height) = (scale * width, scale * height);
                let half_width = width / 2.0;
                let left = center - half_width;
                let right = center + half_width;

                let edge = match side {
                    Side::Above => {
                        highest(events, changes, left, right).max(staff + lines.height())
                    }
                    Side::Below => -lowest(events, changes, left, right).min(staff),
                };
                let mut near = edge + CLEARANCE * lines.space;
                if let Some(padding) = finger_padding
                    && is_finger(mark)
                {
                    let least = staff + lines.height() + near - edge;
                    near = padded(edge, padding, side, least, lines.space);
                }
                if let Some(padding) = script_padding
                    && is_script(mark)
                {
                    near = edge + padding as f32 / 100.0 * lines.space;
                }
                let place = free_place(
                    &drawn,
                    lines,
                    Place {
                        side,
                        left,
                        right,
                        near,
                        far: near + height,
                    },
                );
                let bottom = match side {
                    Side::Above => place.near,
                    Side::Below => -place.far,
                };
                canvas.dip(match mark {
                    _ if is_finger(mark) => finger_ink,
                    OuterMark::Pluck(_)
                    | OuterMark::StringNumber(_)
                    | OuterMark::Accidental { .. } => Ink::PLAIN,
                    _ => script_ink,
                });
                self.outer_mark(canvas, lines.space, scale, mark, (left, bottom))?;
                canvas.hide(false);
                for event in events.iter_mut() {
                    if event.left < right && event.right > left {
                        event.include(bottom);
                        event.include(bottom + height);
                    }
                }
                drawn.push(place);
            }
        }
        Some(())
    }

    /// Draws these marks of a grace note, `scale` times as large, away from its heads and stem,
    /// which are in `room`, and from the staff whose bottom line is at `staff`; adds them to `room`
    pub(super) fn small_marks(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        room: &mut ChangeBox,
        (event, stem_up, accidentals): (&Event, bool, &[OuterMark]),
        scale: f32,
    ) -> Option<()> {
        let center = (room.left + room.right) / 2.0;
        let clearance = scale * CLEARANCE * lines.space;
        for side in [Side::Above, Side::Below] {
            for mark in small_marks_on(event, stem_up, accidentals, side) {
                // These are small already
                let scale = match mark {
                    OuterMark::Accidental { .. } => 1.0,
                    _ => scale,
                };
                let (width, height) = self.mark_size(lines.space, mark)?;
                let edge = match side {
                    Side::Above => room.high.max(staff + lines.height()),
                    Side::Below => -room.low.min(staff),
                };
                let mut near = edge + clearance;
                if let Some(padding) = event.finger_padding()
                    && is_finger(mark)
                {
                    let least = staff + lines.height() + clearance;
                    near = padded(edge, padding, side, least, lines.space);
                }
                if let Some(padding) = event.script_padding()
                    && is_script(mark)
                {
                    near = edge + padding as f32 / 100.0 * lines.space;
                }
                let bottom = match side {
                    Side::Above => near,
                    Side::Below => -near - scale * height,
                };
                let left = center - scale * width / 2.0;
                self.outer_mark(canvas, lines.space, scale, mark, (left, bottom))?;
                room.include(bottom);
                room.include(bottom + scale * height);
            }
        }
        Some(())
    }

    /// How wide the widest one of these is before they are made smaller; 0 without any
    pub(super) fn small_marks_width(
        &self,
        lines: LineGroup,
        event: &Event,
        stem_up: bool,
        accidentals: &[OuterMark],
    ) -> Option<f32> {
        let mut widest = 0.0_f32;
        for side in [Side::Above, Side::Below] {
            for mark in small_marks_on(event, stem_up, accidentals, side) {
                widest = widest.max(self.mark_size(lines.space, mark)?.0);
            }
        }
        Some(widest)
    }

    /// How wide it is; None when the font has no such glyph
    pub(super) fn technique_width(&self, lines: LineGroup, technique: Technique) -> Option<f32> {
        Some(
            self.mark_size(lines.space, technique_mark(technique, Side::Above))?
                .0,
        )
    }

    /// As large as at notes that are not small
    pub(super) fn mark_size(&self, space: f32, mark: OuterMark) -> Option<(f32, f32)> {
        if let Some(sign) = drawn_sign(mark) {
            let (width, height) = sign.size();
            return Some((width * space, height * space));
        }
        match mark {
            OuterMark::Technique(technique) => {
                self.mark_size(space, OuterMark::Glyph(smufl::technique(technique)?))
            }
            OuterMark::Drawn(_) | OuterMark::Thumb => None,
            OuterMark::Pluck(finger) => self.pluck_size(space, finger),
            OuterMark::Glyph(glyph) | OuterMark::Finger(glyph) => {
                let bounds = self.outline(glyph)?.bounds;
                Some((bounds.x_max - bounds.x_min, bounds.y_max - bounds.y_min))
            }
            OuterMark::StringNumber(_) => Some((CIRCLE * space, CIRCLE * space)),
            OuterMark::Accidental { glyph, has_natural } => {
                let (mut width, mut height) = self.mark_size(space, OuterMark::Glyph(glyph))?;
                if has_natural {
                    let natural = OuterMark::Glyph(smufl::NATURAL);
                    let (natural_width, natural_height) = self.mark_size(space, natural)?;
                    width += natural_width + NATURAL_GAP * space;
                    height = height.max(natural_height);
                }
                Some((ACCIDENTAL_SCALE * width, ACCIDENTAL_SCALE * height))
            }
        }
    }

    /// Draws one whose lower left corner is there, `scale` times as large
    pub(super) fn outer_mark(
        &self,
        canvas: &mut Canvas,
        space: f32,
        scale: f32,
        mark: OuterMark,
        (left, bottom): (f32, f32),
    ) -> Option<()> {
        let small = scale * space;
        if let Some(sign) = drawn_sign(mark) {
            sign.draw(canvas, small, (left, bottom));
            return Some(());
        }
        let number = match mark {
            OuterMark::Technique(technique) => {
                let glyph = OuterMark::Glyph(smufl::technique(technique)?);
                return self.outer_mark(canvas, space, scale, glyph, (left, bottom));
            }
            OuterMark::Drawn(_) | OuterMark::Thumb => return None,
            OuterMark::Pluck(finger) => {
                return self.pluck_over_or_under(canvas, small, finger, (left, bottom));
            }
            OuterMark::Glyph(glyph) | OuterMark::Finger(glyph) => {
                let bounds = self.outline(glyph)?.bounds;
                let x = left - scale * bounds.x_min;
                canvas.scaled_glyph(self, glyph, x, bottom - scale * bounds.y_min, scale)?;
                return Some(());
            }
            OuterMark::Accidental { glyph, has_natural } => {
                let scale = ACCIDENTAL_SCALE * scale;
                let mut x = left;
                if has_natural {
                    let natural = OuterMark::Glyph(smufl::NATURAL);
                    self.outer_mark(canvas, space, scale, natural, (x, bottom))?;
                    let (width, _) = self.mark_size(space, natural)?;
                    x += scale * (width + NATURAL_GAP * space);
                }
                let glyph = OuterMark::Glyph(glyph);
                return self.outer_mark(canvas, space, scale, glyph, (x, bottom));
            }
            OuterMark::StringNumber(number) => number,
        };
        let radius = CIRCLE / 2.0 * small;
        let (x, y) = (left + radius, bottom + radius);
        let thickness = CIRCLE_THICKNESS * small;
        canvas.circle((x, y), radius - thickness / 2.0, thickness);

        let mut digits: Vec<char> = Vec::new();
        if number >= 10 {
            digits.push(smufl::finger(number / 10));
        }
        digits.push(smufl::finger(number % 10));
        let mut width = 0.0;
        let mut height = 0.0_f32;
        for &digit in &digits {
            let bounds = self.outline(digit)?.bounds;
            width += bounds.x_max - bounds.x_min;
            height = height.max(bounds.y_max - bounds.y_min);
        }
        let scale = (NUMBER_HEIGHT * small / height).min(NUMBER_WIDTH * small / width);
        let mut digit_x = x - scale * width / 2.0;
        for digit in digits {
            let bounds = self.outline(digit)?.bounds;
            let digit_y = y - scale * (bounds.y_min + bounds.y_max) / 2.0;
            canvas.scaled_glyph(self, digit, digit_x - scale * bounds.x_min, digit_y, scale)?;
            digit_x += scale * (bounds.x_max - bounds.x_min);
        }
        Some(())
    }
}

/// The marks of a grace note beyond its stem, or beyond its slur on the side of its heads: all but
/// the articulations that are right at the heads
fn small_marks_on(
    event: &Event,
    stem_up: bool,
    accidentals: &[OuterMark],
    side: Side,
) -> Vec<OuterMark> {
    let above = side == Side::Above;
    let mut marks: Vec<OuterMark> = Vec::new();
    for articulation in articulations_on(event, stem_up, side) {
        if has_stem_on(event, stem_up, side) || !is_small(articulation) {
            marks.push(OuterMark::Glyph(smufl::articulation(articulation, above)));
        }
    }
    marks.extend(outer_marks(event, stem_up, accidentals, side));
    marks
}

fn technique_mark(technique: Technique, side: Side) -> OuterMark {
    match DrawnSign::of(technique, side) {
        Some(sign) => OuterMark::Drawn(sign),
        None => OuterMark::Technique(technique),
    }
}

fn drawn_sign(mark: OuterMark) -> Option<DrawnSign> {
    match mark {
        OuterMark::Drawn(sign) => Some(sign),
        OuterMark::Thumb => Some(DrawnSign::Thumb),
        _ => None,
    }
}

/// These marks on one side of the event, from the notes outward: these accidentals of its notes,
/// from the lowest one, then the techniques, but a harmonic after the others, then the fingers and
/// the strings, and last a trill, the fermata and the bow stroke; the music may ask for those last
/// ones to come first, after a harmonic and a left heel
pub(super) fn outer_marks(
    event: &Event,
    stem_up: bool,
    accidentals: &[OuterMark],
    side: Side,
) -> Vec<OuterMark> {
    let mut techniques = techniques_on(event, stem_up, side);
    let mut marks: Vec<OuterMark> = Vec::new();
    if event.has_scripts_first() {
        for first in [Technique::Harmonic, Technique::LeftHeel] {
            if techniques.contains(&first) {
                marks.push(technique_mark(first, side));
                techniques.retain(|&each| each != first);
            }
        }
        marks.extend(far_scripts(event, &techniques, side));
    }
    if is_on(event, Sign::Accidental, side) {
        marks.extend_from_slice(accidentals);
    }
    for &each in &techniques {
        if !matches!(each, Technique::Harmonic | Technique::Trill) {
            marks.push(technique_mark(each, side));
        }
    }
    if techniques.contains(&Technique::Harmonic) {
        marks.push(OuterMark::Technique(Technique::Harmonic));
    }
    for number in fingers(event, side) {
        marks.push(match number {
            THUMB => OuterMark::Thumb,
            _ => OuterMark::Finger(smufl::finger(number)),
        });
    }
    for finger in plucks(event, side) {
        marks.push(OuterMark::Pluck(finger));
    }
    for number in strings(event, side) {
        marks.push(OuterMark::StringNumber(number));
    }
    if !event.has_scripts_first() {
        marks.extend(far_scripts(event, &techniques, side));
    }
    marks
}

fn techniques_on(event: &Event, stem_up: bool, side: Side) -> Vec<Technique> {
    let mut techniques: Vec<Technique> = Vec::new();
    for &each in event.techniques() {
        if each == Technique::Schleifer {
            continue; // It is in front of the note
        }
        let usual = match each {
            Technique::Espressivo if stem_up => Side::Below,
            _ => each.own_side().unwrap_or(Side::Above),
        };
        if event.side(Sign::Technique(each)).unwrap_or(usual) == side {
            techniques.push(each);
        }
    }
    techniques
}

/// The trill among these techniques, the fermata and the bow stroke
fn far_scripts(event: &Event, techniques: &[Technique], side: Side) -> Vec<OuterMark> {
    let above = side == Side::Above;
    let mut marks: Vec<OuterMark> = Vec::new();
    if techniques.contains(&Technique::Trill) {
        marks.push(OuterMark::Technique(Technique::Trill));
    }
    if let Some(fermata) = event.fermata()
        && is_on(event, Sign::Fermata, side)
    {
        if let Some(sign) = DrawnSign::of_fermata(fermata, side) {
            marks.push(OuterMark::Drawn(sign));
        } else if let Some(glyph) = smufl::fermata(fermata, above) {
            marks.push(OuterMark::Glyph(glyph));
        }
    }
    if let Some(stroke) = event.bow()
        && is_on(event, Sign::Bow, side)
    {
        marks.push(OuterMark::Glyph(smufl::bow(stroke, above)));
    }
    marks
}

/// The same with the articulations that are beyond the slurs on this side, which come first
pub(super) fn all_outer_marks(layout: &Layout, side: Side) -> Vec<OuterMark> {
    let event = &layout.placed.event;
    let mut marks: Vec<OuterMark> = Vec::new();
    if layout.placed.sides_beyond_slurs.contains(&side) {
        let above = side == Side::Above;
        for each in articulations_on(event, layout.stem_up, side) {
            marks.push(OuterMark::Glyph(smufl::articulation(each, above)));
        }
    }
    marks.extend(outer_marks(event, layout.stem_up, &layout.outside, side));
    marks
}

pub(super) fn stem_marks(event: &Event, stem_up: bool) -> Vec<Articulation> {
    let side = if stem_up { Side::Above } else { Side::Below };
    if has_stem_on(event, stem_up, side) {
        articulations_on(event, stem_up, side)
    } else {
        Vec::new()
    }
}

pub(super) const fn is_finger(mark: OuterMark) -> bool {
    matches!(mark, OuterMark::Finger(_) | OuterMark::Thumb)
}

/// Whether it is an articulation, a fermata or the like
const fn is_script(mark: OuterMark) -> bool {
    matches!(
        mark,
        OuterMark::Glyph(_) | OuterMark::Technique(_) | OuterMark::Drawn(_)
    )
}

/// How far out a finger is that has this padding, in hundredths of a staff space, from what is
/// there up to `edge`; over the staff it is not nearer than `least`, as usual
fn padded(edge: f32, padding: u32, side: Side, least: f32, space: f32) -> f32 {
    let near = edge + padding as f32 / 100.0 * space;
    match side {
        Side::Above => near.max(least),
        Side::Below => near,
    }
}

fn is_on(event: &Event, sign: Sign, side: Side) -> bool {
    event.side(sign).unwrap_or(Side::Above) == side
}

/// Those for the whole event, and then those of a chord's own notes on this side
fn fingers(event: &Event, side: Side) -> Vec<u8> {
    let mut fingers: Vec<u8> = Vec::new();
    for (index, &finger) in event.fingers().iter().enumerate() {
        if is_on(event, Sign::Finger(index), side) {
            fingers.push(finger);
        }
    }
    let mut of_notes: Vec<NoteNumber> = Vec::new();
    for each in event.note_fingers() {
        if event.head_side(Sign::NoteFinger(each.note)).is_some() {
            continue;
        }
        of_notes.push(NoteNumber {
            note: each.note,
            number: each.finger,
            side: event.side(Sign::NoteFinger(each.note)),
        });
    }
    fingers.extend(numbers_on(event, of_notes, side));
    fingers
}

fn strings(event: &Event, side: Side) -> Vec<u8> {
    let mut of_notes: Vec<NoteNumber> = Vec::new();
    for each in event.note_strings() {
        if event.head_side(Sign::NoteString(each.note)).is_some() {
            continue;
        }
        of_notes.push(NoteNumber {
            note: each.note,
            number: each.string,
            side: event.side(Sign::NoteString(each.note)),
        });
    }
    numbers_on(event, of_notes, side)
}

/// Only those that the music puts there: the others are beside their notes
fn plucks(event: &Event, side: Side) -> Vec<u8> {
    let mut of_notes: Vec<NoteNumber> = Vec::new();
    for each in event.note_plucks() {
        let own_side = event.side(Sign::NotePluck(each.note));
        if own_side.is_some() {
            of_notes.push(NoteNumber {
                note: each.note,
                number: each.finger,
                side: own_side,
            });
        }
    }
    numbers_on(event, of_notes, side)
}

/// The finger or string of one note of a chord
struct NoteNumber {
    note: usize,
    number: u8,
    /// None where it can be on either side
    side: Option<Side>,
}

/// Those on this side, the one of the note that is farthest away as the last one
fn numbers_on(event: &Event, mut all: Vec<NoteNumber>, side: Side) -> Vec<u8> {
    all.sort_by_key(|each| event.pitches()[each.note].diatonic_index());
    // Those that can be on either side are shared out: the lower half goes under the chord, and
    // the upper one, with one more when they are odd, over it
    let mut free = 0;
    for each in &all {
        if each.side.is_none() {
            free += 1;
        }
    }
    let mut numbers: Vec<u8> = Vec::new();
    let mut before = 0;
    for each in all {
        let own_side = match each.side {
            Some(own_side) => own_side,
            None => {
                before += 1;
                if before <= free / 2 {
                    Side::Below
                } else {
                    Side::Above
                }
            }
        };
        if own_side == side {
            numbers.push(each.number);
        }
    }
    if side == Side::Below {
        numbers.reverse();
    }
    numbers
}

/// The place nearest to the staff, from `wanted` outward, that touches none of these
pub(super) fn free_place(drawn: &[Place], lines: LineGroup, wanted: Place) -> Place {
    let gap = GAP * lines.space;
    let mut place = wanted;
    while let Some(other) = drawn.iter().find(|other| {
        other.side == place.side
            && other.right + gap > place.left
            && other.left - gap < place.right
            && other.far > place.near
            && other.near < place.far
    }) {
        let height = place.far - place.near;
        place.near = other.far + CLEARANCE * lines.space;
        place.far = place.near + height;
    }
    place
}
