use crate::written_out::written_out;
use crate::{Ending, Event};

/// A repeat that is not over yet
struct Repeat {
    /// Where it starts among the events that are played
    start: usize,
    /// What is played before each of its endings, as places in the written events
    body: Vec<usize>,
    /// The ending that it is in now, and where that starts
    ending: Option<Ending>,
    ending_start: usize,
    /// The endings before it, each with what is played in it
    endings: Vec<(Ending, Vec<usize>)>,
}

impl Repeat {
    fn new(start: usize) -> Repeat {
        Repeat {
            start,
            body: Vec::new(),
            ending: None,
            ending_start: 0,
            endings: Vec::new(),
        }
    }

    /// Whether every pass has had its ending
    fn has_all_endings(&self) -> bool {
        let mut count = 0;
        let mut passes = 0;
        for (ending, _) in &self.endings {
            count += ending.count();
            passes = ending.passes();
        }
        count >= passes
    }

    /// What is played before each ending and in it, pass by pass
    fn all_passes(&self) -> Vec<usize> {
        let mut all: Vec<usize> = Vec::new();
        let mut passes = 0;
        for (ending, _) in &self.endings {
            passes = ending.passes();
        }
        for pass in 1..=passes {
            for (ending, once) in &self.endings {
                if ending.plays(pass) {
                    all.extend_from_slice(&self.body);
                    all.extend_from_slice(once);
                }
            }
        }
        all
    }
}

/// The events in the order they are played: everything between two repeat signs as often as the
/// second one says, in each pass the ending that is for it, and without any signs, also those of
/// [`Event::again_sign`]
pub(crate) fn unfolded(events: &[Event]) -> Vec<Event> {
    let mut played: Vec<Event> = Vec::new();
    for index in played_order(events) {
        played.push(events[index].without_repeat());
    }
    written_out(&played)
}

/// The same as the place of each of them in `events`, so one that is repeated is there more often;
/// the music ends where it gets to a Fine the last time
pub(crate) fn played_order(events: &[Event]) -> Vec<usize> {
    let mut played = played_through(events);
    let mut end = played.len();
    for (place, &index) in played.iter().enumerate() {
        if events[index].is_fine() {
            end = place + 1;
        }
    }
    played.truncate(end);
    played
}

/// The same, as far as the written music goes
fn played_through(events: &[Event]) -> Vec<usize> {
    let mut played: Vec<usize> = Vec::new();
    // The innermost one is the last
    let mut repeats: Vec<Repeat> = Vec::new();
    let mut last_end = 0;
    for (index, event) in events.iter().enumerate() {
        if let Some(ending) = event.ending() {
            let mut repeat = repeats.pop().unwrap_or(Repeat::new(last_end));
            if ending.is_first() {
                repeat.body = played[repeat.start..].to_vec();
            }
            repeat.ending = Some(ending.clone());
            repeat.ending_start = played.len();
            repeats.push(repeat);
        }
        for _ in 0..event.repeat_starts() {
            repeats.push(Repeat::new(played.len()));
        }
        played.push(index);

        // What ends here ends from the inside out
        let mut passes = event.repeat_passes().iter();
        let mut ending_ends = event.ending_ends();
        while ending_ends > 0 || passes.len() > 0 {
            let mut repeat = repeats.pop().unwrap_or(Repeat::new(last_end));
            if ending_ends > 0
                && let Some(ending) = repeat.ending.take()
            {
                ending_ends -= 1;
                let once = played[repeat.ending_start..].to_vec();
                repeat.endings.push((ending, once));
                if !repeat.has_all_endings() {
                    repeats.push(repeat);
                    break;
                }
                // Until here each ending is there once, as it is written
                played.truncate(repeat.start);
                played.extend(repeat.all_passes());
            } else if repeat.ending.is_none()
                && let Some(&passes) = passes.next()
            {
                let once = played[repeat.start..].to_vec();
                for _ in 1..passes {
                    played.extend_from_slice(&once);
                }
            } else {
                repeats.push(repeat);
                break;
            }
            last_end = played.len();
        }
    }
    played
}
