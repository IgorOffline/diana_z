//! The staff lines: where each note sits on them, and the barlines across them

use diana_music::{Clef, Pitch};

use super::canvas::Canvas;

const STEPS_PER_OCTAVE: i32 = 7;

/// The lines of one staff, in font units
#[derive(Clone, Copy)]
pub(super) struct LineGroup {
    /// From one line to the next
    pub(super) space: f32,
    pub(super) thickness: f32,
    /// Five on an ordinary staff
    pub(super) count: usize,
}

impl LineGroup {
    /// The staff position of the top line: 8 on five lines
    pub(super) fn top_position(&self) -> i32 {
        2 * (self.count as i32 - 1)
    }

    /// The staff position of the middle line: 4 on five lines
    pub(super) fn middle_position(&self) -> i32 {
        self.top_position() / 2
    }

    /// From the bottom line to the top one
    pub(super) fn height(&self) -> f32 {
        (self.count - 1) as f32 * self.space
    }

    /// The height of a staff position on the staff whose bottom line is at `staff`
    pub(super) fn y(&self, staff: f32, position: i32) -> f32 {
        staff + position as f32 * self.space / 2.0
    }

    /// A line down from the top staff to the bottom one; returns where it ends
    pub(super) fn barline(&self, canvas: &mut Canvas, x: f32, staves: &[f32], width: f32) -> f32 {
        // The first staff is the highest, and the last one the lowest
        let top = staves[0] + self.height();
        let bottom = staves[staves.len() - 1];
        canvas.rect(
            x,
            bottom - self.thickness / 2.0,
            width * self.space,
            top - bottom + self.thickness,
        );
        x + width * self.space
    }
}

/// How the notes of a staff are read
#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) struct Reading {
    pub(super) clef: Clef,
    /// How many octaves lower than they sound they are written; below 0 they are written higher
    pub(super) octaves: i32,
}

/// The staff position of a pitch: how many steps it is above the bottom line,
/// so in the bass clef G2 on that line is 0 and A2 in the space above it is 1
pub(super) fn staff_position(reading: Reading, pitch: Pitch) -> i32 {
    let written = pitch.diatonic_index() - STEPS_PER_OCTAVE * reading.octaves;
    written - reading.clef.bottom_line()
}
