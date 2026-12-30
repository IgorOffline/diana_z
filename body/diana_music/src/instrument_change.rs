use crate::{Event, Instrument};

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct InstrumentChange {
    /// In ticks after the start of the music
    pub at: u32,
    pub instrument: Instrument,
}

/// Every instrument that starts in any voice of these events, the first of which starts at this
/// tick, in no order
pub(crate) fn instrument_changes(events: &[Event], mut at: u32) -> Vec<InstrumentChange> {
    let mut changes: Vec<InstrumentChange> = Vec::new();
    for event in events {
        for voice in event.other_voices() {
            changes.extend(instrument_changes(voice, at));
        }
        if let Some(instrument) = event.instrument() {
            changes.push(InstrumentChange { at, instrument });
        }
        at += event.ticks();
    }
    changes
}
