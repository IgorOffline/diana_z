use crate::{Duration, Event, Length, Time};

/// Notes that are beamed together, by their indices in the events
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamGroup {
    pub start: usize,
    /// One past the last note
    pub end: usize,
}

/// Which events are beamed together: two or more eighth or sixteenth notes in a row, in one beat
///
/// A rest, the end of a beat or a barline ends a run,
/// and a note that runs out of its beat is not beamed;
/// the events are expected to be cut at barlines already, as split_by_bar leaves them
pub fn beam_groups(events: &[Event], time: Time) -> Vec<BeamGroup> {
    let windows = BeatWindows::new(time);
    let mut groups: Vec<BeamGroup> = Vec::new();
    let mut position: u32 = 0;
    let mut start = 0;
    while start < events.len() {
        let end = windows.run_end(events, start, position);
        if end - start >= 2 {
            groups.push(BeamGroup { start, end });
        }
        while start < end {
            position += events[start].length().sixty_fourths();
            start += 1;
        }
    }
    groups
}

/// The stretches of a bar that beams may span: a beat,
/// or a dotted quarter in 6/8, 9/8 and 12/8, or a quarter in other eighth meters
///
/// In 4/4 four plain eighths that fill half the bar share one beam, and in 2/4 a whole bar
struct BeatWindows {
    /// The length of a bar, in 64th notes
    bar: u32,
    /// The length of a stretch that beams may span, in 64th notes
    window: u32,
    /// Whether four eighths may fill half a bar of 4/4, or a bar of 2/4, under one beam
    joins_eighths: bool,
}

const EIGHTHS_IN_HALF_BAR: usize = 4;
const PLAIN_EIGHTH: Length = Length::new(Duration::Eighth, 0);
const HALF_BAR: Length = Length::new(Duration::Half, 0);

impl BeatWindows {
    fn new(time: Time) -> BeatWindows {
        let window = match time.beat {
            Duration::Whole | Duration::Half | Duration::Quarter => time.beat.sixteenths() * 4,
            Duration::Eighth => {
                if time.beats.is_multiple_of(3) {
                    24
                } else {
                    16
                }
            }
            Duration::Sixteenth => 16,
        };
        BeatWindows {
            bar: time.bar_sixty_fourths().max(1),
            window,
            joins_eighths: time.beat == Duration::Quarter && (time.beats == 2 || time.beats == 4),
        }
    }

    /// Where the run that begins with the event at `start` ends, which is one past its last event;
    /// an event that cannot be beamed is a run of its own
    fn run_end(&self, events: &[Event], start: usize, position: u32) -> usize {
        let window = match self.window_start(events[start], position) {
            Some(window) => window,
            None => return start + 1,
        };
        if self.fills_half_bar(&events[start..], position) {
            return start + EIGHTHS_IN_HALF_BAR;
        }
        let mut end = start;
        let mut position = position;
        while end < events.len() && self.window_start(events[end], position) == Some(window) {
            position += events[end].length().sixty_fourths();
            end += 1;
        }
        end
    }

    /// Whether these events begin with four undotted eighth notes that start a half bar,
    /// which then make one group
    fn fills_half_bar(&self, events: &[Event], position: u32) -> bool {
        let starts_half_bar = (position % self.bar).is_multiple_of(HALF_BAR.sixty_fourths());
        if !self.joins_eighths || !starts_half_bar || events.len() < EIGHTHS_IN_HALF_BAR {
            return false;
        }
        for event in &events[..EIGHTHS_IN_HALF_BAR] {
            if event.pitch().is_none() || event.length() != PLAIN_EIGHTH {
                return false;
            }
        }
        true
    }

    /// Where the window starts that an eighth or sixteenth note at `position` lies in;
    /// None for anything else, or for one that runs out of its window
    fn window_start(&self, event: Event, position: u32) -> Option<u32> {
        let length = event.length();
        let is_short =
            length.duration == Duration::Eighth || length.duration == Duration::Sixteenth;
        if event.pitch().is_none() || !is_short {
            return None;
        }
        let window = self.window_at(position);
        let last = position + length.sixty_fourths() - 1;
        if self.window_at(last) == window {
            Some(window)
        } else {
            None
        }
    }

    fn window_at(&self, position: u32) -> u32 {
        let into_window = position % self.bar % self.window;
        position - into_window
    }
}
