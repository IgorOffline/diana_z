//! Notes, chords and rests: their glyphs, stems, ledger lines, dots and ties

use diana_music::{Duration, Length, Pitch};

use super::beam::{
    BeamedNote, STEM_FROM_HEAD, STEM_THICKNESS, beam_group, extra_stem, stem_length,
};
use super::canvas::Canvas;
use super::event_box::EventBox;
use super::layout::{Head, Layout};
use super::line::Lines;
use super::{Part, System};
use crate::smufl::AUGMENTATION_DOT;
use crate::{Engraver, smufl};

/// Between a head or rest and its first dot, in staff spaces
const DOT_GAP: f32 = 0.3;
/// From one dot to the next
const DOT_ADVANCE: f32 = 0.5;
/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;
/// The same in a chord, where the ties go between the heads and not over them
const CHORD_TIE_FROM_HEAD: f32 = 0.2;
/// Between a chord and its ties, in staff spaces
const CHORD_TIE_GAP: f32 = 0.15;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;
/// The second half in front of a chord, short enough to stay clear of the key signature
const CHORD_HALF_TIE: f32 = 1.2;

/// Where a tie begins, waiting for the note that it holds on to
#[derive(Clone, Copy)]
pub(super) struct TieStart {
    pitch: Pitch,
    /// The staff position of its head
    position: i32,
    /// Over the head, or after the dots
    over_x: f32,
    /// To the right of everything, for a tie from or to a chord
    beside_x: f32,
    y: f32,
    stem_up: bool,
    /// Which way it curves; None when its note is not in a chord, so the stems decide
    above: Option<bool>,
    system: usize,
}

/// Where a note or rest goes
#[derive(Clone, Copy)]
pub(super) struct Spot {
    pub(super) x: f32,
    pub(super) staff: f32,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// Draws one note, chord or rest with its dots, and the ties that end or start at it;
    /// returns how far it reaches to the right of `at.x`
    pub(super) fn event(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        part: &mut Part,
    ) -> Option<f32> {
        if layout.heads.is_empty() {
            let length = layout.placed.event.length();
            let width = self.rest(canvas, system.lines, length, at)?;
            let rest = self.outline(smufl::staff_rest(length.duration))?;
            let mut event_box = EventBox::new(system.lines, layout, at, rest.bounds.x_max);
            let y = rest_y(system.lines, length, at);
            event_box.include(y + rest.bounds.y_min);
            event_box.include(y + rest.bounds.y_max);
            part.boxes.push(event_box);
            return Some(width);
        }
        self.note(canvas, system, layout, at, part)
    }

    /// A note, or a chord on one stem
    fn note(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        part: &mut Part,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let length = layout.placed.event.length();
        let mut signs_left = at.x;
        let mut signs_high = f32::NEG_INFINITY;
        for sign in &layout.signs {
            let y = lines.y(at.staff, sign.position);
            canvas.glyph(self, sign.glyph, at.x + sign.x, y)?;
            signs_left = signs_left.min(at.x + sign.x);
            signs_high = signs_high.max(y + self.outline(sign.glyph)?.bounds.y_max);
        }

        let head = self.width(smufl::notehead(length.duration))?;
        let mut left = 0.0_f32;
        let mut right = 0.0_f32;
        for each in &layout.heads {
            left = left.min(each.x);
            right = right.max(each.x + head);
            ledger_lines(canvas, lines, at.x + each.x, at.staff, each.position, head);
        }
        let mut event_box = EventBox::new(lines, layout, at, head);
        event_box.signs_left = signs_left;
        event_box.signs_high = signs_high;
        if let Some(reach) = self.articulations(canvas, lines, layout, at, head)? {
            event_box.include(reach);
        }
        part.boxes.push(event_box);
        let mut width = right.max(self.heads_and_stem(canvas, lines, layout, at, part)?);

        // The next ties start after the dots, or at the heads when there are none
        let mut over_x = at.x + 0.75 * head;
        let mut beside_x = at.x + right + CHORD_TIE_GAP * space;
        if length.dots > 0 {
            let dot_x = at.x + right + DOT_GAP * space;
            let mut end = dot_x;
            for position in dot_positions(&layout.heads) {
                let y = lines.y(at.staff, position);
                end = self.dots(canvas, length, dot_x, y, space)?;
            }
            width = width.max(end - at.x);
            over_x = end;
            beside_x = end;
        }

        let is_chord = layout.heads.len() > 1;
        for (index, each) in layout.heads.iter().enumerate() {
            // The ties of a chord's upper half curve up, and those of its lower half down
            let above = is_chord.then_some(2 * index >= layout.heads.len());
            let end = TieEnd {
                position: each.position,
                over_x: at.x + 0.25 * head,
                beside_x: at.x + left - CHORD_TIE_GAP * space,
                y: lines.y(at.staff, each.position),
                stem_up: layout.stem_up,
                above,
            };
            for start in &part.ties {
                if start.pitch == each.pitch {
                    draw_tie(canvas, system, *start, end);
                }
            }
        }
        part.ties.clear();
        if layout.placed.event.is_tied() {
            for (index, each) in layout.heads.iter().enumerate() {
                part.ties.push(TieStart {
                    pitch: each.pitch,
                    position: each.position,
                    over_x,
                    beside_x,
                    y: lines.y(at.staff, each.position),
                    stem_up: layout.stem_up,
                    above: is_chord.then_some(2 * index >= layout.heads.len()),
                    system: system.index,
                });
            }
        }
        Some(width)
    }

