//! Rests: their glyphs, their heights on the staff and in several voices, and their dots

use super::ink::Ink;
use diana_music::{Duration, Event, Omission, Side};

use super::again::again_glyph;
use super::bar_rest::MOST_BARS_IN_SIGNS;
use super::canvas::Canvas;
use super::layout::Layout;
use super::line::{LineGroup, from_middle, staff_position};
use super::note::{DOT_GAP, LEDGER_BEYOND_HEAD, Spot, ledger_thickness};
use super::placed::PlacedEvent;
use super::size::rest_scale;
use crate::{Engraver, smufl};

/// From the middle line to a rest in one of several voices, in staff positions
const VOICE_REST: i32 = 4;

impl Engraver {
    /// Draws a rest at `at`; one that is not drawn takes as much room as another one, and None
    /// is when the font has no such glyph
    pub(super) fn rest(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
    ) -> Option<f32> {
        let event = &layout.placed.event;
        let space = lines.space;
        let glyph = rest_glyph(event);
        let scale = rest_scale(event);
        if event.is_skip() || lines.is_row() {
            return Some(scale * self.width(glyph)?);
        }
        let y = rest_y(lines, layout, at);
        if event.again_sign().is_some() {
            return self.again(canvas, lines, event, at.x, y);
        }
        canvas.dip(Ink {
            is_hidden: event.is_hidden() || event.hides_rest(),
            ..Ink::of(event, Omission::Rest)
        });
        let width = canvas.scaled_glyph(self, glyph, at.x, y, scale)?;
        for position in rest_lines(lines, glyph, layout.rest_position) {
            let beyond = scale * LEDGER_BEYOND_HEAD * space;
            let line_y = lines.y(at.staff, lines.middle_position() + position);
            canvas.line(
                at.x - beyond,
                at.x + width + beyond,
                line_y,
                ledger_thickness(lines),
            );
        }
        canvas.hide(event.is_hidden());
        if event.shown_dots() == 0 {
            return Some(width);
        }
        let dot_x = at.x + width + scale * DOT_GAP * space;
        // Next to the highest hook, which is a space higher for every two more of them
        let dot_space = match event.length().duration.beams() {
            0..=2 => 0.5,
            3..=4 => 1.5,
            _ => 2.5,
        };
        // That of a whole rest is under the line that it hangs from
        let under = if glyph == smufl::staff_rest(Duration::Whole) {
            space
        } else {
            0.0
        };
        // Between two lines the dot is right next to it
        let position = lines.middle_position() + layout.rest_position;
        let lower = if position % 2 == 0 { 0.0 } else { 0.5 };
        let dot_y = y - under + (dot_space - lower) * space;
        canvas.dip(Ink::of(event, Omission::Dots).hidden_if(event.is_hidden()));
        let end = self.dots(canvas, event, dot_x, dot_y, space)?;
        canvas.hide(event.is_hidden());
        Some(width.max(end - at.x))
    }
}

pub(super) fn rest_glyph(rest: &Event) -> char {
    if let Some(again) = rest.again_sign() {
        return again_glyph(again.sign);
    }
    match rest.fills_bar_of() {
        Some(time) => smufl::bar_rest(time),
        None => smufl::staff_rest(rest.length().duration),
    }
}

