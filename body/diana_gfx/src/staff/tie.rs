//! Ties: the curves that hold a note on into the next one with the same pitch

use super::ink::Ink;
use diana_music::{CurveStyle, Event, Pitch, Side};

use super::System;
use super::canvas::Canvas;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::note::Spot;

/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;
/// The same in a chord, where the ties go between the heads and not over them
const CHORD_TIE_FROM_HEAD: f32 = 0.2;
pub(super) const CHORD_TIE_GAP: f32 = 0.15;

/// How far the outermost ties of a chord start over or under their heads, at least
const OUTER_TIE_FROM_HEAD: f32 = 0.7;
/// Between such a tie and the staff line that it starts past
const TIE_FROM_LINE: f32 = 0.23;
/// Where on its head such a tie starts, as a part of its width, and how far past a stem there
const OUTER_TIE_ON_HEAD: f32 = 0.65;
const TIE_PAST_STEM: f32 = 0.3;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;
/// The second half in front of a chord, short enough to stay clear of the key signature
const CHORD_HALF_TIE: f32 = 1.2;

pub(super) const OPEN_TIE: f32 = 1.2;
pub(super) const OPEN_TIE_ROOM: f32 = OPEN_TIE + 2.0 * CHORD_TIE_GAP;

/// A head of a chord as the ties over and under the chord see it
#[derive(Clone, Copy)]
pub(super) struct TieHead {
    left: f32,
    right: f32,
    /// The height of the staff's lowest line and of its highest one
    staff: (f32, f32),
    /// None without a stem
    stem_up: Option<bool>,
    is_stem_right: bool,
    is_lowest: bool,
    is_highest: bool,
}

impl TieHead {
    /// That of the head at this index in a chord that starts at `x`, whose heads are as wide as
    /// `width`
    pub(super) fn of(
        layout: &Layout,
        index: usize,
        at: Spot,
        width: f32,
        lines: LineGroup,
    ) -> TieHead {
        let head = &layout.heads[index];
        let has_stem = layout.placed.event.length().duration.has_stem();
        // One that is on the other side of the stem has it at its other end
        let is_stem_right = layout.stem_up == (head.x == 0.0);
        TieHead {
            left: at.x + head.x,
            right: at.x + head.x + width,
            staff: (at.staff, at.staff + lines.height()),
            stem_up: has_stem.then_some(layout.stem_up),
            is_stem_right,
            is_lowest: index == 0,
            is_highest: index + 1 == layout.heads.len(),
        }
    }

    /// Whether nothing of its chord is over it, or under it
    fn is_outer(&self, above: bool) -> bool {
        if above {
            self.is_highest
        } else {
            self.is_lowest
        }
    }

    /// Where a tie over or under it starts: past its stem when that is there
    fn start(&self, above: bool, space: f32) -> f32 {
        if self.stem_up == Some(above) && self.is_stem_right {
            return self.right + TIE_PAST_STEM * space;
        }
        self.left + OUTER_TIE_ON_HEAD * (self.right - self.left)
    }

    /// The same where one ends
    fn end(&self, above: bool, space: f32) -> f32 {
        if self.stem_up == Some(above) && !self.is_stem_right {
            return self.left - TIE_PAST_STEM * space;
        }
        self.left + (1.0 - OUTER_TIE_ON_HEAD) * (self.right - self.left)
    }
}

/// How high the tie over or under a head at `y` starts: not on a line of the staff, but past it;
/// None in the outermost spaces of the staff, where there is no room between the head and the line
fn outer_tie_y(head: &TieHead, y: f32, above: bool, space: f32) -> Option<f32> {
    let (low, high) = head.staff;
    // Counted from the side where the tie goes, in staff spaces
    let to_edge = if above { high - y } else { y - low } / space;
    if (0.25..0.75).contains(&to_edge) {
        return None;
    }
    let mut from_head = OUTER_TIE_FROM_HEAD;
    // From the first line that is far enough from the head to the edge
    let line = (to_edge - from_head + TIE_FROM_LINE).floor();
    if line >= 0.0 && line * space <= high - low {
        from_head = to_edge - line + TIE_FROM_LINE;
    }
    Some(if above {
        y + from_head * space
    } else {
        y - from_head * space
    })
}

