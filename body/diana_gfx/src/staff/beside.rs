//! Fingers, numbers of strings and the letters of fingers that pluck, where they are beside the
//! heads of a chord, each at the height of its own one as far as there is room

use diana_music::{Event, HeadSide, Omission, Sign, THUMB};

use super::canvas::Canvas;
use super::ink::Ink;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::note::Spot;
use super::outer_mark::{OuterMark, is_finger};
use super::size::{finger_scale, scale_of};
use crate::{Engraver, smufl};

/// All in staff spaces: between the heads and a sign, and one sign and the next
const GAP: f32 = 0.35;
const SIGN_GAP: f32 = 0.25;
/// Between two in a column
const COLUMN_GAP: f32 = 0.2;
/// How far the letter of a finger reaches over and under its middle, in staff positions
const HALF_LETTER: f32 = 1.0;

struct BesideSign {
    mark: OuterMark,
    /// Of its middle: a staff position, or between two
    position: f32,
    /// How far it reaches over and under that
    half: f32,
    /// Those with the same number are right over each other
    column: usize,
    /// How far it is from the column of its heads, on its side
    x: f32,
    width: f32,
    /// How large it is next to the other signs of its note
    scale: f32,
}

/// The signs on one side of a note or chord, all from its column
pub(super) struct BesideGroup {
    side: HeadSide,
    signs: Vec<BesideSign>,
    scale: f32,
    ink: Ink,
    /// Where the first of them may start
    start: f32,
    /// How far they and the gap after them reach on their side: 0 without any
    pub(super) end: f32,
}

impl BesideGroup {
    /// Puts each column of signs as near to the heads as it can, but after `start` and beside those
    /// that are `placed`, which are from the column `x` in front of this one
    fn place(&mut self, space: f32, x: f32, start: f32, placed: &mut Vec<BesideSign>) {
        self.end = 0.0;
        for column in self
            .signs
            .chunk_by_mut(|one, other| one.column == other.column)
        {
            let mut left = x + start;
            while let Some(end) = end_of_touched(column, left, placed) {
                left = end + SIGN_GAP * space;
            }
            for sign in column {
                sign.x = left - x;
                self.end = self.end.max(sign.x + sign.width + GAP * space);
                placed.push(BesideSign { x: left, ..*sign });
            }
        }
    }

    pub(super) fn move_away(&mut self, distance: f32) {
        if self.signs.is_empty() {
            return;
        }
        for sign in &mut self.signs {
            sign.x += distance;
        }
        self.end += distance;
    }
}

/// Where a sign ends that this column would touch from `left` on; None when it touches none
fn end_of_touched(column: &[BesideSign], left: f32, placed: &[BesideSign]) -> Option<f32> {
    for sign in column {
        for other in placed {
            let is_as_high = (other.position - sign.position).abs() < other.half + sign.half;
            let end = other.x + other.width;
            if is_as_high && other.x < left + sign.width && end > left {
                return Some(end);
            }
        }
    }
    None
}

/// Moves these positions up from the lowest, as little as keeps each `apart` from the last
fn spread(signs: &mut [BesideSign], apart: f32) {
    // Those that would touch move as one, with their middle where it was: where the first one
    // would be, and how many there are
    let mut blocks: Vec<(f32, usize)> = Vec::new();
    for (index, sign) in signs.iter().enumerate() {
        let mut block = (sign.position - index as f32 * apart, 1);
        while let Some(&(before, count)) = blocks.last() {
            if before <= block.0 {
                break;
            }
            blocks.pop();
            let all = count + block.1;
            let sum = before * count as f32 + block.0 * block.1 as f32;
            block = (sum / all as f32, all);
        }
        blocks.push(block);
    }
    let mut index = 0;
    for (first, count) in blocks {
        for _ in 0..count {
            signs[index].position = first + index as f32 * apart;
            index += 1;
        }
    }
}

/// How high a staff space is, in staff positions
fn positions_in(lines: LineGroup, height: f32) -> f32 {
    height / (lines.y(0.0, 1) - lines.y(0.0, 0))
}

fn position_of(event: &Event, heads: &[Head], note: usize) -> Option<f32> {
    let pitch = event.pitches()[note];
    let head = heads.iter().find(|head| head.pitch == pitch)?;
    Some(head.position as f32)
}

