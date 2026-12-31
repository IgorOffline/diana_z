//! The heads of notes in all their shapes

use diana_music::{Duration, Event, HeadShape, Omission, ScaleStep};

use super::beam::STEM_FROM_HEAD;
use super::canvas::{Canvas, ShapeNote};
use super::fret::is_on_string;
use super::layout::Head;
use super::size::scale_of;
use crate::{Engraver, smufl};

/// How far over the middle of its head a stem that goes up starts, in staff spaces
const STEM_FROM_CROSS: f32 = 0.42;
const STEM_FROM_HOLLOW_CROSS: f32 = 0.3;
/// The same for the number of a fret, which the stem does not touch
pub(super) const STEM_FROM_FRET: f32 = 0.75;
/// How far most heads reach over and under their middle, and slashes
const HALF_HEAD: f32 = 0.5;
const HALF_SLASH: f32 = 1.0;
/// How far the upper edge of a slash is to the right of its lower one
const SLASH_SLANT: f32 = 0.85;
/// How thick the sides of a hollow slash are
const SLASH_SIDE: f32 = 0.16;
/// How wide and high a thin diamond is
const THIN_DIAMOND: (f32, f32) = (0.6, 1.1);
/// How thick its sides are when it is hollow
const THIN_DIAMOND_SIDE: f32 = 0.1;
/// How wide and high all shape notes are, and how thick their sides are
const SHAPE_NOTE: (f32, f32) = (1.3, 0.9);
const SHAPE_NOTE_SIDE: f32 = 0.14;
/// How far from their middle the stems of some of these start: at the lowest edge of a triangle,
/// and at the ends of the round side of a bowl or a cone
const STEM_FROM_DO: f32 = -0.4;
const STEM_FROM_RE: f32 = 0.18;
const STEM_FROM_TI: f32 = 0.13;
/// A triangle has its stem at one end of its lowest edge, this far under its middle
const TRIANGLE_EDGE: f32 = 0.5;

/// What the heads of one note or chord share
pub(super) struct HeadColumn {
    pub(super) duration: Duration,
    pub(super) stem_up: bool,
    /// The width of the widest one, before they are made smaller
    pub(super) widest: f32,
    pub(super) scale: f32,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// The width of its widest head, or of a usual one for a rest
    pub(super) fn head_width(&self, event: &Event) -> Option<f32> {
        let duration = event.length().duration;
        if event.pitches().is_empty() {
            return Some(scale_of(event) * self.width(smufl::notehead(duration))?);
        }
        if event.omits(Omission::NoteHead) {
            return Some(0.0);
        }
        let mut widest = 0.0_f32;
        for &pitch in event.pitches() {
            widest = widest.max(self.shape_width(duration, event.head_shape(pitch))?);
        }
        Some(scale_of(event) * widest)
    }

    fn shape_width(&self, duration: Duration, shape: HeadShape) -> Option<f32> {
        if is_on_string(shape) {
            return self.fret_width(shape);
        }
        match smufl::shaped_notehead(duration, shape) {
            Some(glyph) => self.width(glyph),
            None if shape == HeadShape::ThinDiamond => Some(THIN_DIAMOND.0 * self.staff_space()),
            None if matches!(shape, HeadShape::Scale(_)) => Some(SHAPE_NOTE.0 * self.staff_space()),
            None => Some((slash_edge(duration) + SLASH_SLANT) * self.staff_space()),
        }
    }

