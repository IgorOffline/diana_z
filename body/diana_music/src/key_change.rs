use crate::{Event, Key};

/// The music is in this key from here on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct KeyChange {
    /// In ticks after the start of the music
    pub at: u32,
    pub key: Key,
}

/// Every key that starts in any voice of these events, the first of which starts at this tick, in
/// no order
pub(crate) fn key_changes(events: &[Event], mut at: u32) -> Vec<KeyChange> {
    let mut changes: Vec<KeyChange> = Vec::new();
    for event in events {
        for voice in event.other_voices() {
            changes.extend(key_changes(voice, at));
        }
        if let Some(key) = event.key() {
            changes.push(KeyChange { at, key });
        }
        at += event.ticks();
    }
    changes
}
