use std::collections::BTreeSet;

use crate::Event;

/// What one voice plays on one staff, from the start of the music to its end
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct StaffVoice {
    /// The place of the staff in its score, from 0; its pedals hold these notes
    pub staff: usize,
    pub events: Vec<Event>,
}

/// What each voice of the staff at this place of a score plays from start to end: the events
/// themselves when none of them starts other voices, and else those of the first voice, of the
/// second, and so on
///
/// The other voices rest while there are none of them; how loud the whole staff is, is at these
/// rests too; the events where there are several voices say so themselves; see [`pedal_changes`]
/// for the pedals, which are for all voices all the time
///
/// A voice that goes to another staff is there more than once, resting where it is not on that
/// staff: the pedals of the two may be different
///
/// [`pedal_changes`]: crate::pedal_changes
pub fn voices(events: &[Event], staff: usize) -> Vec<StaffVoice> {
    let mut first = Voice::new(staff);
    let mut most = 0;
    for event in events {
        most = most.max(event.other_voices().len());
    }
    let mut others = vec![Voice::new(staff); most];
    let mut position = 0;
    let mut voices_end = 0;
    for event in events {
        if !event.other_voices().is_empty() {
            voices_end = position + event.other_voices_ticks();
        }
        for (other, voice) in others.iter_mut().zip(event.other_voices()) {
            other.now = staff;
            for each in voice {
                other.end += each.ticks();
                other.add(each.clone().in_voices());
            }
        }
        let event = if position < voices_end {
            event.clone().in_voices()
        } else {
            event.clone()
        };
        let end = position + event.ticks();
        for other in &mut others {
            // One that plays here has its events already
            if other.end <= position {
                other.end = end;
                other.add(event.silent());
            }
        }
        first.add(event);
        position = end;
    }
    let mut voices = first.on_staves(staff);
    for other in others {
        voices.append(&mut other.on_staves(staff));
    }
    voices
}

/// A voice, on whichever staves it is
#[derive(Clone)]
struct Voice {
    events: Vec<Event>,
    /// The staff of each event
    staves: Vec<usize>,
    /// The staff that the next event is on, unless it says otherwise
    now: usize,
    /// Where its last event ends; only for the voices next to the first one
    end: u32,
}

impl Voice {
    fn new(staff: usize) -> Voice {
        Voice {
            events: Vec::new(),
            staves: Vec::new(),
            now: staff,
            end: 0,
        }
    }

    fn add(&mut self, event: Event) {
        self.now = event.staff().unwrap_or(self.now);
        self.staves.push(self.now);
        self.events.push(event);
    }

    /// One for each staff that has notes of it, or only its `own` when there are none at all
    fn on_staves(&self, own: usize) -> Vec<StaffVoice> {
        let mut with_notes: BTreeSet<usize> = BTreeSet::new();
        for (event, &staff) in self.events.iter().zip(&self.staves) {
            if !event.is_rest() {
                with_notes.insert(staff);
            }
        }
        if with_notes.is_empty() {
            with_notes.insert(own);
        }
        let mut voices: Vec<StaffVoice> = Vec::new();
        for staff in with_notes {
            let mut events: Vec<Event> = Vec::new();
            for (event, &on) in self.events.iter().zip(&self.staves) {
                events.push(if on == staff {
                    event.clone()
                } else {
                    event.silent()
                });
            }
            voices.push(StaffVoice { staff, events });
        }
        voices
    }
}
