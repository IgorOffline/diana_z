//! Where the lines of each staff start and stop inside a system

use diana_music::{Bar, StaffSign};

use super::canvas::Canvas;
use super::group::StaffRange;
use super::layout::Layout;
use super::sign_look::Look;
use super::system::System;
use super::{Part, ending::Edge};

/// Between the ends of the lines and the note or sign next to them, in staff spaces
const LINE_GAP: f32 = 0.5;

/// Where the lines of a staff stop, or start again
pub(super) struct LineTurn {
    staff: usize,
    x: f32,
}

/// What is in front of the notes of a column that is inside a bar
pub(super) struct ColumnFront {
    pub(super) tick: u32,
    /// Where its clefs, keys and time signatures start
    pub(super) signs: f32,
    pub(super) barline: Option<Edge>,
    /// Where its notes are
    pub(super) notes: f32,
}

impl System {
    /// Whether this staff has lines from this tick on
    pub(super) fn has_lines_from(&self, staff: usize, tick: u32) -> bool {
        !self.lines_of(staff).is_row()
            && self.looks.is_there(staff, tick)
            && self.looks.at(staff, StaffSign::Lines, tick) == Look::Shown
    }

    /// The same up to this tick
    pub(super) fn has_lines_until(&self, staff: usize, tick: u32) -> bool {
        tick > 0 && self.has_lines_from(staff, tick - 1)
    }

    /// From the first staff in this range that has lines at the start of the system to the last
    /// one; None without any
    pub(super) fn with_lines_at_start(&self, range: StaffRange) -> Option<StaffRange> {
        let mut staves = self.with_lines(range);
        staves.retain(|&staff| self.has_lines_from(staff, self.start));
        range_of(&staves)
    }

    /// The same at a barline with these `looks`
    pub(super) fn with_barline(&self, range: StaffRange, looks: &[Look]) -> Option<StaffRange> {
        let mut staves = self.with_lines(range);
        staves.retain(|&staff| looks[staff] != Look::WithoutLines);
        range_of(&staves)
    }

    fn has_line_turn(&self, staff: usize, tick: u32) -> bool {
        self.has_lines_from(staff, tick) != self.has_lines_until(staff, tick)
    }

    /// Those at the end of a bar, whose barline is at `edge`: a barline is still on the lines that
    /// stop there, and already on those that start there, as is a clef in front of it
    pub(super) fn turns_at_barline(&self, parts: &[Part], bar: Bar, edge: Edge) -> Vec<LineTurn> {
        let mut turns: Vec<LineTurn> = Vec::new();
        if bar.end >= self.end {
            return turns;
        }
        for (staff, part) in parts.iter().enumerate() {
            if self.has_line_turn(staff, bar.end) {
                let x = if self.has_lines_from(staff, bar.end) {
                    part.clef_left_at(bar.end).unwrap_or(edge.left)
                } else {
                    edge.right
                };
                turns.push(LineTurn { staff, x });
            }
        }
        turns
    }

    /// Those inside a bar, where the notes have these layouts: a new clef, key or time signature is
    /// still on the lines that stop there, and already on those that start there
    pub(super) fn turns_in_bar(
        &self,
        parts: &[Part],
        layouts: &[Vec<Option<Layout>>],
        front: &ColumnFront,
    ) -> Vec<LineTurn> {
        let tick = front.tick;
        let gap = LINE_GAP * self.lines.space;
        let mut turns: Vec<LineTurn> = Vec::new();
        for (staff, part) in parts.iter().enumerate() {
            if !self.has_line_turn(staff, tick) {
                continue;
            }
            let starts = self.has_lines_from(staff, tick);
            let clef = part.clef_left_at(tick);
            let has_signs = clef.is_some()
                || part.key_at(tick).is_some()
                || self.time_at(tick).is_some()
                || self.looks.comes_at(staff, tick);
            let x = if let (true, Some(clef)) = (starts, clef) {
                clef
            } else if let Some(barline) = front.barline {
                if starts { barline.left } else { barline.right }
            } else if has_signs && starts {
                front.signs
            } else {
                front.notes - reach_on(staff, layouts) - gap
            };
            turns.push(LineTurn { staff, x });
        }
        turns
    }

    /// Draws the lines of every staff up to where they stop: to the end of the last barline, or to
    /// `signs_end` when they go on in the next system, whose new signs are announced up to there
    pub(super) fn staff_lines(
        &self,
        canvas: &mut Canvas,
        turns: &[LineTurn],
        barline_end: f32,
        signs_end: f32,
    ) {
        for staff in 0..self.staves.len() {
            let mut from = self.has_lines_from(staff, self.start).then_some(0.0);
            for turn in turns {
                if turn.staff == staff {
                    from = match from {
                        Some(from) => {
                            self.lines_between(canvas, staff, from, turn.x);
                            None
                        }
                        None => Some(turn.x),
                    };
                }
            }
            let goes_on = self.has_lines_from(staff, self.end);
            if let Some(from) = from {
                let to = if goes_on { signs_end } else { barline_end };
                self.lines_between(canvas, staff, from, to);
            }
        }
        canvas.forget_gaps();
    }

    fn lines_between(&self, canvas: &mut Canvas, staff: usize, from: f32, to: f32) {
        for line in 0..self.lines_of(staff).count {
            let y = self.lines_of(staff).y(self.staves[staff], 2 * line as i32);
            canvas.cut_line((from, to), y, self.lines.thickness);
        }
    }
}

fn range_of(staves: &[usize]) -> Option<StaffRange> {
    Some(StaffRange {
        first: *staves.first()?,
        last: *staves.last()?,
    })
}

/// How far the notes on this staff reach to the left of their column, with all that is in front of
/// them
fn reach_on(staff: usize, layouts: &[Vec<Option<Layout>>]) -> f32 {
    let mut reach = 0.0_f32;
    for layout in layouts.iter().flatten().flatten() {
        if layout.placed.staff == staff {
            reach = reach.max(layout.front);
            if let Some(grace) = &layout.grace {
                reach = reach.max(grace.room);
            }
        }
    }
    reach
}
