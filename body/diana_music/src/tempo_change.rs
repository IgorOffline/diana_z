use crate::{Event, Tempo};

/// The music has this tempo from here on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TempoChange {
    /// In ticks after the start of the music
    pub at: u32,
    pub tempo: Tempo,
}

/// Every tempo that starts in one part, in order
pub(crate) fn tempo_changes(events: &[Event]) -> Vec<TempoChange> {
    let mut changes: Vec<TempoChange> = Vec::new();
    let mut at = 0;
    for event in events {
        if let Some(tempo) = event.tempo() {
            changes.push(TempoChange { at, tempo });
        }
        at += event.length().ticks();
    }
    changes
}
