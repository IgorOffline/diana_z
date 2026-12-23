//! Which notes need an accidental, against the key and the bar so far

use std::collections::HashMap;

use diana_music::{Event, Key};

use super::placed::PlacedEvent;
use crate::smufl::{NATURAL, SHARP};

/// The accidental a note needs, if any: one is written when the note differs from what the key,
/// or an earlier accidental on the same line or space in this bar, already gives it
///
/// A note tied from the bar before keeps its pitch without one
pub(super) fn accidental(
    placed: &PlacedEvent,
    key: Key,
    written: &mut HashMap<(u8, i32), i32>,
) -> Option<char> {
    let pitch = match placed.event {
        Event::Note(pitch, _) | Event::TiedNote(pitch, _) if !placed.tied_from_before => pitch,
        _ => return None,
    };
    let place = (pitch.letter as u8, pitch.octave);
    let wanted = pitch.sharp as i32;
    let current = written
        .get(&place)
        .copied()
        .unwrap_or(key.alteration(pitch.letter));
    if wanted == current {
        return None;
    }
    written.insert(place, wanted);
    Some(if wanted == 1 { SHARP } else { NATURAL })
}
