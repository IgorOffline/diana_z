//! Slides: straight lines from the heads of one note or chord to those of the next

use super::System;
use super::canvas::Canvas;

const GAP: f32 = 0.5;
const THICKNESS: f32 = 0.16;
/// The least room for one from the end of a note, in staff spaces: two gaps and a short line
pub(super) const SLIDE_ROOM: f32 = 2.2;
/// How far one goes on after its note, and how far up or down, when the next one is in
/// another system
const OPEN_LENGTH: f32 = 1.5;
const OPEN_RISE: f32 = 0.75;
/// How far up or down one goes on a staff for strings besides the way from string to string
const STRING_SLANT: f32 = 0.75;

/// Where slides start or end: at one side of a note or chord
#[derive(Clone)]
pub(super) struct SlideEnd {
    /// The end of everything on that side, such as dots or accidentals
    pub(super) x: f32,
    /// The height of each head over the staff's bottom line, in the order the notes are written
    pub(super) heads: Vec<f32>,
    /// Whether the slide that starts at each of them goes up, on a staff for strings: it is not
    /// level there between two frets of one string; empty on all other staves
    pub(super) rising: Vec<bool>,
    pub(super) staff: f32,
    pub(super) system: usize,
}

/// Draws a line for each note that both chords have, in the order they are written: the first note
/// of one slides to the first note of the other; at the end of a system the line only starts
pub(super) fn slides(canvas: &mut Canvas, system: &System, from: &SlideEnd, to: &SlideEnd) {
    let space = system.lines.space;
    let start_x = from.x + GAP * space;
    for (index, (&start, &end)) in from.heads.iter().zip(&to.heads).enumerate() {
        let slant = match from.rising.get(index) {
            Some(true) => STRING_SLANT * space,
            Some(false) => -STRING_SLANT * space,
            None => 0.0,
        };
        let start_y = from.staff + start - slant / 2.0;
        let (end_x, end_y) = if from.system == to.system {
            (to.x - GAP * space, to.staff + end + slant / 2.0)
        } else {
            let rise = (end - start).clamp(-OPEN_RISE * space, OPEN_RISE * space);
            (start_x + OPEN_LENGTH * space, start_y + rise + slant)
        };
        canvas.slide((start_x, start_y), (end_x, end_y), THICKNESS * space);
    }
}
