use crate::{Event, Pitch};

/// How a transposing instrument, such as a clarinet in B flat, sounds: not as its notes are
/// written
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TranspositionChange {
    /// In ticks after the start of the music
    pub at: u32,
    /// What a written middle C sounds like from here on
    pub middle_c: Pitch,
}

/// Every transposition that starts in any voice of these events, the first of which starts at this
/// tick, in no order
pub(crate) fn transposition_changes(events: &[Event], mut at: u32) -> Vec<TranspositionChange> {
    let mut changes: Vec<TranspositionChange> = Vec::new();
    for event in events {
        for voice in event.other_voices() {
            changes.extend(transposition_changes(voice, at));
        }
        if let Some(middle_c) = event.transposition() {
            changes.push(TranspositionChange { at, middle_c });
        }
        at += event.ticks();
    }
    changes
}
