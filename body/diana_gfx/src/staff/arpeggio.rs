//! Arpeggios: wavy lines in front of chords whose notes are played one after another

use super::canvas::Canvas;
use super::layout::Layout;
use super::line::LineGroup;
use super::note::Spot;

/// All in staff spaces: from the line to what is to the right of it
const GAP: f32 = 0.4;
const WIDTH: f32 = 0.55;
/// The line itself, not the whole wave
const THICKNESS: f32 = 0.25;
/// How far it goes on past the middle of the highest and the lowest head
const PAST_HEAD: f32 = 0.5;
/// It is at least this long, also in front of a single note
const LEAST_HEIGHT: f32 = 2.0;
/// The room that one takes in front of a chord and its accidentals
pub(super) const ARPEGGIO_ROOM: f32 = GAP + WIDTH;

/// Draws the arpeggio of this chord to the left of `right`, where the heads and accidentals start;
/// returns its left end and its top
pub(super) fn arpeggio(
    canvas: &mut Canvas,
    lines: LineGroup,
    layout: &Layout,
    at: Spot,
    right: f32,
) -> (f32, f32) {
    let space = lines.space;
    let lowest = lines.y(at.staff, layout.heads[0].position);
    let highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
    let height = (highest - lowest + 2.0 * PAST_HEAD * space).max(LEAST_HEIGHT * space);
    let bottom = (lowest + highest - height) / 2.0;
    let left = right - ARPEGGIO_ROOM * space;
    // One wave is about as high as a staff space
    let waves = (height / space).round() as usize;
    let middle = left + WIDTH * space / 2.0;
    canvas.wave(
        middle,
        (bottom, bottom + height),
        waves,
        WIDTH * space,
        THICKNESS * space,
    );
    (left, bottom + height)
}
