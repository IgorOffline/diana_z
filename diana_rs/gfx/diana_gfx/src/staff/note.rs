//! Notes and rests: their glyphs, ledger lines, dots and ties

use diana_music::{Duration, Event, Length};

use super::System;
use super::beam::{BeamedNote, STEM_FROM_HEAD, STEM_THICKNESS, beam_group};
use super::canvas::Canvas;
use super::lines::{Lines, staff_position};
use super::placed::PlacedEvent;
use crate::smufl::AUGMENTATION_DOT;
use crate::{Engraver, smufl};

pub(super) const DOT_GAP: f32 = 0.3;
pub(super) const DOT_ADVANCE: f32 = 0.5;
/// How far a tie starts above or below the middle of the noteheads it joins
pub(super) const TIE_FROM_HEAD: f32 = 0.6;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
pub(super) const HALF_TIE: f32 = 2.5;

#[derive(Clone, Copy)]
/// Where a tie begins: after the tied note's head (or dots), at the height of its head
pub(super) struct TieStart {
    pub(super) x: f32,
    pub(super) y: f32,
    pub(super) stem_up: bool,
    pub(super) system: usize,
}

#[derive(Clone, Copy)]
pub(super) struct Spot {
    pub(super) x: f32,
    pub(super) staff: f32,
    pub(super) accidental: Option<char>,
    pub(super) accidental_advance: f32,
}

impl Engraver {
    /// Draws one note or rest with its dots, and the tie that ends or starts at it;
    /// a beamed note waits in `beam` until the last of its group draws the stems and beams;
    /// returns how far it reaches to the right of `at.x`
    pub(super) fn event(
        &self,
        canvas: &mut Canvas,
        system: &System<'_>,
        placed: &PlacedEvent,
        at: Spot,
        tie: &mut Option<TieStart>,
        beam: &mut Vec<BeamedNote>,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let (pitch, length) = match placed.event {
            Event::Note(pitch, length) | Event::TiedNote(pitch, length) => (pitch, length),
            Event::Rest(length) => return self.rest(canvas, lines, length, at),
        };

        let position = staff_position(pitch);
        let y = at.staff + position as f32 * space / 2.0;
        if let Some(accidental) = at.accidental {
            canvas.glyph(self, accidental, at.x - at.accidental_advance, y)?;
        }

        // Below the middle line the stem goes up, on it or above it down, so it stays on the staff;
        // a beamed group goes the way its note farthest from the middle line needs
        let stem_up = placed
            .beam
            .map_or(position < lines.middle_position(), |role| role.stem_up);
        let (note, notehead) = smufl::staff_note(length.duration, stem_up);
        let head = self.outline(notehead)?.1.x_max;
        let width = match placed.beam {
            Some(role) => {
                canvas.glyph(self, notehead, at.x, y)?;
                let stem_x = if stem_up {
                    at.x + head - STEM_THICKNESS * space
                } else {
                    at.x
                };
                let from_head = if stem_up {
                    STEM_FROM_HEAD
                } else {
                    -STEM_FROM_HEAD
                };
                beam.push(BeamedNote {
                    stem_x,
                    stem_y: y + from_head * space,
                    sixteenth: length.duration == Duration::Sixteenth,
                });
                if role.last {
                    beam_group(canvas, lines, at.staff, beam, stem_up);
                    beam.clear();
                }
                head
            }
            None => canvas.glyph(self, note, at.x, y)?,
        };
        let ledgers = (lines.top_position() + 2..=position).chain(position..=-2);
        for ledger in ledgers.filter(|ledger| ledger % 2 == 0) {
            let ledger_y = at.staff + ledger as f32 * space / 2.0;
            canvas.line(
                at.x - 0.4 * space,
                at.x + head + 0.4 * space,
                ledger_y,
                lines.thickness,
            );
        }

        // A dot sits in a space: a note on a line has its dot moved up into the space above
        let on_line = position % 2 == 0;
        let dot_y = if on_line { y + space / 2.0 } else { y };
        let dots = self.dots(canvas, length, at.x + head + DOT_GAP * space, dot_y, space)?;

        // A tie curves away from the stems: below when both notes' stems are up, above otherwise
        if placed.tied_from_before
            && let Some(start) = tie.take()
        {
            let above = !(start.stem_up && stem_up);
            let offset = if above { TIE_FROM_HEAD } else { -TIE_FROM_HEAD } * space;
            let (from_y, to_y) = (start.y + offset, y + offset);
            let to_x = at.x + 0.25 * head;
            if start.system == system.index {
                canvas.tie(start.x, to_x, from_y, space, above);
            } else {
                canvas.tie(start.x, start.x + HALF_TIE * space, from_y, space, above);
                canvas.tie(to_x - HALF_TIE * space, to_x, to_y, space, above);
            }
        }
        if matches!(placed.event, Event::TiedNote(..)) {
            let from_x = dots.unwrap_or(at.x + 0.75 * head);
            *tie = Some(TieStart {
                x: from_x,
                y,
                stem_up,
                system: system.index,
            });
        }
        Some(dots.map_or(width, |end| width.max(end - at.x)))
    }

    pub(super) fn rest(
        &self,
        canvas: &mut Canvas,
        lines: &Lines,
        length: Length,
        at: Spot,
    ) -> Option<f32> {
        let space = lines.space;
        let middle = at.staff + lines.height() / 2.0;
        // A whole rest hangs from the line above the middle; the others are centered on it
        let y = match length.duration {
            diana_music::Duration::Whole => middle + space,
            _ => middle,
        };
        let width = canvas.glyph(self, smufl::staff_rest(length.duration), at.x, y)?;
        let dots = self.dots(
            canvas,
            length,
            at.x + width + DOT_GAP * space,
            middle + space / 2.0,
            space,
        )?;
        Some(dots.map_or(width, |end| width.max(end - at.x)))
    }

    /// Draws the length's dots from `x`; returns where the last one ends, None when there are none
    pub(super) fn dots(
        &self,
        canvas: &mut Canvas,
        length: Length,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<Option<f32>> {
        let mut end = None;
        for dot in 0..length.dots {
            let dot_x = x + dot as f32 * DOT_ADVANCE * space;
            end = Some(dot_x + canvas.glyph(self, AUGMENTATION_DOT, dot_x, y)?);
        }
        Some(end)
    }
}
