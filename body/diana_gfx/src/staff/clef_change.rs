//! Small clefs inside a line: each needs room on its own staff only, so it may stand under or over
//! the notes of the others

use diana_music::StaffSign;

use super::canvas::Canvas;
use super::part::ClefChange;
use super::sign_look::Look;
use super::spacing::Cursor;
use super::{MIN_GAP, Part, System};
use crate::Engraver;

/// All in staff spaces: between a small clef and the note after it, where there is little room
const TO_NOTE: f32 = 1.0;
/// The same where there is more
const TO_NOTE_WITH_ROOM: f32 = 0.7;
/// Between a small clef and the accidentals, or the small notes, after it
const TO_SIGNS: f32 = 0.6;
/// Between a small clef and the barline after it
pub(super) const CLEF_TO_BARLINE: f32 = 0.7;

/// A small clef that is not drawn yet
pub(super) struct NewClef {
    pub(super) staff: usize,
    tick: u32,
    look: Look,
    width: f32,
}

/// A small clef in front of a column of notes
pub(super) struct ClefPlace {
    clef: NewClef,
    /// As far to the left as it can be
    left: f32,
    /// From its right end to the column, where there is little room
    gap: f32,
    /// The same where there is more
    gap_with_room: f32,
}

impl ClefPlace {
    /// `end` is where what is before it on its staff ends, and `room` how far what is after it
    /// reaches to the left of its column
    pub(super) fn new(clef: NewClef, cursor: &Cursor, end: f32, room: f32) -> ClefPlace {
        let space = cursor.space;
        ClefPlace {
            clef,
            left: cursor.for_clef(end),
            gap: (TO_NOTE * space).max(TO_SIGNS * space + room),
            gap_with_room: (TO_NOTE_WITH_ROOM * space).max(TO_SIGNS * space + room),
        }
    }

    /// Where the column after it can be
    pub(super) fn column(&self) -> f32 {
        self.left + self.clef.width + self.gap
    }

    /// Where it starts when that column is at `x`: as near to it as its notes let it be
    fn left_before(&self, x: f32) -> f32 {
        let spare = (x - self.column()).max(0.0);
        self.left + spare + spare.min(self.gap - self.gap_with_room)
    }
}

impl Engraver {
    /// The small clefs of the staves whose clef changes at this tick, which are still to be drawn;
    /// from here on the parts are in them
    pub(super) fn clef_changes(
        &self,
        system: &System,
        parts: &mut [Part],
        tick: u32,
    ) -> Option<Vec<NewClef>> {
        let mut changes: Vec<NewClef> = Vec::new();
        for (staff, part) in parts.iter_mut().enumerate() {
            let clef = part.clef_at(tick);
            // The clef of a staff that comes here, unless it is in front of the barline already
            let is_first = system.looks.comes_at(staff, tick) && part.clef_left_at(tick).is_none();
            if clef == part.clef && !is_first {
                continue;
            }
            part.clef = clef;
            let look = system.look(staff, StaffSign::Clef, tick);
            if look == Look::Omitted {
                continue;
            }
            // Drawn once just to see how wide it is
            let mut trial = Canvas::with_space(system.lines.space);
            let drawn = self.clef(&mut trial, system, part.reading(), true, staff, 0.0)?;
            changes.push(NewClef {
                staff,
                tick,
                look,
                width: drawn.right,
            });
        }
        Some(changes)
    }

    /// Draws all of these from `x`; returns where they end, or `x` without any
    pub(super) fn draw_clefs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        clefs: &[NewClef],
        x: f32,
    ) -> Option<f32> {
        let mut end = x;
        for clef in clefs {
            end = end.max(self.draw_clef(canvas, system, parts, clef, x)?);
        }
        Some(end)
    }

    /// Draws these in front of a column at `x`; `ends` is where what is on each staff ends
    pub(super) fn draw_clefs_before(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        places: &[ClefPlace],
        x: f32,
        ends: &mut [f32],
    ) -> Option<()> {
        let space = system.lines.space;
        for place in places {
            let left = place.left_before(x);
            let right = self.draw_clef(canvas, system, parts, &place.clef, left)?;
            ends[place.clef.staff] = right + MIN_GAP * space;
        }
        Some(())
    }

    /// Draws these in front of the barline that is at `usual`, or farther to the right when they
    /// need that; returns where it goes
    pub(super) fn draw_clefs_at_barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        clefs: &[NewClef],
        usual: f32,
        ends: &[f32],
    ) -> Option<f32> {
        let gap = CLEF_TO_BARLINE * system.lines.space;
        let mut barline = usual;
        for clef in clefs {
            barline = barline.max(ends[clef.staff] + clef.width + gap);
        }
        for clef in clefs {
            self.draw_clef(canvas, system, parts, clef, barline - gap - clef.width)?;
        }
        Some(barline)
    }

    fn draw_clef(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        clef: &NewClef,
        x: f32,
    ) -> Option<f32> {
        let part = &mut parts[clef.staff];
        canvas.hide(clef.look == Look::Hidden);
        let drawn = self.clef(canvas, system, part.reading(), true, clef.staff, x)?;
        canvas.hide(false);
        let right = drawn.right;
        part.clef_change = Some(ClefChange {
            tick: clef.tick,
            left: drawn.left,
        });
        part.changes.push(drawn);
        Some(right)
    }
}
