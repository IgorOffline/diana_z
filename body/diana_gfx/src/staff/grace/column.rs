//! Columns of grace notes: which go before others, and which would touch

use diana_music::{Event, HeadShape};

use crate::smufl;

use super::GraceColumn;

/// Puts the grace notes of all voices in columns: those that are as long before the note they
/// belong to share one, unless their heads would touch
pub(super) fn grace_columns(voices: &[&[Event]]) -> Vec<GraceColumn> {
    let mut columns: Vec<GraceColumn> = Vec::new();
    let mut next = vec![0; voices.len()];
    loop {
        let mut most = 0;
        for (voice, &next) in voices.iter().zip(&next) {
            most = most.max(ticks(&voice[next..]));
        }
        if most == 0 {
            return columns;
        }
        let mut here: Vec<GraceColumn> = Vec::new();
        for (index, voice) in voices.iter().enumerate() {
            if ticks(&voice[next[index]..]) < most {
                continue;
            }
            let note = &voice[next[index]];
            let mut place: Option<usize> = None;
            let mut before = here.len();
            for (column, others) in here.iter().enumerate() {
                let mut fits = true;
                for (other, &other_note) in others.notes.iter().enumerate() {
                    let Some(other_note) = other_note else {
                        continue;
                    };
                    let other_note = &voices[other][other_note];
                    if touch(other_note, other, note, index) {
                        fits = false;
                        if goes_before(note, index, other_note, other) {
                            before = before.min(column);
                        }
                    }
                }
                if fits && place.is_none() {
                    place = Some(column);
                }
            }
            let column = match place {
                Some(column) => column,
                None => {
                    here.insert(
                        before,
                        GraceColumn {
                            notes: vec![None; voices.len()],
                        },
                    );
                    before
                }
            };
            here[column].notes[index] = Some(next[index]);
            next[index] += 1;
        }
        columns.append(&mut here);
    }
}

pub(super) fn ticks(events: &[Event]) -> u32 {
    let mut total = 0;
    for event in events {
        total += event.ticks();
    }
    total
}

/// Whether a note or chord stands to the left of another one that it would touch: the fourth voice
/// does so to the second, but the third one is to the right of the first; where their stems go both
/// ways, the lower heads are on the side that the stem of the other is not on
pub(super) fn goes_before(event: &Event, voice: usize, other: &Event, other_voice: usize) -> bool {
    match (voice % 2 == 0, other_voice % 2 == 0) {
        (true, true) => false,
        (false, false) => true,
        (true, false) => lowest(event) >= highest(other),
        (false, true) => lowest(other) < highest(event),
    }
}

/// Whether two notes or chords in one column would touch, by their voices; where their stems go
/// both ways, the lowest head of the upper one and the highest of the lower one can be the same,
/// unless another head is only a step from it
pub(super) fn touch(
    first: &Event,
    first_voice: usize,
    second: &Event,
    second_voice: usize,
) -> bool {
    if first_voice % 2 == second_voice % 2 {
        return lowest(first) <= highest(second) + 1 && lowest(second) <= highest(first) + 1;
    }
    let (first, second) = if first_voice % 2 == 0 {
        (first, second)
    } else {
        (second, first)
    };
    let shared = lowest(first);
    let mut shares_head = shared == highest(second)
        && shape_at(first, shared) == shape_at(second, shared)
        && smufl::notehead(first.length().duration) == smufl::notehead(second.length().duration)
        && first.length().dots == second.length().dots;
    for pitch in first.pitches().iter().chain(second.pitches()) {
        let distance = (pitch.diatonic_index() - shared).abs();
        shares_head &= distance != 1;
    }
    shared <= highest(second) + 1 && !shares_head
}

/// The head of its note on this line or space, a diatonic index
pub(super) fn shape_at(event: &Event, diatonic: i32) -> Option<HeadShape> {
    for &pitch in event.pitches() {
        if pitch.diatonic_index() == diatonic {
            return Some(event.head_shape(pitch));
        }
    }
    None
}

/// The line or space of its lowest note, as a diatonic index
pub(super) fn lowest(event: &Event) -> i32 {
    let mut lowest = i32::MAX;
    for pitch in event.pitches() {
        lowest = lowest.min(pitch.diatonic_index());
    }
    lowest
}

pub(super) fn highest(event: &Event) -> i32 {
    let mut highest = i32::MIN;
    for pitch in event.pitches() {
        highest = highest.max(pitch.diatonic_index());
    }
    highest
}
