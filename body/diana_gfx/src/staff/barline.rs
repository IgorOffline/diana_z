//! Barlines that the music asks for itself, in place of the usual ones or inside a bar

use std::collections::BTreeMap;

use diana_music::{Barline, Meter, Score};

use super::canvas::Canvas;
use super::group::StaffRange;
use super::sign_look::Look;

use super::{System, THICK_BARLINE, THIN_BARLINE, THIN_THICK_SEPARATION};
use crate::Engraver;
use crate::smufl::REPEAT_DOT;

const DOUBLE_GAP: f32 = 0.4;
/// How much of a dashed one is drawn; the rest of it is gaps
const DASH_PART: f32 = 0.55;

/// Every one of these barlines by its tick: whichever staff one is in, it is for all of them;
/// when the music ends at a Fine before the end, that end has a plain barline
pub(super) fn own_barlines(score: &Score, meter: &Meter) -> BTreeMap<u32, Barline> {
    let mut barlines: BTreeMap<u32, Barline> = BTreeMap::new();
    let mut fine_ends_earlier = false;
    let mut end = meter.start();
    for staff in &score.staves {
        let mut position = meter.start();
        for (index, event) in staff.events.iter().enumerate() {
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
            fine_ends_earlier |= event.is_fine() && index + 1 < staff.events.len();
        }
        end = end.max(position);
    }
    if fine_ends_earlier {
        barlines.entry(end).or_insert(Barline::Single);
    }
    barlines
}

impl System {
    /// Draws one line of a barline from `x`, through each group, but not on the staves that these
    /// `looks` say it cannot be seen on; returns where it ends
    pub(super) fn barline(&self, canvas: &mut Canvas, looks: &[Look], x: f32, width: f32) -> f32 {
        for group in self.barline_groups(looks) {
            for heights in self.barline_parts(&group, looks) {
                self.lines.barline(canvas, x, heights, width);
            }
        }
        x + width * self.lines.space
    }

    /// The staves that a barline with these `looks` goes through without a gap
    fn barline_groups(&self, looks: &[Look]) -> Vec<StaffRange> {
        let mut groups: Vec<StaffRange> = Vec::new();
        for group in &self.groups.barlines {
            groups.extend(self.with_barline(*group, looks));
        }
        groups
    }

    /// Where the barlines of a group go, from the bottom up; they always join two staves
    fn barline_parts(&self, group: &StaffRange, looks: &[Look]) -> Vec<(f32, f32)> {
        let mut parts: Vec<(f32, f32)> = Vec::new();
        let mut from = self.barline_bottom(group.last);
        for staff in (group.first..=group.last).rev() {
            if self.lines_of(staff).is_row() {
                continue;
            }
            if matches!(looks[staff], Look::Hidden | Look::Omitted) {
                let to = self.barline_bottom(staff);
                if to > from {
                    parts.push((from, to));
                }
                from = self.barline_top(staff);
            }
        }
        let to = self.barline_top(group.first);
        if to > from {
            parts.push((from, to));
        }
        parts
    }

    /// Whether barlines with these `looks` take any room
    pub(super) fn has_barlines(&self, looks: &[Look]) -> bool {
        let mut has_some = false;
        for group in self.barline_groups(looks) {
            has_some |= group.has_sign();
        }
        let is_seen = |&look: &Look| matches!(look, Look::Shown | Look::Hidden);
        has_some || looks.iter().any(is_seen)
    }
}

