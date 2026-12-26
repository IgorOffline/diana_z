//! Articulations, such as the dot of a staccato, at the heads of their notes

use diana_music::{Articulation, Event, Side, Sign};

use super::canvas::Canvas;
use super::layout::Layout;
use super::line::LineGroup;
use super::note::Spot;
use crate::{Engraver, smufl};

/// In staff positions, which are half a staff space: from the middle of a head to its edge
const HEAD_EDGE: f32 = 1.0;
/// The same with a tie over the head
const TIED_EDGE: f32 = 2.8;
/// How far each one stays away from what is next to it and from the staff
const CLEARANCE: f32 = 0.6;
/// The dot of a staccato and the line of a tenuto are small enough for a space of the staff
/// when its middle is this far from what is next to them
const IN_SPACE: f32 = 1.0;

impl Engraver {
    /// Draws those on this side of the heads, where no stem is: those that fit into a space of the
    /// staff next to the heads, and the others outside of it;
    /// `head` is how wide a head is; returns how high or low they reach, None without any;
    /// the outer None is for a font without such a glyph
    pub(super) fn articulations(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        head: f32,
        side: Side,
    ) -> Option<Option<f32>> {
        let event = &layout.placed.event;
        let articulations = articulations_on(event, layout.stem_up, side);
        if articulations.is_empty() {
            return Some(None);
        }
        let above = side == Side::Above;
        let away = if above { 1.0 } else { -1.0 };
        // Counted away from the middle line, so that it is the same above and below
        let middle = lines.middle_position();
        let nearest = if above {
            layout.heads[layout.heads.len() - 1].position - middle
        } else {
            middle - layout.heads[0].position
        };
        let has_tie = event.is_tied() || !layout.placed.tied_in.is_empty();
        let mut edge = nearest as f32 + if has_tie { TIED_EDGE } else { HEAD_EDGE };
        let half_staff = middle as f32;

        for articulation in articulations {
            let glyph = smufl::articulation(articulation, above);
            let bounds = self.outline(glyph)?.bounds;
            let height = 2.0 * (bounds.y_max - bounds.y_min) / lines.space;
            let mut center = edge + CLEARANCE + height / 2.0;
            if is_small(articulation) && edge + IN_SPACE < half_staff {
                center = space_from(edge + IN_SPACE);
            } else {
                center = center.max(half_staff + CLEARANCE + height / 2.0);
            }
            edge = center + height / 2.0;

            let y = at.staff + (half_staff + away * center) * lines.space / 2.0;
            let x = at.x + head / 2.0;
            canvas.glyph(
                self,
                glyph,
                x - (bounds.x_min + bounds.x_max) / 2.0,
                y - (bounds.y_min + bounds.y_max) / 2.0,
            )?;
        }
        Some(Some(
            at.staff + (half_staff + away * edge) * lines.space / 2.0,
        ))
    }
}

/// The first middle of a space at `position` or farther from the middle line:
/// the spaces are at the odd positions
fn space_from(position: f32) -> f32 {
    ((position - 1.0) / 2.0).ceil() * 2.0 + 1.0
}

/// Those of the event on this side, from the head away; where the music does not say it, they are
/// where the stem is not
pub(super) fn articulations_on(event: &Event, stem_up: bool, side: Side) -> Vec<Articulation> {
    let usual = if stem_up { Side::Below } else { Side::Above };
    let mut here: Vec<Articulation> = Vec::new();
    for &each in event.articulations() {
        if event.side(Sign::Articulation(each)).unwrap_or(usual) == side {
            here.push(each);
        }
    }
    from_head(&here)
}

fn is_small(articulation: Articulation) -> bool {
    matches!(articulation, Articulation::Staccato | Articulation::Tenuto)
}

/// In the order they are drawn, from the head away:
/// a staccato, a tenuto, and then the others as they are written
fn from_head(articulations: &[Articulation]) -> Vec<Articulation> {
    let mut ordered: Vec<Articulation> = Vec::new();
    for small in [Articulation::Staccato, Articulation::Tenuto] {
        if articulations.contains(&small) {
            ordered.push(small);
        }
    }
    for &articulation in articulations {
        if !is_small(articulation) {
            ordered.push(articulation);
        }
    }
    ordered
}
