use crate::{Duration, Event, Length, Time};

const LONGEST_FIRST: [Duration; 5] = [
    Duration::Whole,
    Duration::Half,
    Duration::Quarter,
    Duration::Eighth,
    Duration::Sixteenth,
];
const MOST_DOTS_FIRST: [u8; 3] = [2, 1, 0];

/// The events cut where written music shows the bar: at every barline, and at the middle of
/// a bar with an even number of beats (4/4, 2/4, 6/8) unless the note or rest starts the bar
///
/// A cut note becomes tied notes and a cut rest becomes rests,
/// each piece in as few written lengths as possible;
/// a piece that no written length can fill exactly, such as 1/64, keeps its event whole
pub fn split_by_bar(events: &[Event], time: Time) -> Vec<Event> {
    let mut split: Vec<Event> = Vec::new();
    let mut position: u32 = 0;
    for &event in events {
        let total = event.length().sixty_fourths();
        match pieces(position, total, time) {
            Some(pieces) => add_pieces(&mut split, event, &pieces),
            None => split.push(event),
        }
        position += total;
    }
    split
}

/// Adds the event as one piece after another
fn add_pieces(split: &mut Vec<Event>, event: Event, pieces: &[Length]) {
    if pieces.len() < 2 {
        split.push(event);
        return;
    }
    for (index, &piece) in pieces.iter().enumerate() {
        let is_last = index == pieces.len() - 1;
        split.push(match event.pitch() {
            None => Event::Rest(piece),
            // Each piece is tied on to the next one, and the last as the note itself was
            Some(pitch) if !is_last || event.is_tied() => Event::TiedNote(pitch, piece),
            Some(pitch) => Event::Note(pitch, piece),
        });
    }
}

/// The written lengths for something starting at `position` and lasting `total`,
/// cut at every barline and, when there is one, at the middle of a bar it does not start;
/// None when a piece cannot be written exactly
fn pieces(position: u32, total: u32, time: Time) -> Option<Vec<Length>> {
    let bar = time.bar_sixty_fourths();
    if bar == 0 {
        return None;
    }
    // 3/4 or 7/4 have no single middle, so they are only cut at barlines
    let has_middle = time.beats.is_multiple_of(2);
    let middle = bar / 2;
    let mut lengths: Vec<Length> = Vec::new();
    let mut at = position;
    let mut left = total;
    while left > 0 {
        let into_bar = at % bar;
        let to_cut = if has_middle && 0 < into_bar && into_bar < middle {
            middle - into_bar
        } else {
            bar - into_bar
        };
        let piece = left.min(to_cut);
        if !add_written(&mut lengths, piece) {
            return None;
        }
        at += piece;
        left -= piece;
    }
    Some(lengths)
}

/// Adds `sixty_fourths` as the fewest lengths a note or rest can be written with, longest first;
/// false when that cannot be done exactly
fn add_written(lengths: &mut Vec<Length>, sixty_fourths: u32) -> bool {
    let mut left = sixty_fourths;
    for duration in LONGEST_FIRST {
        for dots in MOST_DOTS_FIRST {
            let length = Length::new(duration, dots);
            while length.sixty_fourths() <= left {
                lengths.push(length);
                left -= length.sixty_fourths();
            }
        }
    }
    left == 0
}
