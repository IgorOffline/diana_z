//! What joins the staves of a piano, a choir or other players: barlines without gaps, and a brace
//! or a bracket in front

use diana_music::{GroupSign, Score, StaffDistance};

use super::System;
use super::accidental::{AccidentalMemory, share_notes};
use super::canvas::Canvas;
use crate::Engraver;
use crate::smufl::{BRACE, BRACKET_BOTTOM, BRACKET_TOP};

const BRACE_GAP: f32 = 0.36;
const BRACKET_GAP: f32 = 0.8;
const BRACKET_WIDTH: f32 = 0.45;
/// How far a bracket goes over its top staff and under its bottom one, before its ends turn away
const BRACKET_REACH: f32 = 0.2;

/// Staves next to each other, or one alone
#[derive(Clone, Copy)]
pub(super) struct StaffRange {
    pub(super) first: usize,
    pub(super) last: usize,
}

impl StaffRange {
    fn has(&self, staff: usize) -> bool {
        self.first <= staff && staff <= self.last
    }

    fn contains(&self, other: &StaffRange) -> bool {
        self.has(other.first) && self.has(other.last)
    }

    /// A single staff has no brace and no bracket
    pub(super) fn has_sign(&self) -> bool {
        self.first < self.last
    }
}

/// The staves of a piano or a group, and what is in front of them
#[derive(Clone, Copy)]
struct Group {
    range: StaffRange,
    sign: GroupSign,
}

impl Group {
    /// The same with other staves; none of them when they are all left out
    fn with(&self, ranges: Option<StaffRange>) -> Option<Group> {
        ranges.map(|range| Group {
            range,
            sign: self.sign,
        })
    }

    fn has_sign(&self) -> bool {
        self.range.has_sign() && self.sign != GroupSign::Nothing
    }
}

fn ranges_without_rows(ranges: &[StaffRange], system: &System) -> Vec<StaffRange> {
    let mut all: Vec<StaffRange> = Vec::new();
    for range in ranges {
        all.extend(system.without_rows(*range));
    }
    all
}

fn without_rows(groups: &[Group], system: &System) -> Vec<Group> {
    let mut all: Vec<Group> = Vec::new();
    for group in groups {
        all.extend(group.with(system.without_rows(group.range)));
    }
    all
}

fn at_start(groups: &[Group], system: &System) -> Vec<Group> {
    let mut all: Vec<Group> = Vec::new();
    for group in groups {
        all.extend(group.with(system.with_lines_at_start(group.range)));
    }
    all
}

#[derive(Clone)]
pub(super) struct GroupMap {
    /// All staves, from the top down: a barline goes through each of these without a gap
    pub(super) barlines: Vec<StaffRange>,
    /// Those of each piano, which may be in groups
    pianos: Vec<Group>,
    /// One that is inside of another one is after it
    groups: Vec<Group>,
    /// Those that the music asks for, in no order
    distances: Vec<StaffDistance>,
}

impl GroupMap {
    /// None when the pianos or the groups of the score are not in order from the top down, when
    /// they have staves that are not there, or when one is only partly in another one
    pub(super) fn of(score: &Score) -> Option<GroupMap> {
        let mut pianos: Vec<Group> = Vec::new();
        let mut joined: Vec<StaffRange> = Vec::new();
        for piano in &score.pianos {
            let range = StaffRange {
                first: piano.first,
                last: piano.last,
            };
            joined.push(range);
            pianos.push(Group {
                range,
                sign: piano.sign,
            });
        }
        let mut groups: Vec<Group> = Vec::new();
        for group in &score.groups {
            let range = StaffRange {
                first: group.first,
                last: group.last,
            };
            for piano in &pianos {
                let piano = piano.range;
                let has_part = range.has(piano.first) || range.has(piano.last);
                if (has_part || piano.has(range.first)) && !range.contains(&piano) {
                    return None;
                }
            }
            groups.push(Group {
                range,
                sign: group.sign,
            });
            let is_joined = joined.iter().any(|other| other.contains(&range));
            if group.joins_barlines && !is_joined {
                joined.retain(|piano| !range.has(piano.first));
                joined.push(range);
            }
        }
        let count = score.staves.len();
        if !are_in_order(&pianos, count) || !are_nested(&groups, count) {
            return None;
        }
        joined.sort_by_key(|range| range.first);
        Some(GroupMap {
            barlines: with_staves_alone(&joined, count),
            pianos,
            groups,
            distances: score.staff_distances.clone(),
        })
    }

    /// The same for a system where some staves have no lines: each range starts and ends on lines
    pub(super) fn without_rows(&self, system: &System) -> GroupMap {
        GroupMap {
            barlines: ranges_without_rows(&self.barlines, system),
            pianos: without_rows(&self.pianos, system),
            groups: without_rows(&self.groups, system),
            distances: self.distances.clone(),
        }
    }

    /// The same for the start of a system, where some staves may have no lines yet
    pub(super) fn at_start(&self, system: &System) -> GroupMap {
        GroupMap {
            barlines: self.barlines.clone(),
            pianos: at_start(&self.pianos, system),
            groups: at_start(&self.groups, system),
            distances: self.distances.clone(),
        }
    }

    /// Tells the staves of each piano about the last notes of each other
    pub(super) fn share_notes(&self, written: &mut [AccidentalMemory]) {
        for piano in &self.pianos {
            share_notes(&mut written[piano.range.first..=piano.range.last]);
        }
    }

