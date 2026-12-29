use crate::{Duration, Event, Length, Meter};

const LONGEST_FIRST: [Duration; 11] = [
    Duration::Longa,
    Duration::DoubleWhole,
    Duration::Whole,
    Duration::Half,
    Duration::Quarter,
    Duration::Eighth,
    Duration::Sixteenth,
    Duration::ThirtySecond,
    Duration::SixtyFourth,
    Duration::HundredTwentyEighth,
    Duration::TwoHundredFiftySixth,
];
const MOST_DOTS_FIRST: [u8; 3] = [2, 1, 0];

/// The events cut where written music shows the bar: at every barline, and at the middle of
/// a bar with an even number of beats (4/4, 2/4, 6/8) unless the note or rest starts the bar
/// or the pickup
pub fn split_by_bar(events: &[Event], meter: &Meter) -> Vec<Event> {
    split_from(events, meter.start(), meter)
}

fn split_from(events: &[Event], start: u32, meter: &Meter) -> Vec<Event> {
    let mut split: Vec<Event> = Vec::new();
    let mut position = start;
    for event in events {
        let mut event = event.clone();
        let mut others: Vec<Vec<Event>> = Vec::new();
        for voice in event.other_voices() {
            others.push(split_from(voice, position, meter));
        }
        event = event.with_other_voices(others);
        let total = event.ticks();
        if event.length().tuplet.is_some()
            || event.length().is_multiplied()
            || event.fills_bar()
            || event.again_sign().is_some()
            || event.tremolo_place().is_some()
        {
            split.push(event);
            position += total;
            continue;
        }
        match pieces(position, total, meter) {
            Some(lengths) if can_cut(&event, &lengths) => split.extend(event.pieces(&lengths)),
            _ => split.push(event),
        }
        position += total;
    }
    split
}

/// Whether each piece is still longer than a stroke of the event's tremolo, if it has one
fn can_cut(event: &Event, lengths: &[Length]) -> bool {
    let Some(each) = event.tremolo() else {
        return true;
    };
    for length in lengths {
        if length.duration.beams() >= each.beams() {
            return false;
        }
    }
    true
}

/// The written lengths for something starting at `position` and lasting `total`,
/// cut at every barline and, when there is one, at the middle of a bar it does not start
/// (the pickup counts as a bar);
/// None when a piece cannot be written exactly
fn pieces(position: u32, total: u32, meter: &Meter) -> Option<Vec<Length>> {
    let mut lengths: Vec<Length> = Vec::new();
    let mut at = position;
    let mut left = total;
    while left > 0 {
        let bar = meter.bar_at(at);
        let mut end = bar.end;
        if let Some(middle) = meter.middle_of_bar_after(at)
            && !meter.starts_bar(at)
        {
            end = end.min(middle);
        }
        let to_cut = end - at;
        let piece = left.min(to_cut);
        if !add_written(&mut lengths, piece) {
            return None;
        }
        at += piece;
        left -= piece;
    }
    Some(lengths)
}

/// Adds `ticks` as the fewest lengths a note or rest can be written with, longest first;
/// false when that cannot be done exactly
fn add_written(lengths: &mut Vec<Length>, ticks: u32) -> bool {
    let mut left = ticks;
    for duration in LONGEST_FIRST {
        for dots in MOST_DOTS_FIRST {
            // A 256th has no dots, and a 128th only one, as their halves are no whole ticks
            if !duration.ticks().is_multiple_of(1 << dots) {
                continue;
            }
            let length = Length::new(duration, dots);
            while length.ticks() <= left {
                lengths.push(length);
                left -= length.ticks();
            }
        }
    }
    left == 0
}
