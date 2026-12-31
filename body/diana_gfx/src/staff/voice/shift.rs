//! Voices shifted aside so that their notes do not touch, and the dots of the notes of several
//! voices

use diana_music::{Duration, Side};

use crate::smufl;
use crate::staff::layout::{Head, Layout, has_line_after};
use crate::staff::merge::Merging;

use super::{
    BESIDE, BEYOND_DOTS, CROSSED_STEMS, CROSSED_STEMS_WITH_DOTS, CROSSED_STEP, STEP_IN_CHORD,
};

/// How far the first voice, whose stem goes up while that of the second one goes down, moves to
/// the right, in widths of the second one's heads, or below 0 how far the second one does, in
/// widths of the first one's; 0 when they do not touch, or when both have the same head at the
/// same height, which they share
pub(super) fn shift(first: &Layout, second: &Layout, merging: Merging) -> f32 {
    let up = positions_at_stem(first);
    let down = positions_at_stem(second);
    let (up_low, up_high) = (up[0], up[up.len() - 1]);
    let (down_low, down_high) = (down[0], down[down.len() - 1]);
    if up_low > down_high + 1 {
        return 0.0;
    }
    let first_length = first.placed.event.length();
    let second_length = second.placed.event.length();
    let hides_dot =
        up_low == down_high + 1 && !is_on_line(up_low) && first_length.dots > second_length.dots;
    let touch = up_low >= down_high
        && !hides_dot
        && (second.heads.len() < 2 || up_low >= second.heads[second.heads.len() - 2].position + 2)
        && (first.heads.len() < 2 || first.heads[1].position >= down_high + 2);

    let has_whole = !first_length.duration.has_stem() || !second_length.duration.has_stem();
    let mut can_share = up_low >= down_low
        && up_high >= down_high
        && !has_whole
        && can_have_same_head(first_length.duration, second_length.duration, merging)
        && (merging.dots || first_length.dots == second_length.dots);
    let mut has_same = false;
    let mut has_step_over = false;
    let mut has_step_under = false;
    for &above in &up {
        for &below in &down {
            has_same |= above == below;
            has_step_over |= above == below + 1;
            has_step_under |= above == below - 1;
        }
        let is_shared = down.contains(&above);
        can_share &= is_shared || above < down_low || above > down_high;
    }
    for above in &first.heads {
        for below in &second.heads {
            can_share &= above.position != below.position || above.shape == below.shape;
        }
    }
    for &below in &down {
        can_share &= up.contains(&below) || below < up_low || below > up_high;
    }
    can_share &= !has_step_over && !has_step_under;
    let is_full = has_same || has_step_over && has_step_under || has_step_under && has_whole;

    if can_share {
        return 0.0;
    }
    let is_near = is_full || has_step_over || has_step_under;
    if is_near && !touch && first_length.dots < second_length.dots {
        return -BEYOND_DOTS;
    }
    let mut toward = if touch { -1.0 } else { 1.0 };
    if is_full && first_length.dots > second_length.dots {
        toward = 1.0;
    }
    if has_step_over && !touch {
        toward * STEP_IN_CHORD
    } else if has_step_under && !touch && !is_full {
        toward * CROSSED_STEP
    } else if is_near {
        toward * BESIDE
    } else if first_length.dots > 0 || second_length.dots > 0 {
        toward * CROSSED_STEMS_WITH_DOTS
    } else {
        toward * CROSSED_STEMS
    }
}

/// Whether one head can be for both; a quarter and a half note would then look the same
fn can_have_same_head(first: Duration, second: Duration, merging: Merging) -> bool {
    if smufl::notehead(first) == smufl::notehead(second) {
        return true;
    }
    merging.heads && first.beams().max(second.beams()) > 0
}

/// Those of the heads that are on the usual side of their stem, from the lowest to the highest
pub(super) fn positions_at_stem(layout: &Layout) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in &layout.heads {
        if head.x == 0.0 {
            positions.push(head.position);
        }
    }
    positions
}

