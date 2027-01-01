//! What is drawn around the notes of a system: the articulations at the stems, the numbers of
//! tuplets, the slurs, and the octave signs, words and pedals of each staff

use diana_music::Pedal;

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox};
use super::other_pedal::PedalEndPair;
use super::outer_mark::MarkChoice;
use super::part::{Part, Voice};
use super::slur::{OpenSlur, SlurGroup};
use super::system::System;
use crate::Engraver;

impl Engraver {
    /// Draws what is next to the notes of all staves: the beams that go on in the next system, the
    /// articulations at the stems, the numbers of tuplets, and the slurs; `end` is where the system
    /// ends
    pub(super) fn marks_at_notes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        end: f32,
    ) -> Option<()> {
        let mut unseen = Canvas::new();
        for (index, part) in parts.iter_mut().enumerate() {
            for voice in &mut part.voices {
                let is_left_out = voice.is_left_out(system, index);
                let canvas = if is_left_out {
                    &mut unseen
                } else {
                    &mut *canvas
                };
                self.beams(canvas, system, voice, Some(end))?;
            }
        }
        let mut graces: Vec<Vec<ChangeBox>> = Vec::new();
        for part in parts.iter() {
            graces.push(part.graces.clone());
        }
        let mut around = graces.clone();
        for (index, part) in parts.iter_mut().enumerate() {
            for voice in &mut part.voices {
                self.voice_marks(canvas, system, voice, &graces, MarkChoice::AtStem)?;
            }
            // The first voice is last, as only its slurs can go on around all of them
            for voice in part.voices.iter_mut().rev() {
                // A row has no tuplets, and a staff that is left out no slurs either
                let is_row = voice.is_on_rows(system, index);
                let canvas = if is_row { &mut unseen } else { &mut *canvas };
                let boxes = &mut voice.boxes;
                voice.tuplets = self.tuplets(canvas, system, boxes, voice.tuplets, end)?;
                let mut open: Vec<OpenSlur> = Vec::new();
                for is_phrase in [false, true] {
                    let slurs = SlurGroup {
                        is_phrase,
                        open: &voice.slurs,
                        end_x: end,
                    };
                    open.extend(super::slur::slurs(
                        canvas, system, boxes, &graces, &around, slurs,
                    ));
                }
                voice.slurs = open;
                voice.add_to(&mut around);
            }
        }
        Some(())
    }

    /// Draws these marks of one voice, on whichever staves it is; `around` is what is on each staff
    pub(super) fn voice_marks(
        &self,
        canvas: &mut Canvas,
        system: &System,
        voice: &mut Voice,
        around: &[Vec<ChangeBox>],
        which: MarkChoice,
    ) -> Option<()> {
        voice.boxes.sort_by_key(|each| each.staff);
        for boxes in voice
            .boxes
            .chunk_by_mut(|one, other| one.staff == other.staff)
        {
            let staff = boxes[0].staff;
            if system.is_left_out(staff) {
                continue;
            }
            let y = system.staves[staff];
            self.outer_marks(
                canvas,
                system.lines_of(staff),
                y,
                boxes,
                &around[staff],
                which,
            )?;
        }
        voice
            .boxes
            .sort_by(|one, other| one.column.total_cmp(&other.column));
        Some(())
    }

    /// Draws the octave signs, the words and the pedals of one staff, and adds them to its `room`;
    /// `end` is where the system ends
    pub(super) fn words_and_pedals(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        staff: usize,
        room: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let lines = system.lines_of(staff);
        let y = system.staves[staff];
        let mut voices: Vec<Vec<EventBox>> = Vec::new();
        for part in parts.iter() {
            for voice in &part.voices {
                let mut boxes = voice.boxes.clone();
                boxes.retain(|each| each.staff == staff);
                voices.push(boxes);
            }
        }
        let mut all = voices.concat();
        all.sort_by(|one, other| one.column.total_cmp(&other.column));
        let part = &mut parts[staff];
        let next = part.voices[0].placed.events.range(system.end..).next();
        let goes_on = next.is_some_and(|(&start, _)| part.readings.octaves_go_on(start));
        let open_end = goes_on.then_some(end);
        self.ottavas(canvas, lines, y, &all, room, open_end)?;
        for boxes in &voices {
            // Those of each voice are beyond those of the one before it
            self.texts(canvas, lines, y, boxes, room)?;
        }
        self.pedals(canvas, lines, y, &all, room)?;
        self.soft_pedal(canvas, lines, y, &all, room, end)?;
        for pedal in [Pedal::Sustain, Pedal::Sostenuto] {
            let ends = PedalEndPair {
                is_down: part.pedals_down.contains(&pedal),
                end,
                ends_music: system.is_last,
                next: part.pedal_from(pedal, system.end),
            };
            part.pedals_down.retain(|&each| each != pedal);
            if self.pedal_line(canvas, (lines, y), &all, room, pedal, ends)? {
                part.pedals_down.push(pedal);
            }
        }
        Some(())
    }
}