    pub(super) fn piano_of(&self, staff: usize) -> Option<StaffRange> {
        let mut ranges = self.pianos.iter().map(|piano| piano.range);
        ranges.find(|range| range.has(staff))
    }

    /// Whether these two staves, the second right under the first, have more room between them:
    /// one of them is in a piano or group that the other is not in, but not when the first one is
    /// in none at all
    pub(super) fn are_apart(&self, upper: usize, lower: usize) -> bool {
        match self.innermost(upper) {
            Some(place) => self.innermost(lower) != Some(place),
            None => false,
        }
    }

    /// How far apart the music asks these two staves to be, if it does; they are as in `are_apart`
    pub(super) fn distance(&self, upper: usize, lower: usize) -> Option<&StaffDistance> {
        let is_after_group = self.are_apart(upper, lower);
        let mut all = self.distances.iter();
        all.find(|each| each.staff == upper && each.is_after_group == is_after_group)
    }

    /// The place of the smallest range that this staff is in, in groups, then pianos
    fn innermost(&self, staff: usize) -> Option<usize> {
        let mut innermost: Option<usize> = None;
        for (place, group) in self.groups.iter().chain(&self.pianos).enumerate() {
            if group.range.has(staff) {
                innermost = Some(place);
            }
        }
        innermost
    }

    pub(super) fn starts_with_bracket(&self, top: usize) -> bool {
        self.groups.iter().chain(&self.pianos).any(|group| {
            group.range.first == top && group.has_sign() && group.sign == GroupSign::Bracket
        })
    }
}

fn are_in_order(groups: &[Group], count: usize) -> bool {
    let mut next = 0;
    for Group { range, .. } in groups {
        if range.first < next || range.last < range.first || range.last >= count {
            return false;
        }
        next = range.last + 1;
    }
    true
}

/// Whether each of these is after the ones before it, or inside of them
fn are_nested(groups: &[Group], count: usize) -> bool {
    for (index, Group { range, .. }) in groups.iter().enumerate() {
        if range.last < range.first || range.last >= count {
            return false;
        }
        for Group { range: before, .. } in &groups[..index] {
            if range.first <= before.last && !before.contains(range) {
                return false;
            }
        }
    }
    true
}

/// These, and each staff that is in none of them
fn with_staves_alone(ranges: &[StaffRange], count: usize) -> Vec<StaffRange> {
    let mut all: Vec<StaffRange> = Vec::new();
    let mut next = 0;
    for range in ranges {
        add_alone(&mut all, next, range.first);
        all.push(*range);
        next = range.last + 1;
    }
    add_alone(&mut all, next, count);
    all
}

fn add_alone(ranges: &mut Vec<StaffRange>, first: usize, end: usize) {
    for staff in first..end {
        ranges.push(StaffRange {
            first: staff,
            last: staff,
        });
    }
}

impl Engraver {
    /// Draws the brackets and braces in front of the groups and pianos, each outside of those that
    /// it is in; a single staff has neither
    ///
    /// Returns how far to the left they reach, and None when the font does not have them
    pub(super) fn group_signs(&self, canvas: &mut Canvas, system: &System) -> Option<f32> {
        let groups = &system.groups.at_start(system);
        let mut drawn: Vec<(StaffRange, f32)> = Vec::new();
        let mut left = 0.0_f32;
        for group in groups.groups.iter().chain(&groups.pianos) {
            if !group.has_sign() {
                continue;
            }
            let mut edge = 0.0_f32;
            for (around, left) in &drawn {
                if around.contains(&group.range) {
                    edge = edge.min(*left);
                }
            }
            let x = if group.sign == GroupSign::Brace {
                self.brace(canvas, system, &group.range, edge)?
            } else {
                self.bracket(canvas, system, &group.range, edge)?
            };
            drawn.push((group.range, x));
            left = left.min(x);
        }
        Some(left)
    }

    /// Draws a brace to the left of `edge`, and returns its own left edge
    fn brace(
        &self,
        canvas: &mut Canvas,
        system: &System,
        range: &StaffRange,
        edge: f32,
    ) -> Option<f32> {
        let bounds = self.outline(BRACE)?.bounds;
        let bottom = system.staves[range.last];
        let height = system.top_line(range.first) - bottom;
        let scale = height / (bounds.y_max - bounds.y_min);
        let x = edge - BRACE_GAP * system.lines.space - scale * bounds.x_max;
        canvas.scaled_glyph(self, BRACE, x, bottom - scale * bounds.y_min, scale)?;
        Some(x + scale * bounds.x_min)
    }

    fn bracket(
        &self,
        canvas: &mut Canvas,
        system: &System,
        range: &StaffRange,
        edge: f32,
    ) -> Option<f32> {
        let space = system.lines.space;
        let x = edge - (BRACKET_GAP + BRACKET_WIDTH) * space;
        let reach = BRACKET_REACH * space;
        let top = system.top_line(range.first) + reach;
        let bottom = system.staves[range.last] - reach;
        canvas.rect(x, bottom, BRACKET_WIDTH * space, top - bottom);
        canvas.glyph(self, BRACKET_TOP, x, top)?;
        canvas.glyph(self, BRACKET_BOTTOM, x, bottom)?;
        Some(x)
    }
}
