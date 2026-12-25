use crate::{Duration, Event, Length, Meter};

const LONGEST_FIRST: [Duration; 7] = [
    Duration::Whole,
    Duration::Half,
    Duration::Quarter,
    Duration::Eighth,
    Duration::Sixteenth,
    Duration::ThirtySecond,
    Duration::SixtyFourth,
];
const MOST_DOTS_FIRST: [u8; 3] = [2, 1, 0];

/// The events cut where written music shows the bar: at every barline, and at the middle of
/// a bar with an even number of beats (4/4, 2/4, 6/8) unless the note or rest starts the bar
/// or the pickup
///
/// A cut note or chord becomes tied ones and a cut rest becomes rests,
/// each piece in as few written lengths as possible;
/// a piece that no written length can fill exactly, such as 1/256, keeps its event whole,
/// and so does everything in a triplet, which Luna keeps inside one bar
pub fn split_by_bar(events: &[Event], meter: &Meter) -> Vec<Event> {
    let mut split: Vec<Event> = Vec::new();
    let mut position = meter.start();
    for event in events {
        let total = event.length().ticks();
        if event.length().triplet.is_some() {
            split.push(event.clone());
            position += total;
            continue;
        }
        match pieces(position, total, meter) {
            Some(lengths) => split.extend(event.pieces(&lengths)),
            None => split.push(event.clone()),
        }
        position += total;
    }
    split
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
        // 3/4 or 7/4 have no single middle, so they are only cut at barlines
        let has_middle = bar.time.beats.is_multiple_of(2);
        let middle = bar.start + bar.time.bar_ticks() / 2;
        let starts_bar = at == bar.start || at == meter.start();
        let to_cut = if has_middle && !starts_bar && at < middle {
            middle - at
        } else {
            bar.end - at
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

/// Adds `ticks` as the fewest lengths a note or rest can be written with, longest first;
/// false when that cannot be done exactly
fn add_written(lengths: &mut Vec<Length>, ticks: u32) -> bool {
    let mut left = ticks;
    for duration in LONGEST_FIRST {
        for dots in MOST_DOTS_FIRST {
            let length = Length::new(duration, dots);
            while length.ticks() <= left {
                lengths.push(length);
                left -= length.ticks();
            }
        }
    }
    left == 0
}
