//! Each part's events by the 64th note they start on, with their ties and beam groups

use std::collections::BTreeMap;

use diana_music::{Event, Length, Time, beam_groups};

use super::beam::BeamRole;
use super::lines::staff_position;

/// A part's events by the 64th note they start on
pub(super) struct Placed {
    pub(super) events: BTreeMap<u32, PlacedEvent>,
    pub(super) end: u32,
}

pub(super) struct PlacedEvent {
    pub(super) event: Event,
    /// The note before this one is tied to it: no accidental again, and the tie ends here
    pub(super) tied_from_before: bool,
    pub(super) beam: Option<BeamRole>,
}

impl Placed {
    /// The part's events by start, with the beam groups diana_music finds and the way each
    /// group's stems go; `middle` is the staff position of the middle line
    pub(super) fn new(part: &[Event], time: Time, middle: i32) -> Self {
        let mut placed = Vec::with_capacity(part.len());
        let mut position = 0;
        let mut tied_from_before = false;
        for &event in part {
            placed.push((
                position,
                PlacedEvent {
                    event,
                    tied_from_before,
                    beam: None,
                },
            ));
            tied_from_before = matches!(event, Event::TiedNote(..));
            position += length_of(event).sixty_fourths();
        }

        for group in beam_groups(part, time) {
            let steps: Vec<i32> = placed[group.clone()]
                .iter()
                .filter_map(|(_, placed)| match placed.event {
                    Event::Note(pitch, _) | Event::TiedNote(pitch, _) => {
                        Some(staff_position(pitch) - middle)
                    }
                    Event::Rest(_) => None,
                })
                .collect();
            let (lowest, highest) = (steps.iter().min(), steps.iter().max());
            // Equally far above and below: stems down, as for a note on the middle line
            let stem_up = matches!((lowest, highest), (Some(low), Some(high)) if -low > *high);
            let last = group.end - 1;
            for index in group {
                placed[index].1.beam = Some(BeamRole {
                    stem_up,
                    last: index == last,
                });
            }
        }

        Self {
            events: placed.into_iter().collect(),
            end: position,
        }
    }
}

pub(super) fn length_of(event: Event) -> Length {
    match event {
        Event::Note(_, length) | Event::TiedNote(_, length) | Event::Rest(length) => length,
    }
}
