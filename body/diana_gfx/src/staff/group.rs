//! What joins the staves of a piano, a choir or other players: barlines without gaps, and a brace
//! or a bracket in front

use diana_music::Score;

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

fn ranges_without_rows(ranges: &[StaffRange], system: &System) -> Vec<StaffRange> {
    let mut all: Vec<StaffRange> = Vec::new();
    for range in ranges {
        all.extend(system.without_rows(*range));
    }
    all
}

fn ranges_at_start(ranges: &[StaffRange], system: &System) -> Vec<StaffRange> {
    let mut all: Vec<StaffRange> = Vec::new();
    for range in ranges {
        all.extend(system.with_lines_at_start(*range));
    }
    all
}

#[derive(Clone)]
pub(super) struct GroupMap {
    /// All staves, from the top down: a barline goes through each of these without a gap
    pub(super) barlines: Vec<StaffRange>,
    /// The staves of each piano, which may be in brackets
    braces: Vec<StaffRange>,
    /// One that is inside of another one is after it
    brackets: Vec<StaffRange>,
}

impl GroupMap {
    /// None when the pianos or the groups of the score are not in order from the top down, when
    /// they have staves that are not there, or when one is only partly in another one
    pub(super) fn of(score: &Score) -> Option<GroupMap> {
        let mut braces: Vec<StaffRange> = Vec::new();
        for piano in &score.pianos {
            braces.push(StaffRange {
                first: piano.first,
                last: piano.last,
            });
        }
        let mut brackets: Vec<StaffRange> = Vec::new();
        let mut joined = braces.clone();
        for group in &score.groups {
            let range = StaffRange {
                first: group.first,
                last: group.last,
            };
            for piano in &braces {
                let has_part = range.has(piano.first) || range.has(piano.last);
                if (has_part || piano.has(range.first)) && !range.contains(piano) {
                    return None;
                }
            }
            brackets.push(range);
            let is_joined = joined.iter().any(|other| other.contains(&range));
            if group.joins_barlines && !is_joined {
                joined.retain(|piano| !range.has(piano.first));
                joined.push(range);
            }
        }
        let count = score.staves.len();
        if !are_in_order(&braces, count) || !are_nested(&brackets, count) {
            return None;
        }
        joined.sort_by_key(|range| range.first);
        Some(GroupMap {
            barlines: with_staves_alone(&joined, count),
            braces,
            brackets,
        })
    }

    /// The same for a system where some staves have no lines: each range starts and ends at one
    /// that has them
    pub(super) fn without_rows(&self, system: &System) -> GroupMap {
        GroupMap {
            barlines: ranges_without_rows(&self.barlines, system),
            braces: ranges_without_rows(&self.braces, system),
            brackets: ranges_without_rows(&self.brackets, system),
        }
    }

    /// The same for the start of a system, where some staves may have no lines yet
    pub(super) fn at_start(&self, system: &System) -> GroupMap {
        GroupMap {
            barlines: self.barlines.clone(),
            braces: ranges_at_start(&self.braces, system),
            brackets: ranges_at_start(&self.brackets, system),
        }
    }

    /// Tells the staves of each piano about the last notes of each other
    pub(super) fn share_notes(&self, written: &mut [AccidentalMemory]) {
        for piano in &self.braces {
            share_notes(&mut written[piano.first..=piano.last]);
        }
    }

    /// The piano that the staff is in
    pub(super) fn piano_of(&self, staff: usize) -> Option<StaffRange> {
        self.braces.iter().find(|piano| piano.has(staff)).copied()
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

    /// The place of the smallest range that this staff is in, among the brackets and then the
    /// braces
    fn innermost(&self, staff: usize) -> Option<usize> {
        let mut innermost: Option<usize> = None;
        for (place, range) in self.brackets.iter().chain(&self.braces).enumerate() {
            if range.has(staff) {
                innermost = Some(place);
            }
        }
        innermost
    }

    /// How many brackets around this range are drawn, of the first ones of all
    fn brackets_around(&self, range: &StaffRange, count: usize) -> usize {
        let mut around = 0;
        for bracket in &self.brackets[..count] {
            if bracket.has_sign() && bracket.contains(range) {
                around += 1;
            }
        }
        around
    }

    /// Whether the top staff has the upper end of a bracket in front of it
    pub(super) fn starts_with_bracket(&self, top: usize) -> bool {
        let mut brackets = self.brackets.iter();
        brackets.any(|range| range.first == top && range.has_sign())
    }
}

fn are_in_order(ranges: &[StaffRange], count: usize) -> bool {
    let mut next = 0;
    for range in ranges {
        if range.first < next || range.last < range.first || range.last >= count {
            return false;
        }
        next = range.last + 1;
    }
    true
}

/// Whether each of these is after the ones before it, or inside of them
fn are_nested(ranges: &[StaffRange], count: usize) -> bool {
    for (index, range) in ranges.iter().enumerate() {
        if range.last < range.first || range.last >= count {
            return false;
        }
        for before in &ranges[..index] {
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
    /// Draws a bracket in front of each group, outside of those that it is in, and a brace in front
    /// of each piano, outside of all brackets that it is in; a single staff has neither
    ///
    /// Returns how far to the left they reach, and None when the font does not have them
    pub(super) fn group_signs(&self, canvas: &mut Canvas, system: &System) -> Option<f32> {
        let space = system.lines.space;
        let mut left = 0.0_f32;
        let groups = &system.groups.at_start(system);
        for (index, range) in groups.brackets.iter().enumerate() {
            if range.has_sign() {
                let around = groups.brackets_around(range, index);
                left = left.min(self.bracket(canvas, system, range, around + 1)?);
            }
        }
        for range in &groups.braces {
            if !range.has_sign() {
                continue;
            }
            let around = groups.brackets_around(range, groups.brackets.len());
            let edge = -(around as f32) * (BRACKET_GAP + BRACKET_WIDTH) * space;
            let bounds = self.outline(BRACE)?.bounds;
            let bottom = system.staves[range.last];
            let height = system.top_line(range.first) - bottom;
            let scale = height / (bounds.y_max - bounds.y_min);
            let x = edge - BRACE_GAP * space - scale * bounds.x_max;
            canvas.scaled_glyph(self, BRACE, x, bottom - scale * bounds.y_min, scale)?;
            left = left.min(x + scale * bounds.x_min);
        }
        Some(left)
    }

    /// Draws the bracket at this place, from 1 for the one nearest to the staves; returns its left
    /// edge
    fn bracket(
        &self,
        canvas: &mut Canvas,
        system: &System,
        range: &StaffRange,
        place: usize,
    ) -> Option<f32> {
        let space = system.lines.space;
        let x = -(place as f32) * (BRACKET_GAP + BRACKET_WIDTH) * space;
        let reach = BRACKET_REACH * space;
        let top = system.top_line(range.first) + reach;
        let bottom = system.staves[range.last] - reach;
        canvas.rect(x, bottom, BRACKET_WIDTH * space, top - bottom);
        canvas.glyph(self, BRACKET_TOP, x, top)?;
        canvas.glyph(self, BRACKET_BOTTOM, x, bottom)?;
        Some(x)
    }
}
