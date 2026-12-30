//! One line of music across all staves: its bars, and where its staves are

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{AccidentalStyle, Bar, Barline, StaffSign, Time, TimeChange};

use super::empty_staff::{EmptyStaffMap, StaffRole};
use super::ending::EndingSpan;
use super::group::{GroupMap, StaffRange};
use super::line::LineGroup;
use super::part::Part;
use super::repeat::RepeatSign;
use super::sign_look::{Look, LookMap};

#[derive(Clone)]
pub(super) struct System {
    pub(super) index: usize,
    /// The one of its first bar: 1 for the first bar of the music that is not a pickup
    pub(super) bar_number: usize,
    /// Those of the staves that do not have a number of lines of their own; all have the same space
    pub(super) lines: LineGroup,
    pub(super) staff_lines: Vec<LineGroup>,
    /// Which staves are drawn as such, and which are only rows of signs or left out: these have no
    /// lines in `staff_lines`, and are at no edge of the `groups`
    pub(super) roles: Vec<StaffRole>,
    /// The height of each staff's bottom line, from the top staff down
    pub(super) staves: Vec<f32>,
    pub(super) groups: GroupMap,
    /// The lines and groups when no staff is left out
    pub(super) all_lines: Vec<LineGroup>,
    pub(super) all_groups: GroupMap,
    pub(super) empty_staves: EmptyStaffMap,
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
    /// Which clefs, signatures, barlines and bar numbers are not drawn, in the whole score
    pub(super) looks: LookMap,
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
    pub(super) fn lines_of(&self, staff: usize) -> LineGroup {
        self.staff_lines[staff]
    }

    /// The height of the top line of this staff
    pub(super) fn top_line(&self, staff: usize) -> f32 {
        self.staves[staff] + self.lines_of(staff).height()
    }

    /// The height that the barlines of this staff go up to: the top line, or over one or two lines
    pub(super) fn barline_top(&self, staff: usize) -> f32 {
        self.top_line(staff) + self.lines_of(staff).beyond()
    }

    /// The same down
    pub(super) fn barline_bottom(&self, staff: usize) -> f32 {
        self.staves[staff] - self.lines_of(staff).beyond()
    }

    /// The place of its top staff with lines among those of the score
    pub(super) fn top(&self) -> usize {
        for (staff, lines) in self.staff_lines.iter().enumerate() {
            if !lines.is_row() {
                return staff;
            }
        }
        0
    }

    pub(super) fn bottom(&self) -> usize {
        let mut bottom = 0;
        for (staff, lines) in self.staff_lines.iter().enumerate() {
            if !lines.is_row() {
                bottom = staff;
            }
        }
        bottom
    }

    /// The staves in this range that have lines
    pub(super) fn with_lines(&self, range: StaffRange) -> Vec<usize> {
        let mut staves: Vec<usize> = Vec::new();
        for staff in range.first..=range.last {
            if !self.lines_of(staff).is_row() {
                staves.push(staff);
            }
        }
        staves
    }

    /// From the first staff with lines in this range to the last one; None without any
    pub(super) fn without_rows(&self, range: StaffRange) -> Option<StaffRange> {
        let staves = self.with_lines(range);
        Some(StaffRange {
            first: *staves.first()?,
            last: *staves.last()?,
        })
    }

    pub(super) fn is_left_out(&self, staff: usize) -> bool {
        self.roles[staff] == StaffRole::LeftOut
    }

    /// Leaves out the staves that are empty in its bars
    pub(super) fn leave_out(&mut self, parts: &[Part]) {
        self.set_roles(self.empty_staves.roles(self, parts));
    }

    pub(super) fn set_roles(&mut self, roles: Vec<StaffRole>) {
        for (staff, &role) in roles.iter().enumerate() {
            let lines = self.all_lines[staff];
            self.staff_lines[staff] = match role {
                StaffRole::Staff => lines,
                _ => lines.without_lines(),
            };
        }
        self.roles = roles;
        self.groups = self.all_groups.without_rows(self);
    }

    /// Only the first ones of its bars, whose music is in `parts`
    pub(super) fn with_bars(&self, count: usize, parts: &[Part]) -> System {
        let mut shorter = self.clone();
        shorter.bars.truncate(count);
        shorter.end = shorter.bars[count - 1].end;
        shorter.is_last = self.is_last && count == self.bars.len();
        shorter.leave_out(parts);
        shorter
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

    /// How this sign is drawn at this tick on each staff, from the top one down
    pub(super) fn looks(&self, sign: StaffSign, tick: u32) -> Vec<Look> {
        let mut looks: Vec<Look> = Vec::new();
        for staff in 0..self.staves.len() {
            looks.push(self.look(staff, sign, tick));
        }
        looks
    }

    /// The same on one staff; one without lines has none of these signs
    pub(super) fn look(&self, staff: usize, sign: StaffSign, tick: u32) -> Look {
        if self.lines_of(staff).is_row() {
            return Look::Omitted;
        }
        self.looks.at(staff, sign, tick)
    }

    /// Whether a time signature at this tick is only numbers, not a C
    pub(super) fn has_numeric_time(&self, tick: u32) -> bool {
        match self.numeric_times.range(..=tick).next_back() {
            Some((_, &is_numeric)) => is_numeric,
            None => false,
        }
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
