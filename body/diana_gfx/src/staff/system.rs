//! One line of music across all staves: its bars, and where its staves are

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{AccidentalStyle, Bar, Barline, Time, TimeChange};

use super::ending::EndingSpan;
use super::group::GroupMap;
use super::line::LineGroup;
use super::part::Part;
use super::repeat::RepeatSign;

pub(super) const STAFF_DISTANCE: f32 = 9.0;
/// Between staves that nothing joins, after a piano or group and before one inside a group
const GROUP_DISTANCE: f32 = 10.5;
const SYSTEM_DISTANCE: f32 = 11.0;
/// At least this much between what is under one staff and what is over the next
const STAFF_CLEARANCE: f32 = 0.8;

#[derive(Clone)]
pub(super) struct System {
    pub(super) index: usize,
    /// The one of its first bar: 1 for the first bar of the music that is not a pickup
    pub(super) bar_number: usize,
    pub(super) lines: LineGroup,
    /// The height of each staff's bottom line, from the top staff down
    pub(super) staves: Vec<f32>,
    pub(super) groups: GroupMap,
    pub(super) bars: Vec<Bar>,
    /// The tick that its music starts at, which is later than the start of its first bar when
    /// that bar is a pickup
    pub(super) start: u32,
    pub(super) end: u32,
    /// The tick after the last note or rest of the score, which may be inside the last bar
    pub(super) music_end: u32,
    /// Every time signature of the score where it starts
    pub(super) new_times: Vec<TimeChange>,
    /// Whether time signatures are only numbers, by the ticks from which on that holds
    pub(super) numeric_times: BTreeMap<u32, bool>,
    /// The same for which notes have accidentals, for every staff
    pub(super) accidental_styles: Vec<BTreeMap<u32, AccidentalStyle>>,
    /// Where a bar only goes on after a barline or line break in its cadenza, in the whole score
    pub(super) bars_go_on: BTreeSet<u32>,
    /// The repeat signs of the whole score, by their ticks
    pub(super) repeat_signs: BTreeMap<u32, RepeatSign>,
    /// The barlines that the music asks for itself, by their ticks
    pub(super) barlines: BTreeMap<u32, Barline>,
    pub(super) endings: BTreeMap<u32, EndingSpan>,
    pub(super) is_last: bool,
    /// It is only drawn to see how much room each staff needs
    pub(super) is_trial: bool,
    /// How many times as much room as usual its notes have after them, to fill a page
    pub(super) stretch: f32,
}

impl System {
    /// Only the first ones of its bars
    pub(super) fn with_bars(&self, count: usize) -> System {
        let mut shorter = self.clone();
        shorter.bars.truncate(count);
        shorter.end = shorter.bars[count - 1].end;
        shorter.is_last = self.is_last && count == self.bars.len();
        shorter
    }

    /// Puts its staves under the last one that is drawn, or at the top without one, with enough
    /// room for what is around each of them in `parts`; returns its own last one
    pub(super) fn place_staves(&mut self, parts: &[Part], above: Option<&LastStaff>) -> LastStaff {
        let mut last = LastStaff { y: 0.0, under: 0.0 };
        for (staff, part) in parts.iter().enumerate() {
            let distance = if staff == 0 {
                SYSTEM_DISTANCE
            } else if self.groups.are_apart(staff - 1, staff) {
                GROUP_DISTANCE
            } else {
                STAFF_DISTANCE
            };
            let y = match above {
                _ if staff > 0 => last.next(part, distance, self.lines),
                Some(above) => above.next(part, distance, self.lines),
                None => 0.0,
            };
            self.staves[staff] = y;
            last = LastStaff {
                y,
                under: part.under,
            };
        }
        last
    }

    pub(super) fn time_at(&self, tick: u32) -> Option<Time> {
        for new in &self.new_times {
            if new.position == tick {
                return Some(new.time);
            }
        }
        None
    }

    pub(super) fn accidental_style(&self, staff: usize, tick: u32) -> AccidentalStyle {
        match self.accidental_styles[staff].range(..=tick).next_back() {
            Some((_, &style)) => style,
            None => AccidentalStyle::Default,
        }
    }

    /// Whether a time signature at this tick is only numbers, not a C
    pub(super) fn has_numeric_time(&self, tick: u32) -> bool {
        match self.numeric_times.range(..=tick).next_back() {
            Some((_, &is_numeric)) => is_numeric,
            None => false,
        }
    }
}

pub(super) struct LastStaff {
    pub(super) y: f32,
    pub(super) under: f32,
}

impl LastStaff {
    /// Where the next staff goes: `distance` staff spaces down, or more when the two would touch
    pub(super) fn next(&self, part: &Part, distance: f32, lines: LineGroup) -> f32 {
        let needed = self.under + part.over + lines.height() + STAFF_CLEARANCE * lines.space;
        self.y - needed.max(distance * lines.space)
    }
}

/// Every moment in the bar where some part starts a note or rest, or where there is a barline
/// or breath mark, or small notes at the end of a note, before the music ends, in order
pub(super) fn columns(parts: &[Part], system: &System, bar: Bar) -> Vec<u32> {
    let mut starts: BTreeSet<u32> = BTreeSet::new();
    for part in parts {
        for voice in &part.voices {
            for (&start, placed) in voice.placed.events.range(bar.start..bar.end) {
                starts.insert(start);
                let end = start + placed.event.ticks();
                let has_more =
                    placed.event.breath().is_some() || placed.event.after_grace().is_some();
                if has_more && end < bar.end.min(system.music_end) {
                    starts.insert(end);
                }
                for later in placed.event.laters() {
                    if start + later.ticks < bar.end {
                        starts.insert(start + later.ticks);
                    }
                }
            }
        }
    }
    for &tick in system.barlines.keys() {
        if tick > bar.start && tick < bar.end.min(system.music_end) {
            starts.insert(tick);
        }
    }
    Vec::from_iter(starts)
}
