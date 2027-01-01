//! Articulations, such as the dot of a staccato, at the heads of their notes

use diana_music::{Articulation, Event, Omission, Side, Sign};

use super::canvas::Canvas;
use super::head::beyond_head;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::note::Spot;
use super::size::scale_of;
use crate::{Engraver, smufl};

/// In staff positions, which are half a staff space: from the middle of a head to its edge
pub(super) const HEAD_EDGE: f32 = 1.0;
const TIED_EDGE: f32 = 2.8;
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
        let signs = articulations_on(event, layout.stem_up, side);
        let has_tie =
            event.has_tie() && !event.omits(Omission::Tie) || !layout.placed.tied_in.is_empty();
        let row = ArticulationRow {
            signs: &signs,
            heads: &layout.heads,
            head_edge: if has_tie { TIED_EDGE } else { HEAD_EDGE },
            x: at.x + head / 2.0,
            scale: scale_of(event),
            padding: event.script_padding(),
        };
        self.articulation_row(canvas, lines, at.staff, &row, side)
    }

    /// Draws one after the other, from the heads away; returns what [`Engraver::articulations`]
    /// does
    pub(super) fn articulation_row(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        row: &ArticulationRow,
        side: Side,
    ) -> Option<Option<f32>> {
        if row.signs.is_empty() {
            return Some(None);
        }
        let above = side == Side::Above;
        let away = if above { 1.0 } else { -1.0 };
        // Counted away from the middle line, so that it is the same above and below
        let middle = lines.middle_position();
        let line_distance = lines.spread * lines.space;
        let outer = if above { row.heads.len() - 1 } else { 0 };
        let nearest = if above {
            row.heads[outer].position - middle
        } else {
            middle - row.heads[outer].position
        };
        let mut edge = nearest as f32;
        edge +=
            row.scale * (row.head_edge + 2.0 * beyond_head(row.heads[outer].shape)) / lines.spread;
        let half_staff = middle as f32;
        let clearance = row.scale * CLEARANCE / lines.spread;
        let padding = match row.padding {
            Some(padding) => 2.0 * padding as f32 / 100.0 / lines.spread,
            None => clearance,
        };
        // Between two strings there is only room for numbers
        let has_spaces = lines.spread == 1.0;

        for &articulation in row.signs {
            let glyph = smufl::articulation(articulation, above);
            let bounds = self.outline(glyph)?.bounds;
            let height = row.scale * 2.0 * (bounds.y_max - bounds.y_min) / line_distance;
            let mut center = edge + padding + height / 2.0;
            let in_space = match row.padding {
                Some(_) => padding + height / 2.0,
                None => row.scale * IN_SPACE,
            };
            if has_spaces && is_small(articulation) && edge + in_space < half_staff {
                center = space_from(edge + in_space, middle);
            } else {
                center = center.max(half_staff + clearance + height / 2.0);
            }
            edge = center + height / 2.0;

            let y = staff + (half_staff + away * center) * line_distance / 2.0;
            canvas.scaled_glyph(
                self,
                glyph,
                row.x - row.scale * (bounds.x_min + bounds.x_max) / 2.0,
                y - row.scale * (bounds.y_min + bounds.y_max) / 2.0,
                row.scale,
            )?;
        }
        Some(Some(
            staff + (half_staff + away * edge) * line_distance / 2.0,
        ))
    }
}

/// Articulations next to the heads of one note or chord
pub(super) struct ArticulationRow<'a> {
    pub(super) signs: &'a [Articulation],
    pub(super) heads: &'a [Head],
    /// From the middle of the nearest head to its edge or its tie, in staff positions
    pub(super) head_edge: f32,
    /// Where their middles are
    pub(super) x: f32,
    /// Smaller than 1 for grace notes and other small ones
    pub(super) scale: f32,
    /// How far each is from what is before it, when the music says so, in hundredths of a staff
    /// space
    pub(super) padding: Option<u32>,
}

/// The first middle of a space at `position` or farther from the middle of the staff: with a line
/// there the spaces are at the odd positions, and otherwise, as on four lines, at the even ones;
/// `middle` is the position of that middle, counted from the bottom line
fn space_from(position: f32, middle: i32) -> f32 {
    let first = if middle % 2 == 0 { 1.0 } else { 0.0 };
    ((position - first) / 2.0).ceil() * 2.0 + first
}

/// Those of the event and of single notes in its chord on this side, from the head away; where the
/// music does not say it, they are where the stem is not
pub(super) fn articulations_on(event: &Event, stem_up: bool, side: Side) -> Vec<Articulation> {
    let usual = if stem_up { Side::Below } else { Side::Above };
    let mut here: Vec<Articulation> = Vec::new();
    let mut own = event.articulations().to_vec();
    if !event.omits(Omission::Script) {
        own.extend(event.drum_articulations());
    }
    for each in own {
        if event.side(Sign::Articulation(each)).unwrap_or(usual) == side {
            here.push(each);
        }
    }
    for (index, each) in event.note_articulations().iter().enumerate() {
        if event.side(Sign::NoteArticulation(index)).unwrap_or(usual) == side {
            here.push(each.articulation);
        }
    }
    from_head(&here)
}

pub(super) fn is_small(articulation: Articulation) -> bool {
    matches!(articulation, Articulation::Staccato | Articulation::Tenuto)
}

/// In the order they are drawn, from the head away:
/// the staccatos, the tenutos, and then the others as they are written; notes of one chord may each
/// have the same one
fn from_head(articulations: &[Articulation]) -> Vec<Articulation> {
    let mut ordered: Vec<Articulation> = Vec::new();
    for small in [Articulation::Staccato, Articulation::Tenuto] {
        for &articulation in articulations {
            if articulation == small {
                ordered.push(small);
            }
        }
    }
    for &articulation in articulations {
        if !is_small(articulation) {
            ordered.push(articulation);
        }
    }
    ordered
}
