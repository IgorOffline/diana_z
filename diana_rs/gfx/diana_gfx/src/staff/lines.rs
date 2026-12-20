//! The staff lines: where each note sits on them, and the barlines across them

use diana_music::{Letter, Pitch};

use super::canvas::Canvas;

pub(super) const BASS_BOTTOM_LINE: Pitch = Pitch::natural(Letter::G, 2);

pub(super) struct Lines {
    pub(super) space: f32,
    pub(super) thickness: f32,
    pub(super) count: usize,
}

impl Lines {
    pub(super) fn top_position(&self) -> i32 {
        2 * (self.count as i32 - 1)
    }

    pub(super) fn middle_position(&self) -> i32 {
        self.top_position() / 2
    }

    pub(super) fn height(&self) -> f32 {
        (self.count - 1) as f32 * self.space
    }

    pub(super) fn barline(&self, canvas: &mut Canvas, x: f32, staves: &[f32], width: f32) -> f32 {
        let top = staves.iter().copied().fold(f32::NEG_INFINITY, f32::max) + self.height();
        let bottom = staves.iter().copied().fold(f32::INFINITY, f32::min);
        canvas.rect(
            x,
            bottom - self.thickness / 2.0,
            width * self.space,
            top - bottom + self.thickness,
        );
        x + width * self.space
    }
}

/// Steps above the bottom line of the bass staff: 0 is G2 on the bottom line, 1 is A2 above it
pub(super) fn staff_position(pitch: Pitch) -> i32 {
    pitch.diatonic_index() - BASS_BOTTOM_LINE.diatonic_index()
}
