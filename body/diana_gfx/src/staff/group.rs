//! What joins the staves of a piano, a choir or other players: barlines without gaps, and a brace
//! or a bracket in front

use diana_music::Score;

use super::System;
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
}

#[derive(Clone)]
pub(super) struct GroupMap {
    /// All staves, from the top down: a barline goes through each of these without a gap
    pub(super) barlines: Vec<StaffRange>,
    /// The staves of each piano, which may be in a bracket
    braces: Vec<StaffRange>,
    brackets: Vec<StaffRange>,
}

impl GroupMap {
    /// None when the pianos or the groups of the score are not in order from the top down, when
    /// they have staves that are not there, or when a piano is only partly in a group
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
                if range.has(piano.first) != range.has(piano.last) {
                    return None;
                }
            }
            brackets.push(range);
            if group.joins_barlines {
                joined.retain(|piano| !range.has(piano.first));
                joined.push(range);
            }
        }
        let count = score.staves.len();
        if !are_in_order(&braces, count) || !are_in_order(&brackets, count) {
            return None;
        }
        joined.sort_by_key(|range| range.first);
        Some(GroupMap {
            barlines: with_staves_alone(&joined, count),
            braces,
            brackets,
        })
    }

    /// Whether these two staves, the second right under the first, have more room between them:
    /// one of them is in a piano or group that the other is not in, but not when the first one is
    /// in none at all
    pub(super) fn are_apart(&self, upper: usize, lower: usize) -> bool {
        match self.innermost(upper) {
            Some(range) => {
                let below = self.innermost(lower);
                below.is_none_or(|below| below.first != range.first || below.last != range.last)
            }
            None => false,
        }
    }

    fn innermost(&self, staff: usize) -> Option<StaffRange> {
        for range in self.braces.iter().chain(&self.brackets) {
            if range.has(staff) {
                return Some(*range);
            }
        }
        None
    }

    /// Whether the top staff has the upper end of a bracket in front of it
    pub(super) fn starts_with_bracket(&self) -> bool {
        match self.brackets.first() {
            Some(range) => range.first == 0 && range.last > 0,
            None => false,
        }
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
    /// Draws a bracket in front of each group, and a brace in front of each piano, outside of the
    /// bracket when it is in one; a single staff has neither
    ///
    /// Returns how far to the left they reach, and None when the font does not have them
    pub(super) fn group_signs(&self, canvas: &mut Canvas, system: &System) -> Option<f32> {
        let space = system.lines.space;
        let mut left = 0.0_f32;
        for range in &system.groups.brackets {
            if range.first < range.last {
                left = left.min(self.bracket(canvas, system, range)?);
            }
        }
        for range in &system.groups.braces {
            if range.first == range.last {
                continue;
            }
            let in_bracket = system.groups.brackets.iter().any(|each| {
                let has_sign = each.first < each.last;
                has_sign && each.has(range.first)
            });
            let edge = if in_bracket {
                -(BRACKET_GAP + BRACKET_WIDTH) * space
            } else {
                0.0
            };
            let bounds = self.outline(BRACE)?.bounds;
            let bottom = system.staves[range.last];
            let height = system.staves[range.first] + system.lines.height() - bottom;
            let scale = height / (bounds.y_max - bounds.y_min);
            let x = edge - BRACE_GAP * space - scale * bounds.x_max;
            canvas.scaled_glyph(self, BRACE, x, bottom - scale * bounds.y_min, scale)?;
            left = left.min(x + scale * bounds.x_min);
        }
        Some(left)
    }

    /// Returns its left edge
    fn bracket(&self, canvas: &mut Canvas, system: &System, range: &StaffRange) -> Option<f32> {
        let space = system.lines.space;
        let x = -(BRACKET_GAP + BRACKET_WIDTH) * space;
        let reach = BRACKET_REACH * space;
        let top = system.staves[range.first] + system.lines.height() + reach;
        let bottom = system.staves[range.last] - reach;
        canvas.rect(x, bottom, BRACKET_WIDTH * space, top - bottom);
        canvas.glyph(self, BRACKET_TOP, x, top)?;
        canvas.glyph(self, BRACKET_BOTTOM, x, bottom)?;
        Some(x)
    }
}
