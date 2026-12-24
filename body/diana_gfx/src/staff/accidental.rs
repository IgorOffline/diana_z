//! Which notes need an accidental, against the key and the bar so far

use std::collections::HashMap;

use diana_music::{Key, Pitch};

use super::placed::PlacedEvent;
use crate::smufl::{NATURAL, SHARP};

/// The accidentals written so far in one bar of one staff: a barline cancels them
pub(super) struct BarAccidentals {
    key: Key,
    /// By the line or space of the staff, as a diatonic index: 1 for a sharp, 0 for a natural
    written: HashMap<i32, i32>,
}

impl BarAccidentals {
    pub(super) fn new(key: Key) -> BarAccidentals {
        BarAccidentals {
            key,
            written: HashMap::new(),
        }
    }

    /// The accidental a note needs, if any: one is written when the note differs from what the
    /// key, or an earlier accidental on the same line or space in this bar, already gives it
    ///
    /// A note tied from the bar before keeps its pitch without one
    pub(super) fn next(&mut self, placed: PlacedEvent) -> Option<char> {
        let pitch = placed.event.pitch()?;
        if placed.tied_from_before {
            return None;
        }
        let wanted = if pitch.sharp { 1 } else { 0 };
        if wanted == self.current(pitch) {
            return None;
        }
        self.written.insert(pitch.diatonic_index(), wanted);
        if pitch.sharp {
            Some(SHARP)
        } else {
            Some(NATURAL)
        }
    }

    fn current(&self, pitch: Pitch) -> i32 {
        match self.written.get(&pitch.diatonic_index()) {
            Some(&written) => written,
            None => self.key.alteration(pitch.letter),
        }
    }
}
