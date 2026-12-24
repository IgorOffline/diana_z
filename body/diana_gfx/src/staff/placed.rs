//! Each part's events by the 64th note they start on, with their ties and beam groups

use std::collections::BTreeMap;

use diana_music::{BeamGroup, Event, Time, beam_groups};

use super::beam::BeamRole;
use super::line::staff_position;

/// A part's events by the 64th note they start on
pub(super) struct Placed {
    pub(super) events: BTreeMap<u32, PlacedEvent>,
    /// Where the last event ends
    pub(super) end: u32,
}

/// One event of a part, with what drawing it needs to know about its neighbors
#[derive(Clone, Copy)]
pub(super) struct PlacedEvent {
    pub(super) event: Event,
    /// The note before this one is tied to it: no accidental again, and the tie ends here
    pub(super) tied_from_before: bool,
    /// None when it is not beamed
    pub(super) beam: Option<BeamRole>,
}

impl Placed {
    /// The part's events by start, with the beam groups diana_music finds and the way each
    /// group's stems go; `middle` is the staff position of the middle line
    pub(super) fn new(part: &[Event], time: Time, middle: i32) -> Placed {
        let roles = beam_roles(part, time, middle);
        let mut events: BTreeMap<u32, PlacedEvent> = BTreeMap::new();
        let mut position: u32 = 0;
        let mut tied_from_before = false;
        for (index, &event) in part.iter().enumerate() {
            let placed = PlacedEvent {
                event,
                tied_from_before,
                beam: roles[index],
            };
            events.insert(position, placed);
            tied_from_before = event.is_tied();
            position += event.length().sixty_fourths();
        }
        Placed {
            events,
            end: position,
        }
    }
}

/// For each event its place in a beamed group, or None when it is in none
fn beam_roles(part: &[Event], time: Time, middle: i32) -> Vec<Option<BeamRole>> {
    let mut roles: Vec<Option<BeamRole>> = Vec::new();
    for group in beam_groups(part, time) {
        // The events before the group are in none
        roles.resize(group.start, None);
        let stem_up = has_stems_up(part, group, middle);
        for index in group.start..group.end {
            let last = index == group.end - 1;
            roles.push(Some(BeamRole { stem_up, last }));
        }
    }
    roles.resize(part.len(), None);
    roles
}

/// Whether the stems of a beamed group go up: the note farthest from the middle line decides
fn has_stems_up(part: &[Event], group: BeamGroup, middle: i32) -> bool {
    let mut lowest = i32::MAX;
    let mut highest = i32::MIN;
    for event in &part[group.start..group.end] {
        if let Some(pitch) = event.pitch() {
            let step = staff_position(pitch) - middle;
            lowest = lowest.min(step);
            highest = highest.max(step);
        }
    }
    // Equally far above and below: stems down, as for a note on the middle line
    -lowest > highest
}
