use crate::{Event, Tempo};

/// The music has this tempo from here on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TempoChange {
    /// In ticks after the start of the music
    pub at: u32,
    pub tempo: Tempo,
}

/// Every tempo that starts in any voice of one part, in no order
pub(crate) fn tempo_changes(events: &[Event]) -> Vec<TempoChange> {
    changes_from(events, 0)
}

/// The same for events that start `at` this tick
fn changes_from(events: &[Event], mut at: u32) -> Vec<TempoChange> {
    let mut changes: Vec<TempoChange> = Vec::new();
    for event in events {
        for voice in event.other_voices() {
            changes.extend(changes_from(voice, at));
        }
        if let Some(tempo) = event.tempo() {
            changes.push(TempoChange { at, tempo });
        }
        at += event.ticks();
    }
    changes
}
