//! Where the heads and accidentals of a note or chord go, worked out before any of it is drawn

use std::slice;

use diana_music::{Clef, Pitch};

use super::accidental::BarAccidentals;
use super::beam::STEM_THICKNESS;
use super::dynamic::HAIRPIN_ROOM;
use super::fermata::FERMATA_REACH;
use super::line::{Lines, staff_position};
use super::placed::{PlacedEvent, has_stems_up};
use crate::{Engraver, smufl};

/// Between an accidental and what is to the right of it, in staff spaces
const ACCIDENTAL_GAP: f32 = 0.2;
/// Accidentals this many staff positions apart fit above each other
const ACCIDENTAL_HEIGHT: i32 = 6;

/// One event of a part, ready to be drawn
pub(super) struct Layout {
    pub(super) placed: PlacedEvent,
    /// From the lowest to the highest: one for a note, more for a chord, none for a rest
    pub(super) heads: Vec<Head>,
    pub(super) signs: Vec<Sign>,
    pub(super) stem_up: bool,
    /// How far it reaches to the left of its column
    pub(super) room: f32,
    /// How far its dynamic, the shortest hairpin after it, and its fermata reach to the right of
    /// its column; 0 without them
    pub(super) marks_end: f32,
}

pub(super) struct Head {
    pub(super) pitch: Pitch,
    pub(super) position: i32,
    /// From its column: 0, unless the head is on the other side of the stem,
    /// because the one next to it is only a step away
    pub(super) x: f32,
}

/// An accidental
pub(super) struct Sign {
    pub(super) glyph: char,
    pub(super) position: i32,
    /// From its column, so below 0
    pub(super) x: f32,
}

impl Engraver {
    /// None when the font has no such glyph
    pub(super) fn layout(
        &self,
        lines: Lines,
        placed: PlacedEvent,
        written: &mut BarAccidentals,
    ) -> Option<Layout> {
        let clef = placed.clef;
        let mut pitches: Vec<Pitch> = placed.event.pitches().to_vec();
        pitches.sort_by_key(|pitch| (staff_position(clef, *pitch), pitch.accidental.semitones()));

        let stem_up = match placed.beam {
            Some(role) => role.stem_up,
            None => has_stems_up(
                slice::from_ref(&placed.event),
                slice::from_ref(&clef),
                lines.middle_position(),
            ),
        };
        let head = self.width(smufl::notehead(placed.event.length().duration))?;
        let heads = heads(clef, &pitches, stem_up, head - STEM_THICKNESS * lines.space);
        let mut left = 0.0_f32;
        for head in &heads {
            left = left.max(-head.x);
        }

        let mut signs: Vec<Sign> = Vec::new();
        for &pitch in &pitches {
            if let Some(glyph) = written.next(pitch, placed.tied_in.contains(&pitch)) {
                signs.push(Sign {
                    glyph,
                    position: staff_position(clef, pitch),
                    x: 0.0,
                });
            }
        }
        let mut room = self.place_signs(&mut signs, left, ACCIDENTAL_GAP * lines.space)?;
        let mut marks_end = 0.0;
        if let Some(dynamic) = placed.event.dynamic() {
            // It is centered under the head or rest
            let duration = placed.event.length().duration;
            let over = if placed.event.is_rest() {
                self.width(smufl::staff_rest(duration))?
            } else {
                head
            };
            let bounds = self.outline(smufl::dynamic(dynamic))?.bounds;
            let width = bounds.x_max - bounds.x_min;
            room = room.max((width - over) / 2.0);
            marks_end = (width + over) / 2.0;
        }
        if placed.event.hairpin().is_some() {
            marks_end += HAIRPIN_ROOM * lines.space;
        }
        if placed.event.has_fermata() {
            // As much as another one after it needs, so that the two can stand side by side
            marks_end = marks_end.max(2.0 * FERMATA_REACH * lines.space);
        }
        Some(Layout {
            placed,
            heads,
            signs,
            stem_up,
            room,
            marks_end,
        })
    }

    /// Puts the accidentals in columns to the left of the heads, which reach `left` that way:
    /// each one, from the highest down, in the nearest column where it does not touch another;
    /// returns how far they reach
    fn place_signs(&self, signs: &mut [Sign], left: f32, gap: f32) -> Option<f32> {
        let mut reach = left;
        let mut waiting: Vec<usize> = (0..signs.len()).rev().collect();
        while !waiting.is_empty() {
            let mut column: Vec<usize> = Vec::new();
            let mut others: Vec<usize> = Vec::new();
            let mut width = 0.0_f32;
            for index in waiting {
                let fits = match column.last() {
                    Some(&above) => {
                        signs[above].position - signs[index].position >= ACCIDENTAL_HEIGHT
                    }
                    None => true,
                };
                if fits {
                    column.push(index);
                    width = width.max(self.width(signs[index].glyph)?);
                } else {
                    others.push(index);
                }
            }
            for index in column {
                signs[index].x = -(reach + gap + self.width(signs[index].glyph)?);
            }
            reach += gap + width;
            waiting = others;
        }
        Some(reach)
    }
}

/// The heads on their side of the stem, which is the left of one that goes up and the right of
/// one that goes down; of two heads a step apart, the one nearer to the stem's end is moved
/// across it, by `across`
fn heads(clef: Clef, pitches: &[Pitch], stem_up: bool, across: f32) -> Vec<Head> {
    let mut heads: Vec<Head> = Vec::new();
    for &pitch in pitches {
        heads.push(Head {
            pitch,
            position: staff_position(clef, pitch),
            x: 0.0,
        });
    }
    // From where the stem begins to its end
    if !stem_up {
        heads.reverse();
    }
    for index in 1..heads.len() {
        let is_next_to = (heads[index].position - heads[index - 1].position).abs() <= 1;
        if is_next_to && heads[index - 1].x == 0.0 {
            heads[index].x = if stem_up { across } else { -across };
        }
    }
    if !stem_up {
        heads.reverse();
    }
    heads
}