    /// Returns how far they reach to the right of `at.x`
    ///
    /// A beamed note waits in the part until the last of its group draws the stems and beams
    fn heads_and_stem(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        layout: &Layout,
        at: Spot,
        part: &mut Part,
    ) -> Option<f32> {
        let duration = layout.placed.event.length().duration;
        if layout.heads.len() == 1 && layout.placed.beam.is_none() {
            // A single glyph has the head, the stem and the flag
            let note = smufl::staff_note(duration, layout.stem_up);
            let y = lines.y(at.staff, layout.heads[0].position);
            return canvas.glyph(self, note, at.x, y);
        }

        let notehead = smufl::notehead(duration);
        for each in &layout.heads {
            let y = lines.y(at.staff, each.position);
            canvas.glyph(self, notehead, at.x + each.x, y)?;
        }
        if duration == Duration::Whole {
            return Some(0.0);
        }
        let stem = stem(
            lines,
            layout,
            at,
            self.width(notehead)?,
            part.boxes.len() - 1,
        );
        let role = match layout.placed.beam {
            Some(role) => role,
            None => return self.chord_stem(canvas, lines, layout, at, stem),
        };
        part.beam.push(stem);
        if role.last {
            let ends = beam_group(canvas, lines, at.staff, &part.beam, role.stem_up);
            for (note, end) in part.beam.iter().zip(ends) {
                part.boxes[note.event_box].include(end);
            }
            part.beam.clear();
        }
        Some(0.0)
    }

    /// The stem of a chord without a beam, and its flag; returns how far they reach
    fn chord_stem(
        &self,
        canvas: &mut Canvas,
        lines: Lines,
        layout: &Layout,
        at: Spot,
        stem: BeamedNote,
    ) -> Option<f32> {
        // Like a beamed one, it reaches the middle line at least
        let middle = at.staff + lines.height() / 2.0;
        let length = stem_length(stem.beams) * lines.space;
        let end = if layout.stem_up {
            (stem.stem_y + length).max(middle)
        } else {
            (stem.stem_y - length).min(middle)
        };
        let thickness = STEM_THICKNESS * lines.space;
        canvas.rect(
            stem.stem_x,
            stem.from_y.min(end),
            thickness,
            (end - stem.from_y).abs(),
        );
        let mut reach = thickness;
        let duration = layout.placed.event.length().duration;
        if let Some(flag) = smufl::flag(duration, layout.stem_up) {
            // The font has the flags where a sixteenth's stem ends, and the third and fourth beyond
            let extra = extra_stem(stem.beams) * lines.space;
            let flag_y = if layout.stem_up {
                end - extra
            } else {
                end + extra
            };
            reach = canvas.glyph(self, flag, stem.stem_x, flag_y)?;
        }
        Some(stem.stem_x + reach - at.x)
    }

    fn rest(&self, canvas: &mut Canvas, lines: Lines, length: Length, at: Spot) -> Option<f32> {
        let space = lines.space;
        let y = rest_y(lines, length, at);
        let width = canvas.glyph(self, smufl::staff_rest(length.duration), at.x, y)?;
        if length.dots == 0 {
            return Some(width);
        }
        let dot_x = at.x + width + DOT_GAP * space;
        // Next to the highest hook, which a thirty-second and a 64th have a space higher
        let dot_space = if length.duration.beams() > 2 {
            1.5
        } else {
            0.5
        };
        let dot_y = at.staff + lines.height() / 2.0 + dot_space * space;
        let end = self.dots(canvas, length, dot_x, dot_y, space)?;
        Some(width.max(end - at.x))
    }

