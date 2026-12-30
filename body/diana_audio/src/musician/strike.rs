//! How the notes and grace notes of the music are struck, and which notes that are

use std::time::Duration;

use diana_clock_spi::Waiter;
use diana_music::{Event, MidiNote, Pitch};

use crate::MidiPlayer;
use crate::articulation::{own_articulations, sounding_time};
use crate::loudness::{grace_velocities, own_velocity};
use crate::pedal::PedalState;
use crate::slide::slide_steps;
use crate::timeline::Timeline;

use super::{GRACE_PART, MOST_TAKEN, NoteEnd, change_notes};

/// Plays these notes from tick `from` to tick `to`, where it is as loud as `before` in front of
/// them and as `after` at the event that follows them, and waits until then; returns the
/// notes that a tie holds on into `next`, that event, or None when it was stopped
pub(super) fn play_grace(
    player: &mut MidiPlayer,
    waiter: &mut dyn Waiter,
    timeline: &Timeline,
    pedals: &mut PedalState,
    (notes, next): (&[Event], Option<&Event>),
    (from, to): (f64, f64),
    (before, after): (f64, f64),
) -> Option<Vec<MidiNote>> {
    let total = f64::from(written_ticks(notes));
    let mut done = 0;
    let mut held: Vec<MidiNote> = Vec::new();
    let velocities = grace_velocities(notes, before, after, player.instrument());
    for (index, note) in notes.iter().enumerate() {
        if let Some(instrument) = note.instrument() {
            player.play_as(instrument);
        }
        if let Some(middle_c) = note.transposition() {
            player.transpose(middle_c);
        }
        let mut sounding = midi_notes(note, note.pitches());
        for &each in &sounding {
            if !held.contains(&each) {
                let velocity = own_velocity(note, each, velocities[index]);
                player.note_on(each, velocity);
            }
        }
        let next = notes.get(index + 1).or(next);
        held = match next {
            Some(next) => midi_notes(note, &note.held_into(next)),
            None => Vec::new(),
        };
        let start = from + (to - from) * f64::from(done) / total;
        done += note.ticks();
        let end = from + (to - from) * f64::from(done) / total;
        let seconds_per_tick = timeline.tempo(start as u32).seconds_per_tick();
        let seconds = (end - start) * seconds_per_tick;
        let full = Duration::from_secs_f64(seconds);
        let part = sounding_time(note.articulations(), full).div_duration_f64(full);
        let sound_end = if part < 1.0 {
            start + part * (end - start)
        } else {
            end
        };
        let mut goes_on = true;
        for ended in early_ends(
            note,
            &held,
            (start, end - start),
            seconds_per_tick,
            sound_end,
        ) {
            goes_on = pedals.wait_until(ended.at, player, waiter, timeline);
            if !goes_on {
                break;
            }
            player.note_off(ended.note);
            sounding.retain(|&each| each != ended.note);
        }
        let times = (start, sound_end);
        for step in slide_steps(note, next, &held, times, 1.0 / seconds_per_tick) {
            goes_on = goes_on && pedals.wait_until(step.at, player, waiter, timeline);
            if !goes_on {
                break;
            }
            change_notes(player, &sounding, &step.notes, velocities[index]);
            sounding = step.notes;
        }
        goes_on = goes_on && pedals.wait_until(sound_end, player, waiter, timeline);
        for &each in &sounding {
            if !goes_on || !held.contains(&each) {
                player.note_off(each);
            }
        }
        if goes_on && sound_end < end {
            goes_on = pedals.wait_until(end, player, waiter, timeline);
        }
        if !goes_on {
            for &each in &held {
                player.note_off(each);
            }
            return None;
        }
    }
    Some(held)
}

/// The notes of `event` that end before `end` by articulations of their own, the soonest first,
/// when it starts at one tick and is so many ticks long; not those in `held`, which a tie holds on
///
/// None where the chord slides, as each of its notes goes on to the next chord there
pub(super) fn early_ends(
    event: &Event,
    held: &[MidiNote],
    (start, ticks): (f64, f64),
    seconds_per_tick: f64,
    end: f64,
) -> Vec<NoteEnd> {
    let mut early: Vec<NoteEnd> = Vec::new();
    if event.slides() {
        return early;
    }
    let full = Duration::from_secs_f64(ticks * seconds_per_tick);
    for note in midi_notes(event, event.pitches()) {
        let mut articulations = own_articulations(event, note);
        if articulations.is_empty() || held.contains(&note) {
            continue;
        }
        articulations.extend(event.articulations());
        let part = sounding_time(&articulations, full).div_duration_f64(full);
        let at = start + part * ticks;
        if part < 1.0 && at < end {
            let mut place = 0;
            while place < early.len() && early[place].at <= at {
                place += 1;
            }
            early.insert(place, NoteEnd { note, at });
        }
    }
    early
}

/// These grace notes, with every stroke of a tremolo as one of its own
pub(super) fn strokes(notes: &[Event]) -> Vec<Event> {
    let mut strokes: Vec<Event> = Vec::new();
    for note in notes {
        strokes.extend(note.strokes());
    }
    strokes
}

/// Whether these events are for drums: a voice has either only drums or only notes with a pitch
pub(super) fn has_drums(events: &[Event]) -> bool {
    for event in events {
        if !event.struck_drums().is_empty() {
            return true;
        }
    }
    false
}

/// How many notes these grace notes strike: not those that a tie between them holds on
pub(super) fn struck(notes: &[Event]) -> usize {
    let mut count = 0;
    for (index, note) in notes.iter().enumerate() {
        count += note.pitches().len();
        if let Some(after) = notes.get(index + 1) {
            count -= note.held_into(after).len();
        }
    }
    count
}

/// How many ticks these grace notes take from the event `giver`; 0 without any
pub(super) fn grace_ticks(notes: &[Event], giver: &Event) -> f64 {
    (GRACE_PART * f64::from(written_ticks(notes))).min(MOST_TAKEN * f64::from(giver.ticks()))
}

pub(super) fn written_ticks(notes: &[Event]) -> u32 {
    let mut ticks = 0;
    for note in notes {
        ticks += note.ticks();
    }
    ticks
}

/// These pitches of `event` as MIDI has them, or the drums written there, each one once: C sharp
/// and D flat are the same there, and so are the hi-hat and the closed hi-hat
pub(super) fn midi_notes(event: &Event, pitches: &[Pitch]) -> Vec<MidiNote> {
    let mut notes: Vec<MidiNote> = Vec::new();
    for &pitch in pitches {
        let note = event.midi_note(pitch);
        if !notes.contains(&note) {
            notes.push(note);
        }
    }
    notes
}