impl Engraver {
    /// Those of this event on one side of its heads, which reach `heads_end` that way with all that
    /// belongs to them: the fingers are nearest to them, and the strings farthest away;
    /// None when the font has no such sign
    pub(super) fn beside(
        &self,
        lines: LineGroup,
        event: &Event,
        heads: &[Head],
        side: HeadSide,
        heads_end: f32,
    ) -> Option<BesideGroup> {
        let mut fingers: Vec<(usize, OuterMark)> = Vec::new();
        for each in event.note_fingers() {
            if event.head_side(Sign::NoteFinger(each.note)) == Some(side) {
                let mark = match each.finger {
                    THUMB => OuterMark::Thumb,
                    finger => OuterMark::Finger(smufl::finger(finger)),
                };
                fingers.push((each.note, mark));
            }
        }
        let mut plucks: Vec<(usize, OuterMark)> = Vec::new();
        for each in event.note_plucks() {
            let sign = Sign::NotePluck(each.note);
            let own_side = match event.head_side(sign) {
                // They are after their notes unless the music says otherwise
                None if event.side(sign).is_none() => Some(HeadSide::Right),
                own_side => own_side,
            };
            if own_side == Some(side) {
                plucks.push((each.note, OuterMark::Pluck(each.finger)));
            }
        }
        let mut strings: Vec<(usize, OuterMark)> = Vec::new();
        for each in event.note_strings() {
            if event.head_side(Sign::NoteString(each.note)) == Some(side) {
                strings.push((each.note, OuterMark::StringNumber(each.string)));
            }
        }

        let scale = scale_of(event);
        let mut signs: Vec<BesideSign> = Vec::new();
        let mut columns = 0;
        for (kind, is_spread) in [(fingers, true), (plucks, false), (strings, true)] {
            let mut column: Vec<BesideSign> = Vec::new();
            let mut highest = 0.0_f32;
            for (note, mark) in kind {
                let Some(position) = position_of(event, heads, note) else {
                    continue;
                };
                let own_scale = if is_finger(mark) {
                    finger_scale(event)
                } else {
                    1.0
                };
                let scale = scale * own_scale;
                let (width, height) = self.mark_size(lines.space, mark)?;
                let height = scale * height + COLUMN_GAP * lines.space;
                highest = highest.max(positions_in(lines, height));
                // Letters do not keep each other in one column
                columns += if column.is_empty() || !is_spread {
                    1
                } else {
                    0
                };
                column.push(BesideSign {
                    mark,
                    column: columns,
                    position,
                    half: HALF_LETTER,
                    x: 0.0,
                    width: scale * width,
                    scale: own_scale,
                });
            }
            column.sort_by(|one, other| one.position.total_cmp(&other.position));
            if is_spread {
                spread(&mut column, highest);
                for sign in &mut column {
                    // So that rounding does not make two of them touch
                    sign.half = 0.49 * highest;
                }
            }
            signs.extend(column);
        }
        let start = heads_end + GAP * lines.space;
        let mut group = BesideGroup {
            side,
            signs,
            scale,
            ink: Ink::of(event, Omission::Fingering),
            start,
            end: 0.0,
        };
        group.place(lines.space, 0.0, start, &mut Vec::new());
        Some(group)
    }

    /// Puts what is after the heads and dots of all voices after those of all of them
    pub(super) fn place_shared_after(
        &self,
        lines: LineGroup,
        notes: &mut [&mut Layout],
    ) -> Option<()> {
        let mut heads_end = 0.0_f32;
        for note in notes.iter() {
            let dots_end = self.dots_end(lines, &note.placed.event, note.dots_left);
            heads_end = heads_end.max(note.x + dots_end.unwrap_or(note.dots_left));
        }
        let mut placed: Vec<BesideSign> = Vec::new();
        for note in notes {
            let start = note.after.start.max(heads_end + GAP * lines.space - note.x);
            let end = note.after.end;
            note.after.place(lines.space, note.x, start, &mut placed);
            // What is after them moves with them
            note.marks_end += note.after.end - end;
        }
        Some(())
    }

    /// Draws those of a note at `at`, `scale` times as large for a grace note; those in front of it
    /// are from `at` too. Returns how far to the left and how high they reach, None without any
    pub(super) fn draw_beside(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        group: &BesideGroup,
        at: Spot,
        scale: f32,
    ) -> Option<Option<(f32, f32)>> {
        let small = scale * group.scale;
        let mut reach: Option<(f32, f32)> = None;
        for sign in &group.signs {
            let left = match group.side {
                HeadSide::Left => at.x - scale * (sign.x + sign.width),
                HeadSide::Right => at.x + scale * sign.x,
            };
            let step = lines.y(at.staff, 1) - lines.y(at.staff, 0);
            let y = lines.y(at.staff, 0) + sign.position * step;
            let small = small * sign.scale;
            let height = small * self.mark_size(lines.space, sign.mark)?.1;
            if let OuterMark::Pluck(finger) = sign.mark {
                self.pluck_beside(canvas, small * lines.space, finger, (left, y))?;
            } else {
                if matches!(sign.mark, OuterMark::Finger(_) | OuterMark::Thumb) {
                    canvas.dip(group.ink);
                }
                let corner = (left, y - height / 2.0);
                self.outer_mark(canvas, lines.space, small, sign.mark, corner)?;
                canvas.hide(false);
            }
            let (far, high) = reach.unwrap_or((left, y));
            reach = Some((far.min(left), high.max(y + height / 2.0)));
        }
        Some(reach)
    }
}

/// Puts what is in front of the notes in one column, whose accidentals reach as far to the left as
/// each number says, in front of those of all of them; the numbers become how far all of it reaches
pub(super) fn place_shared_before(lines: LineGroup, mut groups: Vec<(&mut BesideGroup, &mut f32)>) {
    let mut reach = 0.0_f32;
    let mut is_empty = true;
    for (group, own) in &groups {
        reach = reach.max(**own);
        is_empty &= group.signs.is_empty();
    }
    if is_empty {
        return;
    }
    let start = reach + GAP * lines.space;
    let mut placed: Vec<BesideSign> = Vec::new();
    for (group, _) in &mut groups {
        group.place(lines.space, 0.0, start, &mut placed);
        reach = reach.max(group.end);
    }
    for (_, own) in groups {
        *own = reach;
    }
}