/// Where a tie begins, waiting for the note that it holds on to
#[derive(Clone, Copy)]
pub(super) struct TieStart {
    pub(super) pitch: Pitch,
    pub(super) position: i32,
    pub(super) over_x: f32,
    pub(super) beside_x: f32,
    /// Past the stem of a small note, for one on the side of the stem; None for others
    pub(super) past_stem_x: Option<f32>,
    pub(super) y: f32,
    /// How much farther its head reaches up and down than others, in staff spaces
    pub(super) taller: f32,
    pub(super) stem_up: bool,
    /// Whether its head is above the middle line, which decides when the stems go different ways
    pub(super) is_high: bool,
    pub(super) ink: Ink,
    /// Whether its note is in a chord, where ties go beside the heads and not over them
    pub(super) in_chord: bool,
    /// None when its tie always goes beside the head
    pub(super) head: Option<TieHead>,
    /// That of one of several voices, which decides before all else
    pub(super) side: Option<Side>,
    pub(super) style: CurveStyle,
    pub(super) system: usize,
}

/// A small note as its ties see it
pub(super) struct SmallTieNote<'a> {
    pub(super) event: &'a Event,
    pub(super) heads: &'a [Head],
    pub(super) stem_up: bool,
    pub(super) x: f32,
    /// The lines and the height of its staff
    pub(super) lines: LineGroup,
    pub(super) staff: f32,
    /// How wide one of its heads is, and how far they and the dots reach to the right of `x`
    pub(super) head: f32,
    pub(super) right: f32,
}

/// Draws the ties that end at this small note, and puts those that start there in their place
pub(super) fn small_ties(
    canvas: &mut Canvas,
    system: &System,
    note: &SmallTieNote,
    ties: &mut Vec<TieStart>,
) {
    let gap = CHORD_TIE_GAP * system.lines.space;
    let in_chord = note.heads.len() > 1;
    let mut ends: Vec<TieEnd> = Vec::new();
    let mut next: Vec<TieStart> = Vec::new();
    for each in note.heads {
        let y = note.lines.y(note.staff, each.position);
        ends.push(TieEnd {
            pitch: each.pitch,
            position: each.position,
            over_x: note.x + 0.25 * note.head,
            beside_x: note.x - gap,
            before_signs_x: None,
            y,
            taller: 0.0,
            stem_up: note.stem_up,
            in_chord,
            head: None,
        });
        if note.event.ties(each.pitch) {
            next.push(TieStart {
                pitch: each.pitch,
                position: each.position,
                over_x: note.x + 0.75 * note.head,
                beside_x: note.x + note.right + gap,
                past_stem_x: note.stem_up.then_some(note.x + note.right + gap),
                y,
                taller: 0.0,
                stem_up: note.stem_up,
                is_high: is_high(note.lines, note.staff, each.position),
                ink: Ink::PLAIN,
                in_chord,
                head: None,
                side: note.event.side(diana_music::Sign::Tie),
                style: note.event.curve_style(diana_music::Sign::Tie),
                system: system.index,
            });
        }
    }
    draw_ties(canvas, system, ties, &ends);
    *ties = next;
}

/// Where a tie can end; its fields mean what they do in [`TieStart`], but on the left
#[derive(Clone, Copy)]
pub(super) struct TieEnd {
    pub(super) pitch: Pitch,
    pub(super) position: i32,
    pub(super) over_x: f32,
    pub(super) beside_x: f32,
    /// To the left of the accidentals, for the second half of a broken tie; None without any
    pub(super) before_signs_x: Option<f32>,
    pub(super) y: f32,
    pub(super) taller: f32,
    pub(super) stem_up: bool,
    pub(super) in_chord: bool,
    pub(super) head: Option<TieHead>,
}

/// A tie that is drawn, from its start to its end
struct TiePair {
    start: TieStart,
    end: TieEnd,
}

/// The open ties of a chord's upper half curve up, and those of its lower half down; None for a
/// single note, as its stem decides
fn chord_tie_above(count: usize, index: usize) -> Option<bool> {
    (count > 1).then_some(2 * index >= count)
}

/// Which way a tie between chords curves, by its place among the `count` ties that are drawn
/// there, counted from the lowest: the lower half down, the upper half up, and the middle one of
/// an odd number away from the stems, as a lone tie of a chord does too
fn column_above(index: usize, count: usize, pair: &TiePair) -> bool {
    if 2 * index + 1 == count {
        return away_from_stems(&pair.start, &pair.end);
    }
    2 * index >= count
}

/// Whether a tie that its stems decide curves up: not when both stems are up, but when both are
/// down; when they go different ways, only above the middle line
fn away_from_stems(start: &TieStart, end: &TieEnd) -> bool {
    if start.stem_up == end.stem_up {
        return !start.stem_up;
    }
    start.is_high
}

/// Whether a head at this position is above the middle line of its staff
pub(super) fn is_high(lines: LineGroup, staff: f32, position: i32) -> bool {
    let middle = staff + lines.height() / 2.0;
    lines.y(staff, position) > middle + lines.space / 4.0
}

