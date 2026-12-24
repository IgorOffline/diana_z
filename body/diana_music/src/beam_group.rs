use std::ops::Range;

use crate::{Duration, Event, Length, Time};

/// Which events are beamed together: runs of two or more eighth or sixteenth notes in the same
/// beat, by their indices in `events`
///
/// A rest, the end of a beat or a barline ends a run,
/// and a note that runs out of its beat is not beamed;
/// the events are expected to be cut at barlines already, as split_by_bar leaves them
pub fn beam_groups(events: &[Event], time: Time) -> Vec<Range<usize>> {
    let mut placed = Vec::with_capacity(events.len());
    let mut position = 0;
    for &event in events {
        placed.push((position, event));
        position += length_of(event).sixty_fourths();
    }

    let beat = BeatWindows::new(time);
    let mut groups = Vec::new();
    let mut start = 0;
    while start < placed.len() {
        let Some(window) = beat.beamable(placed[start].0, placed[start].1) else {
            start += 1;
            continue;
        };
        let end = if beat.fills_half_bar(&placed[start..]) {
            start + EIGHTHS_IN_HALF_BAR
        } else {
            (start + 1..placed.len())
                .find(|&index| beat.beamable(placed[index].0, placed[index].1) != Some(window))
                .unwrap_or(placed.len())
        };
        if end - start >= 2 {
            groups.push(start..end);
        }
        start = end;
    }
    groups
}

fn length_of(event: Event) -> Length {
    match event {
        Event::Note(_, length) | Event::TiedNote(_, length) | Event::Rest(length) => length,
    }
}

/// The stretches of a bar that beams may span: a beat,
/// or a dotted quarter in 6/8, 9/8 and 12/8, or a quarter in other eighth meters
///
/// In 4/4 four plain eighths that fill half the bar share one beam, and in 2/4 a whole bar
struct BeatWindows {
    bar: u32,
    window: u32,
    /// How long the half bar is, in meters where four eighths may fill it under one beam
    half_bar: Option<u32>,
}

const EIGHTHS_IN_HALF_BAR: usize = 4;

impl BeatWindows {
    fn new(time: Time) -> Self {
        let window = match time.beat {
            Duration::Eighth if time.beats % 3 == 0 => 24,
            Duration::Eighth | Duration::Sixteenth => 16,
            beat => beat.sixteenths() * 4,
        };
        let bar = time.bar_sixty_fourths().max(1);
        let half_bar = (time.beat == Duration::Quarter && matches!(time.beats, 2 | 4))
            .then_some(Length::new(Duration::Half, 0).sixty_fourths());
        Self {
            bar,
            window,
            half_bar,
        }
    }

    /// Whether `placed` begins with four undotted eighth notes that start a half bar,
    /// which then make one group
    fn fills_half_bar(&self, placed: &[(u32, Event)]) -> bool {
        let (Some(half_bar), Some((start, _))) = (self.half_bar, placed.first()) else {
            return false;
        };
        let plain_eighth = Length::new(Duration::Eighth, 0);
        (start % self.bar).is_multiple_of(half_bar)
            && placed.len() >= EIGHTHS_IN_HALF_BAR
            && placed[..EIGHTHS_IN_HALF_BAR].iter().all(|(_, event)| {
                matches!(
                    event,
                    Event::Note(_, length) | Event::TiedNote(_, length) if *length == plain_eighth
                )
            })
    }

    /// Which window an eighth or sixteenth note starting at `start` lies in, as (bar, window);
    /// None for anything else, or for one that runs out of its window
    fn beamable(&self, start: u32, event: Event) -> Option<(u32, u32)> {
        let length = match event {
            Event::Note(_, length) | Event::TiedNote(_, length)
                if matches!(length.duration, Duration::Eighth | Duration::Sixteenth) =>
            {
                length
            }
            _ => return None,
        };
        let window = |at: u32| (at / self.bar, at % self.bar / self.window);
        let last = start + length.sixty_fourths() - 1;
        (window(start) == window(last)).then(|| window(start))
    }
}
