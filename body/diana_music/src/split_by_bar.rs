use crate::{Duration, Event, Length, Time};

/// Every length a note or rest can be written with, longest first:
/// whole to sixteenth, with up to two dots
const WRITABLE: [Length; 15] = {
    let durations = [
        Duration::Whole,
        Duration::Half,
        Duration::Quarter,
        Duration::Eighth,
        Duration::Sixteenth,
    ];
    let mut lengths = [Length::new(Duration::Whole, 0); 15];
    let mut index = 0;
    while index < 15 {
        // Per duration: two dots, one dot, none, which is longest first within a duration
        lengths[index] = Length::new(durations[index / 3], 2 - (index % 3) as u8);
        index += 1;
    }
    lengths
};

/// The events cut where written music shows the bar: at every barline, and at the middle of
/// a bar with an even number of beats (4/4, 2/4, 6/8) unless the note or rest starts the bar
///
/// A cut note becomes tied notes and a cut rest becomes rests,
/// each piece in as few written lengths as possible;
/// a piece that no written length can fill exactly, such as 1/64, keeps its event whole
pub fn split_by_bar(events: &[Event], time: Time) -> Vec<Event> {
    let bar = time.bar_sixty_fourths();
    // 3/4 or 7/4 have no single middle, so they are only cut at barlines
    let middle = (time.beats % 2 == 0).then_some(bar / 2);
    let mut split = Vec::with_capacity(events.len());
    let mut position = 0;
    for &event in events {
        let length = length_of(event);
        match pieces(position, length.sixty_fourths(), bar, middle) {
            Some(pieces) if pieces.len() > 1 => {
                let last = pieces.len() - 1;
                for (index, piece) in pieces.into_iter().enumerate() {
                    split.push(with_length(event, piece, index < last));
                }
            }
            _ => split.push(event),
        }
        position += length.sixty_fourths();
    }
    split
}

/// The written lengths for something starting at `position` and lasting `total`,
/// cut at every barline and, when there is one, at the middle of a bar it does not start;
/// None when a piece cannot be written exactly
fn pieces(position: u32, total: u32, bar: u32, middle: Option<u32>) -> Option<Vec<Length>> {
    if bar == 0 {
        return None;
    }
    let mut lengths = Vec::new();
    let (mut at, mut left) = (position, total);
    while left > 0 {
        let into_bar = at % bar;
        let to_cut = match middle {
            Some(middle) if 0 < into_bar && into_bar < middle => middle - into_bar,
            _ => bar - into_bar,
        };
        let piece = left.min(to_cut);
        lengths.extend(fill(piece)?);
        at += piece;
        left -= piece;
    }
    Some(lengths)
}

/// `sixty_fourths` written as the fewest lengths, longest first, or None when it cannot be
fn fill(mut sixty_fourths: u32) -> Option<Vec<Length>> {
    let mut lengths = Vec::new();
    for length in WRITABLE {
        while length.sixty_fourths() <= sixty_fourths {
            lengths.push(length);
            sixty_fourths -= length.sixty_fourths();
        }
    }
    (sixty_fourths == 0).then_some(lengths)
}

fn length_of(event: Event) -> Length {
    match event {
        Event::Note(_, length) | Event::TiedNote(_, length) | Event::Rest(length) => length,
    }
}

/// The event with `length`: a note piece that is not the last is tied on to the next one
fn with_length(event: Event, length: Length, tied_on: bool) -> Event {
    match event {
        Event::Note(pitch, _) | Event::TiedNote(pitch, _)
            if tied_on || matches!(event, Event::TiedNote(..)) =>
        {
            Event::TiedNote(pitch, length)
        }
        Event::Note(pitch, _) | Event::TiedNote(pitch, _) => Event::Note(pitch, length),
        Event::Rest(_) => Event::Rest(length),
    }
}
