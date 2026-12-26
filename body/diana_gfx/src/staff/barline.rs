//! What joins the staves of a piano, and barlines that the music asks for itself, in place of the
//! usual ones or inside a bar

use std::collections::BTreeMap;

use diana_music::{Barline, Meter, Score};

use super::canvas::Canvas;
use super::line::LineGroup;
use super::{System, THICK_BARLINE, THIN_BARLINE, THIN_THICK_SEPARATION};
use crate::Engraver;
use crate::smufl::{BRACE, REPEAT_DOT};

/// Between the two lines of a double one, in staff spaces
const DOUBLE_GAP: f32 = 0.4;
/// How much of a dashed one is drawn; the rest of it is gaps
const DASH_PART: f32 = 0.55;
/// Between a brace and the staves, in staff spaces
pub(super) const BRACE_GAP: f32 = 0.36;

/// The staves that a barline goes through without a gap: those of a piano, or any other one alone
#[derive(Clone)]
pub(super) struct StaffGroup {
    pub(super) first: usize,
    pub(super) last: usize,
    pub(super) is_piano: bool,
}

/// All staves in groups, from the top down; None when the score has pianos that are not in this
/// order or have staves that are not there
pub(super) fn staff_groups(score: &Score) -> Option<Vec<StaffGroup>> {
    let mut groups: Vec<StaffGroup> = Vec::new();
    let mut next = 0;
    for piano in &score.pianos {
        if piano.first < next || piano.last < piano.first || piano.last >= score.staves.len() {
            return None;
        }
        add_alone(&mut groups, next, piano.first);
        groups.push(StaffGroup {
            first: piano.first,
            last: piano.last,
            is_piano: true,
        });
        next = piano.last + 1;
    }
    add_alone(&mut groups, next, score.staves.len());
    Some(groups)
}

/// Adds a group for each staff from `first` to the one before `end`
fn add_alone(groups: &mut Vec<StaffGroup>, first: usize, end: usize) {
    for staff in first..end {
        groups.push(StaffGroup {
            first: staff,
            last: staff,
            is_piano: false,
        });
    }
}

/// Every one of these barlines by its tick: whichever staff one is in, it is for all of them
pub(super) fn own_barlines(score: &Score, meter: &Meter) -> BTreeMap<u32, Barline> {
    let mut barlines: BTreeMap<u32, Barline> = BTreeMap::new();
    for staff in &score.staves {
        let mut position = meter.start();
        for event in &staff.events {
            for voice in event.other_voices() {
                let mut voice_position = position;
                for each in voice {
                    voice_position += each.ticks();
                    if let Some(barline) = each.barline() {
                        barlines.insert(voice_position, barline);
                    }
                }
            }
            position += event.ticks();
            if let Some(barline) = event.barline() {
                barlines.insert(position, barline);
            }
        }
    }
    barlines
}

impl System {
    /// The bottom lines of the staves in this group, from the top down
    fn staves_of(&self, group: &StaffGroup) -> &[f32] {
        &self.staves[group.first..=group.last]
    }

    /// Draws one line of a barline from `x`, through each group; returns where it ends
    pub(super) fn barline(&self, canvas: &mut Canvas, x: f32, width: f32) -> f32 {
        for group in &self.groups {
            self.lines.barline(canvas, x, self.staves_of(group), width);
        }
        x + width * self.lines.space
    }
}

impl Engraver {
    /// Draws the brace in front of each piano; returns how far to the left they reach, and None
    /// when the font does not have it
    pub(super) fn braces(&self, canvas: &mut Canvas, system: &System) -> Option<f32> {
        let mut left = 0.0_f32;
        for group in &system.groups {
            if group.first == group.last {
                continue;
            }
            let bounds = self.outline(BRACE)?.bounds;
            let bottom = system.staves[group.last];
            let height = system.staves[group.first] + system.lines.height() - bottom;
            let scale = height / (bounds.y_max - bounds.y_min);
            let x = -BRACE_GAP * system.lines.space - scale * bounds.x_max;
            canvas.scaled_glyph(self, BRACE, x, bottom - scale * bounds.y_min, scale)?;
            left = left.min(x + scale * bounds.x_min);
        }
        Some(left)
    }

    /// Draws the barline from `x`; returns where it ends, and None when it needs dots that the
    /// font does not have
    pub(super) fn own_barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        barline: Barline,
        x: f32,
    ) -> Option<f32> {
        let lines = system.lines;
        match barline {
            Barline::Single => Some(system.barline(canvas, x, THIN_BARLINE)),
            Barline::Double => {
                let end = system.barline(canvas, x, THIN_BARLINE);
                let second = end + DOUBLE_GAP * lines.space;
                Some(system.barline(canvas, second, THIN_BARLINE))
            }
            Barline::Final => Some(final_barline(canvas, system, x)),
            Barline::Dashed => {
                for group in &system.groups {
                    dashed_barline(canvas, lines, system.staves_of(group), x);
                }
                Some(x + THIN_BARLINE * lines.space)
            }
            Barline::Dotted => self.dotted_barline(canvas, system, x),
            Barline::Tick => {
                let width = THIN_BARLINE * lines.space;
                for &staff in &system.staves {
                    let top = staff + lines.height();
                    canvas.rect(x, top - lines.space / 2.0, width, lines.space);
                }
                Some(x + width)
            }
        }
    }

    /// A dot in every space of every staff, and as many as fit between the staves of a piano
    fn dotted_barline(&self, canvas: &mut Canvas, system: &System, x: f32) -> Option<f32> {
        let bounds = self.outline(REPEAT_DOT)?.bounds;
        let lines = system.lines;
        let mut heights: Vec<f32> = Vec::new();
        for &staff in &system.staves {
            // Spaces have odd positions
            for position in (1..lines.top_position()).step_by(2) {
                heights.push(lines.y(staff, position));
            }
        }
        for group in &system.groups {
            for pair in system.staves_of(group).windows(2) {
                // From the top space of the lower staff to the bottom space of the upper one
                let from = pair[1] + lines.height() - lines.space / 2.0;
                let distance = pair[0] + lines.space / 2.0 - from;
                let count = (distance / lines.space).round();
                for index in 1..count as usize {
                    heights.push(from + index as f32 * distance / count);
                }
            }
        }
        for height in heights {
            let y = height - (bounds.y_min + bounds.y_max) / 2.0;
            canvas.glyph(self, REPEAT_DOT, x - bounds.x_min, y)?;
        }
        Some(x + bounds.x_max - bounds.x_min)
    }
}

/// A thin line and a thick one, as at the end of the music; returns where they end
pub(super) fn final_barline(canvas: &mut Canvas, system: &System, x: f32) -> f32 {
    let end = system.barline(canvas, x, THIN_BARLINE);
    let thick = end + THIN_THICK_SEPARATION * system.lines.space;
    system.barline(canvas, thick, THICK_BARLINE)
}

/// Dashes about a staff space apart, from the middle of the first to the middle of the last one:
/// they start at the bottom line of the lowest staff and end at the top line of the highest one
fn dashed_barline(canvas: &mut Canvas, lines: LineGroup, staves: &[f32], x: f32) {
    let bottom = staves[staves.len() - 1];
    let height = staves[0] + lines.height() - bottom;
    let count = (height / lines.space).round();
    let distance = height / count;
    let dash = DASH_PART * distance;
    let width = THIN_BARLINE * lines.space;
    for index in 0..=count as usize {
        let middle = bottom + index as f32 * distance;
        canvas.rect(x, middle - dash / 2.0, width, dash);
    }
}