/// How far a rest is over the middle of the staff, in staff positions, where a whole one hangs from
/// a line and a half one lies on one; that of one of several voices is higher or lower
///
/// One as high as a note is where that would be, and there a whole one hangs a space higher
pub(super) fn rest_position(lines: LineGroup, placed: &PlacedEvent) -> i32 {
    if placed.event.again_sign().is_some() {
        return 0;
    }
    if let Some(place) = placed.event.rest_place() {
        // The signs for several bars stand there, and the whole one among them hangs from the line
        // over that, as the one for a single bar does
        let is_whole = rest_glyph(&placed.event) == smufl::staff_rest(Duration::Whole);
        let hangs = placed.event.fills_bar() || is_whole;
        return if hangs && placed.event.bar_count() <= 1 {
            place + 2
        } else {
            place
        };
    }
    let mut shape = RestShape::of(rest_glyph(&placed.event));
    if placed.event.bar_count() > 1 {
        if placed.side.is_none() && placed.event.bar_count() <= MOST_BARS_IN_SIGNS {
            // The whole one among its signs hangs from the line that it always does
            return middle_rest(lines, RestShape::Whole) - 2;
        }
        shape = RestShape::Short;
    }
    if let Some(pitch) = placed.event.rest_pitch() {
        let hangs = if shape == RestShape::Whole { 2 } else { 0 };
        let position = if placed.reading.is_rhythmic() {
            from_middle(placed.reading, pitch)
        } else {
            staff_position(placed.reading, pitch) - lines.middle_position()
        };
        return position + hangs;
    }
    match placed.side {
        Some(side) => voice_rest(lines, shape, side),
        None => middle_rest(lines, shape),
    }
}

/// How a rest is on the lines of its staff
#[derive(Clone, Copy, PartialEq, Eq)]
enum RestShape {
    /// It hangs from a line
    Whole,
    /// It lies on a line
    Half,
    /// It is between two lines
    Long,
    /// It can be anywhere
    Short,
}

impl RestShape {
    fn of(glyph: char) -> RestShape {
        if glyph == smufl::staff_rest(Duration::Whole) {
            RestShape::Whole
        } else if glyph == smufl::staff_rest(Duration::Half) {
            RestShape::Half
        } else if glyph == smufl::staff_rest(Duration::DoubleWhole)
            || glyph == smufl::staff_rest(Duration::Longa)
        {
            RestShape::Long
        } else {
            RestShape::Short
        }
    }
}

/// Where a rest of the only voice is: on the middle line, or on those around the middle where no
/// line is there
fn middle_rest(lines: LineGroup, shape: RestShape) -> i32 {
    let has_middle_line = lines.middle_position() % 2 == 0;
    match shape {
        RestShape::Short => 0,
        // All of these are at the only line
        RestShape::Long if lines.count == 1 => -2,
        RestShape::Whole | RestShape::Half if lines.count == 1 => 0,
        RestShape::Whole if has_middle_line => 2,
        RestShape::Whole => 1,
        RestShape::Half | RestShape::Long if has_middle_line => 0,
        RestShape::Half | RestShape::Long => -1,
    }
}

/// Where a rest of one of several voices is: a long one is on the outer line of its side, or beyond
/// that where so few lines leave no room for those of both sides
fn voice_rest(lines: LineGroup, shape: RestShape, side: Side) -> i32 {
    let toward = if side == Side::Above { 1 } else { -1 };
    if shape == RestShape::Short {
        return toward * VOICE_REST;
    }
    let hangs_above = shape == RestShape::Whole && side == Side::Above;
    let position = match lines.count {
        2 if hangs_above => 5,
        2 if shape != RestShape::Whole && side == Side::Below => 5,
        2 => 1,
        3 if hangs_above => 6,
        3 => 2,
        4 => 3,
        _ => VOICE_REST,
    };
    toward * position
}

/// Where a long rest needs short lines of its own, as it touches none of the staff: one that a
/// whole rest hangs from or a half rest lies on, two around a double whole one,
/// and three for a longa
fn rest_lines(lines: LineGroup, glyph: char, position: i32) -> Vec<i32> {
    let touched = if glyph == smufl::staff_rest(Duration::DoubleWhole) {
        vec![position, position + 2]
    } else if glyph == smufl::staff_rest(Duration::Longa) {
        vec![position - 2, position, position + 2]
    } else if glyph == smufl::staff_rest(Duration::Whole)
        || glyph == smufl::staff_rest(Duration::Half)
    {
        vec![position]
    } else {
        Vec::new()
    };
    for &each in &touched {
        if (each + lines.middle_position()) % 2 == 0 && each.abs() <= lines.middle_position() {
            return Vec::new();
        }
    }
    touched
}

pub(super) fn rest_y(lines: LineGroup, layout: &Layout, at: Spot) -> f32 {
    lines.y(at.staff, lines.middle_position() + layout.rest_position)
}
