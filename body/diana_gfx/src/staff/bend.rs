//! Falls and doits: a curve that drops or rises after a note, to nothing

use super::canvas::Canvas;
use super::layout::Layout;
use super::line::LineGroup;
use super::note::Spot;

/// All in staff spaces: before the curve and after it, how wide it is, and how thick
const GAP: f32 = 0.4;
const WIDTH: f32 = 1.5;
const THICKNESS: f32 = 0.18;
/// The room for one from the end of a note
pub(super) const BEND_ROOM: f32 = WIDTH + 2.0 * GAP;

/// Draws one after each head of a note or chord that ends at `end`: it rises by so many steps of
/// the staff, or falls when they are below 0
pub(super) fn bends(
    canvas: &mut Canvas,
    lines: LineGroup,
    layout: &Layout,
    at: Spot,
    end: f32,
    steps: i8,
) {
    let from_x = end + GAP * lines.space;
    let to_x = from_x + WIDTH * lines.space;
    for head in &layout.heads {
        let from_y = lines.y(at.staff, head.position);
        let to_y = lines.y(at.staff, head.position + i32::from(steps));
        canvas.bend((from_x, from_y), (to_x, to_y), THICKNESS * lines.space);
    }
}
