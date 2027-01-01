//! Small notes at the end of a note, such as after its trill: they are drawn like grace notes,
//! right in front of what comes next, also of a barline

use super::accidental::AccidentalMemory;
use super::canvas::Canvas;
use super::grace::{GraceLayout, GracePlace};
use super::note::Spot;
use super::placed::PlacedEvent;
use super::{Part, System};
use crate::Engraver;

/// Room in front of the small notes, and after them, in staff spaces, next to what they need
const BEFORE: f32 = 0.4;
const AFTER: f32 = 0.5;

impl Engraver {
    /// Draws the small notes of all events that end at this tick, from `x`; `written` has the
    /// accidentals of every staff
    ///
    /// Returns where what is after them goes, which is `x` when there are none; None when the font
    /// has no such glyph
    pub(super) fn after_graces(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        written: &mut [AccidentalMemory],
        tick: u32,
        x: f32,
    ) -> Option<f32> {
        let mut drawn: Vec<AfterGrace> = Vec::new();
        let mut room = 0.0_f32;
        for written in written.iter_mut() {
            written.set_now(tick);
        }
        for (index, part) in parts.iter().enumerate() {
            for (staff, written) in written.iter_mut().enumerate() {
                let mut placed: Vec<Option<&PlacedEvent>> = Vec::new();
                for voice in &part.voices {
                    let ended = voice.placed.ended_at(tick);
                    placed.push(ended.filter(|placed| {
                        placed.staff == staff && placed.event.after_grace().is_some()
                    }));
                }
                let lines = system.lines_of(staff);
                let mut graces = self.graces(lines, &placed, GracePlace::AtEnd, written)?;
                self.place_graces(lines, &mut graces, 0.0, &vec![0.0; placed.len()])?;
                for (voice, grace) in graces.voices.into_iter().enumerate() {
                    if let Some(grace) = grace {
                        room = room.max(grace.room);
                        drawn.push(AfterGrace {
                            part: index,
                            voice,
                            staff,
                            grace,
                        });
                    }
                }
            }
        }
        if drawn.is_empty() {
            return Some(x);
        }
        let space = system.lines.space;
        let end = x + BEFORE * space + room;
        for each in drawn {
            let at = Spot {
                x: end,
                staff: system.staves[each.staff],
            };
            let slide = parts[each.part].voices[each.voice].slide.take();
            let mut room = self.grace_notes(canvas, system, each.staff, &each.grace, at, slide)?;
            self.grace_marks(
                canvas,
                system.lines_of(each.staff),
                &each.grace,
                at,
                &mut room,
            )?;
            parts[each.staff].graces.push(room.around);
            let signs = each.grace.small_signs(at.x);
            if let Some(word_end) = self.small_word_end(system.lines, &signs)? {
                parts[each.staff].hairpin_end = word_end;
            }
            let voice = &mut parts[each.part].voices[each.voice];
            voice.ties.extend(room.ties);
            voice.slide = room.slide;
            if let Some(event) = voice.boxes.last_mut() {
                event.graces_right = room.around.right;
                event.small_notes = room.notes;
                event.signs_after = signs;
            }
        }
        Some(end + AFTER * space)
    }
}

/// The small notes of one event
struct AfterGrace {
    part: usize,
    voice: usize,
    staff: usize,
    grace: GraceLayout,
}