    /// Draws a head at the height `y`, whose column starts at `x`; one that is narrower than others
    /// is at the stem too
    pub(super) fn head(
        &self,
        canvas: &mut Canvas,
        column: &HeadColumn,
        head: &Head,
        (x, y): (f32, f32),
    ) -> Option<()> {
        let duration = column.duration;
        let scale = column.scale;
        let width = self.shape_width(duration, head.shape)?;
        let spare = column.widest - width;
        // The stem is to the right of the heads in the column when it goes up, and of those that
        // are not in the column when it goes down
        let is_left_of_stem = column.stem_up == (head.x == 0.0);
        let aside = if !duration.has_stem() || is_on_string(head.shape) {
            spare / 2.0
        } else if is_left_of_stem {
            spare
        } else {
            0.0
        };
        let left = x + scale * aside;
        if is_on_string(head.shape) {
            return self.fret(canvas, head.shape, (left, y), scale);
        }
        let Some(glyph) = smufl::shaped_notehead(duration, head.shape) else {
            let space = scale * self.staff_space();
            if head.shape == HeadShape::ThinDiamond {
                let side = is_hollow(duration).then_some(THIN_DIAMOND_SIDE * space);
                canvas.diamond((left, y), (scale * width, THIN_DIAMOND.1 * space), side);
                return Some(());
            }
            if let HeadShape::Scale(step) = head.shape {
                let head = ShapeNote {
                    step,
                    stem_up: column.stem_up,
                    is_hollow: is_hollow(duration),
                    side: SHAPE_NOTE_SIDE * space,
                };
                canvas.shape_note((left, y), (scale * width, SHAPE_NOTE.1 * space), &head);
                return Some(());
            }
            canvas.slash(
                (left, y),
                (scale * width, 2.0 * HALF_SLASH * space),
                slash_edge(duration) * space,
                is_hollow(duration).then_some(SLASH_SIDE * space),
            );
            return Some(());
        };
        if head.shape == HeadShape::Cross && is_hollow(duration) {
            canvas.hollow_cross((left, y), scale * width);
        } else {
            canvas.scaled_glyph(self, glyph, left, y, scale)?;
        }
        Some(())
    }
}

/// How far a stem starts from the middle of its head, in staff spaces toward the other end of the
/// stem
pub(super) fn stem_from_head(duration: Duration, shape: HeadShape, stem_up: bool) -> f32 {
    match shape {
        HeadShape::Normal => STEM_FROM_HEAD,
        HeadShape::Cross if is_hollow(duration) => STEM_FROM_HOLLOW_CROSS,
        HeadShape::Cross => STEM_FROM_CROSS,
        HeadShape::Diamond
        | HeadShape::FilledDiamond
        | HeadShape::ThinDiamond
        | HeadShape::CircledCross => 0.0,
        HeadShape::Fret(_) | HeadShape::HarmonicFret(_) | HeadShape::MutedString => STEM_FROM_FRET,
        HeadShape::Triangle if stem_up => -TRIANGLE_EDGE,
        HeadShape::Triangle => TRIANGLE_EDGE,
        HeadShape::Slash => HALF_SLASH,
        HeadShape::Scale(step) if stem_up => over_middle(step),
        HeadShape::Scale(step) => -over_middle(step),
    }
}

/// How far over the middle of the head of this step of the scale its stem starts, in staff spaces
fn over_middle(step: ScaleStep) -> f32 {
    match step {
        ScaleStep::Do => STEM_FROM_DO,
        ScaleStep::Re => STEM_FROM_RE,
        ScaleStep::Ti => STEM_FROM_TI,
        ScaleStep::Mi | ScaleStep::Fa | ScaleStep::La => 0.0,
    }
}

/// The same for how long the stem is, which does not go by how tall a slash or triangle is
pub(super) fn stem_length_from_head(duration: Duration, shape: HeadShape, stem_up: bool) -> f32 {
    match shape {
        HeadShape::Slash | HeadShape::Triangle | HeadShape::Scale(_) => STEM_FROM_HEAD,
        _ => stem_from_head(duration, shape, stem_up),
    }
}

/// How far a head reaches over and under its middle, in staff spaces
pub(super) fn half_head(shape: HeadShape) -> f32 {
    match shape {
        HeadShape::Slash => HALF_SLASH,
        _ => HALF_HEAD,
    }
}

/// How much farther that is than for most heads
pub(super) fn beyond_head(shape: HeadShape) -> f32 {
    half_head(shape) - HALF_HEAD
}

/// How wide the level edges of a slash are, in staff spaces: longer notes have wider ones
fn slash_edge(duration: Duration) -> f32 {
    match duration {
        Duration::Longa | Duration::DoubleWhole => 2.4,
        Duration::Whole => 1.7,
        Duration::Half => 1.1,
        _ => 0.45,
    }
}

fn is_hollow(duration: Duration) -> bool {
    matches!(
        duration,
        Duration::Longa | Duration::DoubleWhole | Duration::Whole | Duration::Half
    )
}
