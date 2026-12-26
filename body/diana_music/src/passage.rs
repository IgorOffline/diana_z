use crate::Event;
use crate::unfolded::played_order;

/// Music that is played from its start to its end just as it is written, without going back or
/// skipping anything
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Passage {
    /// Where it is written, in ticks after the start of the written music
    pub start: u32,
    pub ticks: u32,
}

/// The passages of one part, in the order they are played
pub(crate) fn passages(events: &[Event]) -> Vec<Passage> {
    let mut starts: Vec<u32> = Vec::new();
    let mut end = 0;
    for event in events {
        starts.push(end);
        end += event.ticks();
    }
    let mut passages: Vec<Passage> = Vec::new();
    for index in played_order(events) {
        let start = starts[index];
        let ticks = events[index].ticks();
        if let Some(last) = passages.last_mut()
            && last.start + last.ticks == start
        {
            last.ticks += ticks;
        } else {
            passages.push(Passage { start, ticks });
        }
    }
    passages
}