impl Engraver {
    /// Draws the barline from `x`, as `looks` say on each staff; returns where it ends, and None
    /// when it needs dots that the font does not have
    pub(super) fn own_barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        barline: Barline,
        looks: &[Look],
        x: f32,
    ) -> Option<f32> {
        let lines = system.lines;
        match barline {
            Barline::Single => Some(system.barline(canvas, looks, x, THIN_BARLINE)),
            Barline::Double => {
                let end = system.barline(canvas, looks, x, THIN_BARLINE);
                let second = end + DOUBLE_GAP * lines.space;
                Some(system.barline(canvas, looks, second, THIN_BARLINE))
            }
            Barline::Final => Some(final_barline(canvas, system, looks, x)),
            Barline::ThickThick => {
                let end = system.barline(canvas, looks, x, THICK_BARLINE);
                let second = end + THIN_THICK_SEPARATION * lines.space;
                Some(system.barline(canvas, looks, second, THICK_BARLINE))
            }
            Barline::Dashed => {
                for group in system.barline_groups(looks) {
                    dashed_barline(canvas, system, &group, looks, x);
                }
                Some(x + THIN_BARLINE * lines.space)
            }
            Barline::Dotted => self.dotted_barline(canvas, system, looks, x),
            Barline::Tick => {
                let width = THIN_BARLINE * lines.space;
                for (staff, &look) in looks.iter().enumerate() {
                    if look != Look::Shown {
                        continue;
                    }
                    // Over a single line, and otherwise across the top one
                    let top = if system.lines_of(staff).count == 1 {
                        system.barline_top(staff)
                    } else {
                        system.top_line(staff)
                    };
                    canvas.rect(x, top - lines.space / 2.0, width, lines.space);
                }
                Some(x + width)
            }
            Barline::Hidden => Some(x),
            // The others are drawn as repeat signs: this is only the end of a system before a
            // repeat that starts in the next one
            Barline::RepeatStart
            | Barline::RepeatEnd
            | Barline::RepeatBoth
            | Barline::ThickThin => Some(system.barline(canvas, looks, x, THIN_BARLINE)),
        }
    }

    /// A dot in every space of every staff, and as many as fit between those that it joins
    fn dotted_barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        looks: &[Look],
        x: f32,
    ) -> Option<f32> {
        let bounds = self.outline(REPEAT_DOT)?.bounds;
        let lines = system.lines;
        let mut heights: Vec<f32> = Vec::new();
        for (staff, &look) in looks.iter().enumerate() {
            if look != Look::Shown {
                continue;
            }
            let bottom = system.barline_bottom(staff);
            let own = system.lines_of(staff);
            let height = system.barline_top(staff) - bottom;
            let spaces = (height / (own.spread * own.space)).round();
            for space in 0..spaces as i32 {
                heights.push(own.y(bottom, 2 * space + 1));
            }
        }
        for group in system.barline_groups(looks) {
            let mut staves = system.with_lines(group);
            staves.retain(|&staff| looks[staff] != Look::WithoutLines);
            for pair in staves.windows(2) {
                let from = system.barline_top(pair[1]) - lines.space / 2.0;
                let distance = system.barline_bottom(pair[0]) + lines.space / 2.0 - from;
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

/// A thin line and a thick one, as the music may ask for at its end; returns where they end
pub(super) fn final_barline(canvas: &mut Canvas, system: &System, looks: &[Look], x: f32) -> f32 {
    let end = system.barline(canvas, looks, x, THIN_BARLINE);
    let thick = end + THIN_THICK_SEPARATION * system.lines.space;
    system.barline(canvas, looks, thick, THICK_BARLINE)
}

/// Dashes about a staff space apart, from the middle of the first to the middle of the last one:
/// they start and end where another barline of these staves would
fn dashed_barline(
    canvas: &mut Canvas,
    system: &System,
    group: &StaffRange,
    looks: &[Look],
    x: f32,
) {
    let lines = system.lines;
    let bottom = system.barline_bottom(group.last);
    let height = system.barline_top(group.first) - bottom;
    let count = (height / (system.lines_of(group.first).spread * lines.space)).round();
    let distance = height / count;
    let dash = DASH_PART * distance;
    let width = THIN_BARLINE * lines.space;
    for index in 0..=count as usize {
        let middle = bottom + index as f32 * distance;
        if !is_shown_at(middle, system, group, looks) {
            continue;
        }
        canvas.rect(x, middle - dash / 2.0, width, dash);
    }
}

/// Whether a barline of this group is drawn at this height, which is between its ends
fn is_shown_at(y: f32, system: &System, group: &StaffRange, looks: &[Look]) -> bool {
    let near = DASH_PART * system.lines.space / 2.0;
    for (staff, &look) in looks.iter().enumerate() {
        let is_on_staff =
            y > system.barline_bottom(staff) - near && y < system.barline_top(staff) + near;
        let is_in_group = group.first <= staff && staff <= group.last;
        let is_hidden =
            matches!(look, Look::Hidden | Look::Omitted) && !system.lines_of(staff).is_row();
        if is_in_group && is_on_staff && is_hidden {
            return false;
        }
    }
    true
}
