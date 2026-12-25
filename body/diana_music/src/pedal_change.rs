use std::collections::BTreeMap;

use crate::{Event, Pedal};

/// What the pedals of a piano do at one moment; one that goes up and down goes up first
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct PedalChange {
    /// In ticks after the start of the music
    pub at: u32,
    pub lifted: Vec<Pedal>,
    pub pressed: Vec<Pedal>,
}

/// Everything that the pedals do in the events of a staff, in order: those of all voices, as they
/// play one piano
pub fn pedal_changes(events: &[Event]) -> Vec<PedalChange> {
    let mut changes: BTreeMap<u32, PedalChange> = BTreeMap::new();
    let mut at = 0;
    for event in events {
        add_change(&mut changes, at, event);
        for voice in event.other_voices() {
            let mut voice_at = at;
            for each in voice {
                add_change(&mut changes, voice_at, each);
                voice_at += each.ticks();
            }
        }
        at += event.ticks();
    }
    Vec::from_iter(changes.into_values())
}

fn add_change(changes: &mut BTreeMap<u32, PedalChange>, at: u32, event: &Event) {
    for pedal in Pedal::ALL {
        if !event.lifts_pedal(pedal) && !event.presses_pedal(pedal) {
            continue;
        }
        let change = changes.entry(at).or_insert(PedalChange {
            at,
            lifted: Vec::new(),
            pressed: Vec::new(),
        });
        if event.lifts_pedal(pedal) && !change.lifted.contains(&pedal) {
            change.lifted.push(pedal);
        }
        if event.presses_pedal(pedal) && !change.pressed.contains(&pedal) {
            change.pressed.push(pedal);
        }
    }
}