/// Draws each tie from `starts` that has an end of the same pitch; `ends` go from the lowest head
/// up
pub(super) fn draw_ties(
    canvas: &mut Canvas,
    system: &System,
    starts: &[TieStart],
    ends: &[TieEnd],
) {
    let mut pairs: Vec<TiePair> = Vec::new();
    for &end in ends {
        for &start in starts {
            if start.pitch == end.pitch {
                pairs.push(TiePair { start, end });
            }
        }
    }
    let count = pairs.len();
    for (index, pair) in pairs.iter().enumerate() {
        let above = if pair.start.in_chord || pair.end.in_chord {
            Some(column_above(index, count, pair))
        } else {
            None
        };
        canvas.dip(pair.start.ink);
        draw_tie(canvas, system, pair.start, pair.end, above);
        canvas.hide(false);
    }
}

/// A short tie at each of these heads, all from this x, that has no other note at its other end;
/// returns the highest that one reaches
///
/// They curve like those between chords, and the heads without one do not count. Only a single one
/// of a note without a stem, or the middle one of several, is up when above the middle line
pub(super) fn open_ties(
    canvas: &mut Canvas,
    lines: LineGroup,
    layout: &Layout,
    heads: &[&Head],
    at: Spot,
    from_x: f32,
) -> f32 {
    let space = lines.space;
    let mut high = f32::NEG_INFINITY;
    for (index, head) in heads.iter().enumerate() {
        let above = match layout.placed.side {
            Some(side) => side == Side::Above,
            None => {
                let has_stem = layout.placed.event.length().duration.has_stem();
                let is_middle = 2 * index + 1 == heads.len();
                if is_middle && (heads.len() > 1 || !has_stem) {
                    is_high(lines, at.staff, head.position)
                } else {
                    chord_tie_above(heads.len(), index).unwrap_or(!layout.stem_up)
                }
            }
        };
        let from_head = if above {
            CHORD_TIE_FROM_HEAD
        } else {
            -CHORD_TIE_FROM_HEAD
        };
        let y = lines.y(at.staff, head.position) + from_head * space;
        let to_x = from_x + OPEN_TIE * space;
        // These are solid in every style
        canvas.tie(from_x, to_x, y, space, above, CurveStyle::Solid);
        high = high.max(y + space / 2.0);
    }
    high
}

/// `above` is which way it curves between chords; None between single notes, as their stems decide
fn draw_tie(
    canvas: &mut Canvas,
    system: &System,
    start: TieStart,
    end: TieEnd,
    above: Option<bool>,
) {
    let space = system.lines.space;
    let is_beside = start.in_chord || end.in_chord;
    let above = match above {
        _ if start.side.is_some() => start.side == Some(Side::Above),
        Some(above) => above,
        None if start.position != end.position => !start.stem_up,
        None => away_from_stems(&start, &end),
    };
    if let (Some(from), Some(to)) = (start.head, end.head)
        && start.system == system.index
        && is_beside
        && start.position == end.position
        && from.is_outer(above)
        && to.is_outer(above)
        && let Some(y) = outer_tie_y(&from, start.y, above, space)
    {
        let (from_x, to_x) = (from.start(above, space), to.end(above, space));
        canvas.tie(from_x, to_x, y, space, above, start.style);
        return;
    }
    let distance = if is_beside {
        CHORD_TIE_FROM_HEAD
    } else {
        TIE_FROM_HEAD
    };
    let distance = if is_beside {
        distance
    } else {
        distance + start.taller.max(end.taller)
    };
    let from_head = if above { distance } else { -distance } * space;
    let from_x = if is_beside {
        start.beside_x
    } else if let (true, Some(past_stem_x)) = (above, start.past_stem_x) {
        past_stem_x
    } else {
        start.over_x
    };
    let to_x = if is_beside { end.beside_x } else { end.over_x };
    let from_y = start.y + from_head;
    if start.system == system.index {
        canvas.tie(from_x, to_x, from_y, space, above, start.style);
    } else {
        canvas.tie(
            from_x,
            from_x + HALF_TIE * space,
            from_y,
            space,
            above,
            start.style,
        );
        canvas.dip(start.ink.without_shape());
        if let Some(to_x) = end.before_signs_x {
            let from_head = if above {
                CHORD_TIE_FROM_HEAD
            } else {
                -CHORD_TIE_FROM_HEAD
            };
            let to_y = end.y + from_head * space;
            canvas.tie(
                to_x - OPEN_TIE * space,
                to_x,
                to_y,
                space,
                above,
                start.style,
            );
            return;
        }
        let to_y = end.y + from_head;
        let half = if is_beside { CHORD_HALF_TIE } else { HALF_TIE };
        canvas.tie(to_x - half * space, to_x, to_y, space, above, start.style);
    }
}