/// The dots of all are to the right of all heads, and no two of them are at the same height, but
/// heads that several voices share also share their dots
pub(super) fn place_dots(notes: &mut [&mut Layout]) {
    let mut right = 0.0_f32;
    for note in notes.iter() {
        right = right.max(note.x + note.dots_left);
    }
    let mut heads: Vec<Vec<i32>> = Vec::new();
    // Next to only one other voice, the lower one may have its dots as if it were alone
    let mut is_over = notes.len() == 2;
    // Such as the head of an eighth note in that of a half note, which moves the eighth note a bit
    let is_in_open_head = is_over && notehead(notes[0]) != notehead(notes[1]);
    for (index, note) in notes.iter_mut().enumerate() {
        let moved = right - note.x - note.dots_left;
        note.dots_left += moved;
        // What starts after a note starts after the heads of all
        if has_line_after(&note.placed.event) {
            note.marks_end += moved;
        }
        heads.push(dotted_heads(note));
        if is_upper(note) {
            is_over &= heads[index].is_empty()
                && (note.x > 0.0 || is_in_open_head && has_merged_head(note));
        }
    }
    for index in 1..notes.len() {
        for before in 0..index {
            if notes[before].x == notes[index].x {
                let shared = heads[before].clone();
                heads[index].retain(|position| !shared.contains(position));
            }
        }
    }
    let mut taken: Vec<i32> = Vec::new();
    // The lower voice has its dots next to its heads, and those of the upper one go around them
    for (note, heads) in notes.iter_mut().zip(&heads).rev() {
        note.dots = dots_in_spaces(heads, &mut taken);
    }
    for (note, heads) in notes.iter_mut().zip(&heads) {
        let is_over = match note.placed.event.side(diana_music::Sign::Dots) {
            Some(side) => side == Side::Above,
            None => is_over || is_upper(note),
        };
        let mut dots = dots_at_lines(heads, is_over, &mut taken);
        note.dots.append(&mut dots);
    }
}

fn notehead(layout: &Layout) -> char {
    smufl::notehead(layout.placed.event.length().duration)
}

/// Whether another voice draws a head for it
fn has_merged_head(layout: &Layout) -> bool {
    layout.heads.iter().any(|head| head.is_merged)
}

pub(super) fn is_upper(layout: &Layout) -> bool {
    layout.placed.voice % 2 == 0
}

/// The dots of a note or chord of a lower voice that has no other heads around it
pub(in crate::staff) fn lower_voice_dots(heads: &[Head]) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in heads {
        positions.push(head.position);
    }
    let mut taken: Vec<i32> = Vec::new();
    let mut dots = dots_in_spaces(&positions, &mut taken);
    dots.append(&mut dots_at_lines(&positions, false, &mut taken));
    dots
}

/// The staff positions of its heads, from the lowest to the highest; none without dots
pub(super) fn dotted_heads(layout: &Layout) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    if layout.placed.event.shown_dots() > 0 {
        for head in &layout.heads {
            if !head.is_merged {
                positions.push(head.position);
            }
        }
    }
    positions
}

/// Lines are at the even positions, and spaces at the odd ones
pub(super) fn is_on_line(position: i32) -> bool {
    position % 2 == 0
}

pub(super) fn dots_in_spaces(heads: &[i32], taken: &mut Vec<i32>) -> Vec<i32> {
    let mut dots: Vec<i32> = Vec::new();
    for &position in heads {
        if !is_on_line(position) {
            dots.push(free_space(position, position + 2, taken));
        }
    }
    dots
}

/// Those of the heads on lines, in the spaces over these when `is_over`, or else under them
pub(super) fn dots_at_lines(heads: &[i32], is_over: bool, taken: &mut Vec<i32>) -> Vec<i32> {
    let mut dots: Vec<i32> = Vec::new();
    for &position in heads.iter().rev() {
        if !is_on_line(position) {
            continue;
        }
        if is_over {
            dots.push(free_space(position + 1, position - 1, taken));
        } else {
            dots.push(free_space(position - 1, position + 1, taken));
        }
    }
    dots
}

/// The first of these two spaces that has no dot yet, or else the next one under both, which it
/// takes
pub(super) fn free_space(wanted: i32, other: i32, taken: &mut Vec<i32>) -> i32 {
    let mut position = wanted;
    if taken.contains(&wanted) {
        position = other;
    }
    while taken.contains(&position) {
        position -= 2;
    }
    taken.push(position);
    position
}