    /// Draws the length's dots from `x`; returns where the last one ends
    fn dots(&self, canvas: &mut Canvas, length: Length, x: f32, y: f32, space: f32) -> Option<f32> {
        let mut end = x;
        for dot in 0..length.dots {
            let dot_x = x + dot as f32 * DOT_ADVANCE * space;
            end = dot_x + canvas.glyph(self, AUGMENTATION_DOT, dot_x, y)?;
        }
        Some(end)
    }
}

/// The height that a rest is drawn at: a whole one hangs from the line above the middle, and the
/// others are centered on it
fn rest_y(lines: Lines, length: Length, at: Spot) -> f32 {
    let middle = at.staff + lines.height() / 2.0;
    if length.duration == Duration::Whole {
        middle + lines.space
    } else {
        middle
    }
}

/// Where the stem of a beamed note or a chord starts; `head` is how wide its heads are,
/// and `event_box` the index of its box in the part
fn stem(lines: Lines, layout: &Layout, at: Spot, head: f32, event_box: usize) -> BeamedNote {
    let lowest = lines.y(at.staff, layout.heads[0].position);
    let highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
    let from_head = STEM_FROM_HEAD * lines.space;
    let beams = layout.placed.event.length().duration.beams();
    let points_back = match layout.placed.beam {
        Some(role) => role.points_back,
        None => false,
    };
    if layout.stem_up {
        BeamedNote {
            stem_x: at.x + head - STEM_THICKNESS * lines.space,
            from_y: lowest + from_head,
            stem_y: highest + from_head,
            beams,
            points_back,
            event_box,
        }
    } else {
        BeamedNote {
            stem_x: at.x,
            from_y: highest - from_head,
            stem_y: lowest - from_head,
            beams,
            points_back,
            event_box,
        }
    }
}

/// The spaces of the staff that the heads' dots go in, from the highest down
///
/// The dot of a note on a line goes in the space above it, and when another note's dot is
/// there already, in the next free space below
fn dot_positions(heads: &[Head]) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in heads.iter().rev() {
        let is_on_line = head.position % 2 == 0;
        let mut position = if is_on_line {
            head.position + 1
        } else {
            head.position
        };
        while positions.contains(&position) {
            position -= 2;
        }
        positions.push(position);
    }
    positions
}

/// The short lines that lead to a head at `x` above or below the staff
fn ledger_lines(canvas: &mut Canvas, lines: Lines, x: f32, staff: f32, position: i32, head: f32) {
    // The first line above the staff, and the first one below it
    for ledger in lines.top_position() + 2..=position {
        ledger_line(canvas, lines, x, staff, ledger, head);
    }
    for ledger in position..=-2 {
        ledger_line(canvas, lines, x, staff, ledger, head);
    }
}

fn ledger_line(canvas: &mut Canvas, lines: Lines, x: f32, staff: f32, ledger: i32, head: f32) {
    // Lines are at the even positions, and spaces at the odd ones
    if ledger % 2 != 0 {
        return;
    }
    let space = lines.space;
    canvas.line(
        x - 0.4 * space,
        x + head + 0.4 * space,
        lines.y(staff, ledger),
        lines.thickness,
    );
}

/// Where a tie can end; its fields mean what they do in [`TieStart`], but on the left
#[derive(Clone, Copy)]
struct TieEnd {
    position: i32,
    over_x: f32,
    beside_x: f32,
    y: f32,
    stem_up: bool,
    above: Option<bool>,
}

fn draw_tie(canvas: &mut Canvas, system: &System, start: TieStart, end: TieEnd) {
    let space = system.lines.space;
    let is_beside = start.above.is_some() || end.above.is_some();
    let above = match (start.above, end.above) {
        (Some(above), _) => above,
        (None, Some(above)) => above,
        // The clef changes in between: it curves away from the first stem
        (None, None) if start.position != end.position => !start.stem_up,
        // It curves away from the stems: below when both notes' stems are up, above otherwise
        (None, None) => !(start.stem_up && end.stem_up),
    };
    let distance = if is_beside {
        CHORD_TIE_FROM_HEAD
    } else {
        TIE_FROM_HEAD
    };
    let from_head = if above { distance } else { -distance } * space;
    let from_x = if is_beside {
        start.beside_x
    } else {
        start.over_x
    };
    let to_x = if is_beside { end.beside_x } else { end.over_x };
    let from_y = start.y + from_head;
    if start.system == system.index {
        canvas.tie(from_x, to_x, from_y, space, above);
    } else {
        let to_y = end.y + from_head;
        canvas.tie(from_x, from_x + HALF_TIE * space, from_y, space, above);
        let half = if is_beside { CHORD_HALF_TIE } else { HALF_TIE };
        canvas.tie(to_x - half * space, to_x, to_y, space, above);
    }
}
