//! Articulations at the end of a stem, and fingers, ornaments, fermatas and other signs, which are
//! over or under everything else at their note

use diana_music::{Articulation, Event, Fermata, Side, Sign, Technique};

use super::articulation::articulations_on;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::line::LineGroup;
use super::note::has_stem_on;
use crate::{Engraver, smufl};

/// Between one of them and what is next to it, in staff spaces
const CLEARANCE: f32 = 0.45;
/// Two that are not this far apart stand at different heights
const GAP: f32 = 0.2;

/// Which of them are drawn
#[derive(Clone, Copy, PartialEq)]
pub(super) enum MarkChoice {
    /// The articulations at the ends of the stems
    AtStem,
    /// All others
    Beyond,
}

/// Where one of them is; both heights grow away from the staff, so under it they are the negative
/// of what is drawn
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
        Fermata::Short | Fermata::Normal | Fermata::Long => 1.4,
        Fermata::VeryLong => 1.8,
    }
}

impl Place {
    /// The same this far from the staff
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
    /// line is at `staff`, and makes the boxes next to them reach them;
    /// None when the font has no such glyph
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
            let mut marks: Vec<(char, Side)> = Vec::new();
            if which == MarkChoice::Beyond {
                for &glyph in &events[index].marks_over {
                    marks.push((glyph, Side::Above));
                }
                for &glyph in &events[index].marks_under {
                    marks.push((glyph, Side::Below));
                }
            } else {
                let above = events[index].stem_up == Some(true);
                let side = if above { Side::Above } else { Side::Below };
                for &each in &events[index].stem_marks {
                    marks.push((smufl::articulation(each, above), side));
                }
                if let [Articulation::Staccato | Articulation::Staccatissimo] =
                    events[index].stem_marks[..]
                {
                    center = events[index].stem_x(lines);
                }
            }
            for (glyph, side) in marks {
                let bounds = self.outline(glyph)?.bounds;
                let half_width = (bounds.x_max - bounds.x_min) / 2.0;
                let left = center - half_width;
                let right = center + half_width;

                let edge = match side {
                    Side::Above => {
                        highest(events, changes, left, right).max(staff + lines.height())
                    }
                    Side::Below => -lowest(events, changes, left, right).min(staff),
                };
                let height = bounds.y_max - bounds.y_min;
                let near = edge + CLEARANCE * lines.space;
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
                canvas.glyph(self, glyph, left - bounds.x_min, bottom - bounds.y_min)?;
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
}

/// The glyphs of these marks on one side of the event, from the notes outward: the techniques, but
/// a harmonic after the others and a trill after the fingers, then the fermata and the bow stroke
///
/// They are over it unless the music says otherwise, or are fingers of a chord's lower notes
pub(super) fn outer_marks(event: &Event, side: Side) -> Vec<char> {
    let above = side == Side::Above;
    let mut marks: Vec<char> = Vec::new();
    let mut techniques: Vec<Technique> = Vec::new();
    for &each in event.techniques() {
        if is_on(event, Sign::Technique(each), side) {
            techniques.push(each);
        }
    }
    for &each in &techniques {
        if !matches!(each, Technique::Harmonic | Technique::Trill) {
            marks.push(smufl::technique(each));
        }
    }
    if techniques.contains(&Technique::Harmonic) {
        marks.push(smufl::technique(Technique::Harmonic));
    }
    for number in fingers(event, side) {
        marks.push(smufl::finger(number));
    }
    if techniques.contains(&Technique::Trill) {
        marks.push(smufl::technique(Technique::Trill));
    }
    if let Some(fermata) = event.fermata()
        && is_on(event, Sign::Fermata, side)
    {
        marks.push(smufl::fermata(fermata, above));
    }
    if let Some(stroke) = event.bow()
        && is_on(event, Sign::Bow, side)
    {
        marks.push(smufl::bow(stroke, above));
    }
    marks
}

/// The articulations at the end of the stem, from there outward
pub(super) fn stem_marks(event: &Event, stem_up: bool) -> Vec<Articulation> {
    let side = if stem_up { Side::Above } else { Side::Below };
    if has_stem_on(event, stem_up, side) {
        articulations_on(event, stem_up, side)
    } else {
        Vec::new()
    }
}

/// Whether a sign that is usually over its event is on this side
fn is_on(event: &Event, sign: Sign, side: Side) -> bool {
    event.side(sign).unwrap_or(Side::Above) == side
}

/// Those for the whole event, and then those of a chord's own notes on this side, the finger of
/// the note that is farthest away as the last one
fn fingers(event: &Event, side: Side) -> Vec<u8> {
    let mut fingers: Vec<u8> = Vec::new();
    for (index, &finger) in event.fingers().iter().enumerate() {
        if is_on(event, Sign::Finger(index), side) {
            fingers.push(finger);
        }
    }

    let mut sorted = event.note_fingers().to_vec();
    sorted.sort_by_key(|each| event.pitches()[each.note].diatonic_index());
    // Those that can be on either side are shared out: the lower half goes under the chord, and
    // the upper one, with one more when they are odd, over it
    let mut free = 0;
    for each in &sorted {
        if event.side(Sign::NoteFinger(each.note)).is_none() {
            free += 1;
        }
    }
    let mut of_notes: Vec<u8> = Vec::new();
    let mut before = 0;
    for each in sorted {
        let own_side = match event.side(Sign::NoteFinger(each.note)) {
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
            of_notes.push(each.finger);
        }
    }
    if side == Side::Below {
        of_notes.reverse();
    }
    fingers.extend(of_notes);
    fingers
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
