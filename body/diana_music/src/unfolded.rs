use crate::{Ending, Event};

/// The events in the order they are played: everything between two repeat signs as often as the
/// second one says, each ending after the passes it is for, and without any signs
///
/// A repeat without a sign where it starts goes back to where the one before it ended, or to the
/// start of the music
pub(crate) fn unfolded(events: &[Event]) -> Vec<Event> {
    let mut played: Vec<Event> = Vec::new();
    let mut repeat_start = 0;
    // What is played before each ending
    let mut body: Vec<Event> = Vec::new();
    let mut ending_start = 0;
    let mut ending: Option<Ending> = None;
    for event in events {
        if event.starts_repeat() {
            repeat_start = played.len();
        }
        if let Some(new) = event.ending() {
            if new.first == 1 {
                // The first pass is there already
                body = played[repeat_start..].to_vec();
            } else {
                played.extend_from_slice(&body);
            }
            ending = Some(new);
            ending_start = played.len();
        }
        played.push(event.without_repeat());
        if let Some(done) = ending
            && event.ends_ending()
        {
            let once = played[ending_start..].to_vec();
            for _ in done.first..done.last {
                played.extend_from_slice(&body);
                played.extend_from_slice(&once);
            }
            ending = None;
            repeat_start = played.len();
        }
        if let Some(passes) = event.repeat_passes() {
            let once = played[repeat_start..].to_vec();
            for _ in 1..passes {
                played.extend_from_slice(&once);
            }
            repeat_start = played.len();
        }
    }
    played
}
