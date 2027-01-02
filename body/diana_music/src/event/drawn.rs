use super::{Event, SlurPoint};
use crate::{Grace, Omission, Sign};

/// Slurs without their start, whose ends are to come
#[derive(Default)]
struct OpenSlurs {
    signs: Vec<Sign>,
    /// Those of the other voices, by their places
    others: Vec<OpenSlurs>,
}

/// The same events, which are those of one staff, without the slurs, words, dynamics and other
/// signs that they leave out: only for drawing them, as they would sound without these too
///
/// What needs its note to know that it is there, such as a tie, is still in them
#[must_use]
pub fn drawn_events(events: &[Event]) -> Vec<Event> {
    without_omitted(events, &mut OpenSlurs::default())
}

fn without_omitted(events: &[Event], open: &mut OpenSlurs) -> Vec<Event> {
    let mut drawn: Vec<Event> = Vec::new();
    for event in events {
        let mut event = event.clone();
        event.leave_out_slurs(&mut open.signs);
        event.leave_out_marks();
        for (index, voice) in event.other_voices.iter_mut().enumerate() {
            if index == open.others.len() {
                open.others.push(OpenSlurs::default());
            }
            *voice = without_omitted(voice, &mut open.others[index]);
        }
        drawn.push(event);
    }
    drawn
}

fn leave_out_ends(grace: &mut Option<Grace>, open: &mut Vec<Sign>) {
    if let Some(grace) = grace {
        for note in &mut grace.notes {
            note.leave_out_ends(open);
        }
    }
}

impl Event {
    /// Leaves out the ends of the slurs in `open`, and the slurs that start here if it says so
    fn leave_out_slurs(&mut self, open: &mut Vec<Sign>) {
        leave_out_ends(&mut self.grace, open);
        self.leave_out_ends(open);
        let mut starts: Vec<SlurPoint> = Vec::new();
        for &start in &self.slur_starts {
            let omission = if start.sign.is_phrase() {
                Omission::PhrasingSlur
            } else {
                Omission::Slur
            };
            if self.omits(omission) {
                open.push(start.sign);
            } else {
                starts.push(start);
            }
        }
        self.slur_starts = starts;
        leave_out_ends(&mut self.after_grace, open);
    }

    fn leave_out_ends(&mut self, open: &mut Vec<Sign>) {
        let mut ends: Vec<SlurPoint> = Vec::new();
        for &end in &self.slur_ends {
            if open.contains(&end.sign) {
                open.retain(|&sign| sign != end.sign);
            } else {
                ends.push(end);
            }
        }
        self.slur_ends = ends;
    }

    fn leave_out_marks(&mut self) {
        // An open hairpin still ends at a dynamic that is left out
        self.has_hairpin_end = self.ends_hairpin();
        if self.omits(Omission::DynamicText) {
            self.dynamic = None;
            self.dynamic_text.clear();
        }
        if self.omits(Omission::Hairpin) && self.hairpin_word.is_none() {
            self.hairpin = None;
        }
        for later in &mut self.laters {
            later.marks.leave_out_marks();
        }
        if self.omits(Omission::TextScript) {
            self.texts_over.clear();
            self.texts_under.clear();
        }
        if self.omits(Omission::Fingering) {
            self.fingers.clear();
            self.note_fingers.clear();
        }
        if self.omits(Omission::Script) {
            self.articulations.clear();
            self.note_articulations.clear();
            self.techniques.clear();
            self.note_techniques.clear();
            self.fermata = None;
            self.bow = None;
        }
    }
}
