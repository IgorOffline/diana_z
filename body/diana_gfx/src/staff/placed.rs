//! Each part's events by the tick they start on, with their ties and beam groups

use std::collections::BTreeMap;
use std::slice;

use diana_music::{Clef, Event, Meter, Pitch, beam_groups};

use super::beam::BeamRole;
use super::line::staff_position;

/// A part's events by the tick they start on, where 0 is the start of the first bar,
/// even when only the end of that bar is there, as a pickup
#[derive(Clone)]
pub(super) struct Placed {
    pub(super) events: BTreeMap<u32, PlacedEvent>,
    /// Where the last event ends
    pub(super) end: u32,
}

/// One event of a part, with what drawing it needs to know about its neighbors
#[derive(Clone)]
pub(super) struct PlacedEvent {
    pub(super) event: Event,
    /// The one that it is drawn in
    pub(super) clef: Clef,
    /// The pitches that a tie holds on from the event before: they get no accidental again,
    /// and their ties end here
    pub(super) tied_in: Vec<Pitch>,
    /// The side of the slur that starts here; None when none does
    pub(super) slur: Option<Side>,
    /// None when it is not beamed
    pub(super) beam: Option<BeamRole>,
}

/// The side of the notes that something is drawn on
#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum Side {
    Above,
    Below,
}

impl Placed {
    /// The part's events by start, with the beam groups diana_music finds and the way each
    /// group's stems go; `clef` holds until an event changes it, and `middle` is the staff position
    /// of the middle line
    pub(super) fn new(part: &[Event], clef: Clef, meter: &Meter, middle: i32) -> Placed {
        let clefs = clefs(part, clef);
        let roles = beam_roles(part, &clefs, meter, middle);
        let slurs = slur_sides(part, &roles, &clefs, middle);
        let mut events: BTreeMap<u32, PlacedEvent> = BTreeMap::new();
        let mut position = meter.start();
        for (index, event) in part.iter().enumerate() {
            let tied_in = if index == 0 {
                Vec::new()
            } else {
                part[index - 1].held_into(event)
            };
            let placed = PlacedEvent {
                event: event.clone(),
                clef: clefs[index],
                tied_in,
                slur: slurs[index],
                beam: roles[index],
            };
            events.insert(position, placed);
            position += event.length().ticks();
        }
        Placed {
            events,
            end: position,
        }
    }
}

/// For each event the clef that it is drawn in
fn clefs(part: &[Event], first: Clef) -> Vec<Clef> {
    let mut clefs: Vec<Clef> = Vec::new();
    let mut clef = first;
    for event in part {
        clef = event.clef().unwrap_or(clef);
        clefs.push(clef);
    }
    clefs
}

/// For each event its place in a beamed group, or None when it is in none
fn beam_roles(part: &[Event], clefs: &[Clef], meter: &Meter, middle: i32) -> Vec<Option<BeamRole>> {
    let mut positions: Vec<u32> = Vec::new();
    let mut position = meter.start();
    for event in part {
        positions.push(position);
        position += event.length().ticks();
    }
    let mut roles: Vec<Option<BeamRole>> = Vec::new();
    for group in beam_groups(part, meter) {
        // The events before the group are in none
        roles.resize(group.start, None);
        let notes = group.start..group.end;
        let stem_up = has_stems_up(&part[notes.clone()], &clefs[notes], middle);
        for index in group.start..group.end {
            let first = index == group.start;
            let last = index == group.end - 1;
            roles.push(Some(BeamRole {
                stem_up,
                first,
                last,
                points_back: last || (!first && points_back(part, &positions, index, meter)),
            }));
        }
    }
    roles.resize(part.len(), None);
    roles
}

/// Whether the short beams of a note inside a group are before its stem: they point to the neighbor
/// that has more beams, and when both have as many, to the one that the note belongs with
fn points_back(part: &[Event], positions: &[u32], index: usize, meter: &Meter) -> bool {
    let before = part[index - 1].length().duration.beams();
    let after = part[index + 1].length().duration.beams();
    if before != after {
        return before > after;
    }
    belongs_with_before(positions[index], part[index].length().ticks(), meter)
}

/// Whether a note does not start on a stronger part of the beat than it ends on, so that it belongs
/// with what is before it: the second sixteenth of an eighth does, and the first one does not
fn belongs_with_before(position: u32, ticks: u32, meter: &Meter) -> bool {
    let start = position - meter.bar_at(position).start;
    strength(start + ticks) >= strength(start)
}

/// How strong a place is that comes so many ticks after the start of its bar: the length of the
/// longest part of a quarter whose notes, one after another, would start there too
fn strength(ticks: u32) -> u32 {
    for part in [192, 96, 64, 48, 32, 24, 16, 12, 8, 6, 4, 3, 2] {
        if ticks.is_multiple_of(part) {
            return part;
        }
    }
    1
}

/// For each event the side of the slur that starts there, or None when none does: below when
/// all of its notes have their stems up, and above otherwise
fn slur_sides(
    part: &[Event],
    roles: &[Option<BeamRole>],
    clefs: &[Clef],
    middle: i32,
) -> Vec<Option<Side>> {
    let mut sides: Vec<Option<Side>> = vec![None; part.len()];
    let mut start: Option<usize> = None;
    let mut side = Side::Below;
    for (index, event) in part.iter().enumerate() {
        let stem_up = match roles[index] {
            Some(role) => role.stem_up,
            None => has_stems_up(slice::from_ref(event), &clefs[index..], middle),
        };
        let own_side = if event.is_rest() || stem_up {
            Side::Below
        } else {
            Side::Above
        };
        if own_side == Side::Above {
            side = Side::Above;
        }
        if let Some(start) = start {
            sides[start] = Some(side);
        }
        if event.ends_slur() {
            start = None;
        }
        if event.starts_slur() {
            start = Some(index);
            side = own_side;
            sides[index] = Some(side);
        }
    }
    sides
}

/// Whether the stems of a beamed group, or of one note or chord, go up:
/// the note farthest from the middle line decides, so that the stems stay on the staff;
/// `clefs` has the clef of each event
pub(super) fn has_stems_up(events: &[Event], clefs: &[Clef], middle: i32) -> bool {
    let mut lowest = i32::MAX;
    let mut highest = i32::MIN;
    for (event, &clef) in events.iter().zip(clefs) {
        for &pitch in event.pitches() {
            let step = staff_position(clef, pitch) - middle;
            lowest = lowest.min(step);
            highest = highest.max(step);
        }
    }
    // Equally far above and below: stems down, as for a note on the middle line
    -lowest > highest
}
