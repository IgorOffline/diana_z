use std::time::Duration;

use diana_clock_spi::{Job, Waiter};
use diana_music::{Event, KeyChange, Meter, PedalChange, Pitch, TempoChange};
use log::{debug, info};

use crate::MidiPlayer;
use crate::articulation::sounding_time;
use crate::loudness::velocities;
use crate::ornament::{OrnamentNote, ornaments};
use crate::pedal::PedalState;
use crate::timeline::Timeline;

/// How much of its written length a grace note sounds
const GRACE_PART: f64 = 9.0 / 40.0;

/// How much, at most, all the grace notes at one place take of the event they take their time from
const MOST_TAKEN: f64 = 0.5;

/// Plays one part
pub struct Musician {
    name: String,
    /// With every stroke of a tremolo as one of its own
    events: Vec<Event>,
    meter: Meter,
    timeline: Timeline,
    pedals: Vec<PedalChange>,
    keys: Vec<KeyChange>,
    player: MidiPlayer,
}

impl Musician {
    /// `events` are played one after another, so repeats must be written out already, as
    /// [`Score::unfolded`] does it, and every other voice needs a musician of its own, see
    /// [`voices`]; `meter` and `tempos` are those of that whole score, as
    /// [`Score::meter`] and [`Score::tempo_changes`] give them, so that all of its musicians stay
    /// together; `pedals` and `keys` are those of the whole staff, from [`pedal_changes`] and
    /// [`Staff::key_changes`]
    ///
    /// [`Score::unfolded`]: diana_music::Score::unfolded
    /// [`voices`]: diana_music::voices
    /// [`pedal_changes`]: diana_music::pedal_changes
    /// [`Staff::key_changes`]: diana_music::Staff::key_changes
    /// [`Score::meter`]: diana_music::Score::meter
    /// [`Score::tempo_changes`]: diana_music::Score::tempo_changes
    pub fn new(
        name: &str,
        events: Vec<Event>,
        meter: Meter,
        tempos: Vec<TempoChange>,
        pedals: Vec<PedalChange>,
        keys: Vec<KeyChange>,
        player: MidiPlayer,
    ) -> Musician {
        let mut strokes: Vec<Event> = Vec::new();
        for event in &events {
            strokes.extend(event.strokes());
        }
        Musician {
            name: name.to_string(),
            events: strokes,
            meter,
            timeline: Timeline::new(tempos),
            pedals,
            keys,
            player,
        }
    }

    /// How long the whole part takes to play, from its first event to the end of its last
    pub fn duration(&self) -> Duration {
        self.at(self.ticks())
    }

    fn ticks(&self) -> u32 {
        let mut total: u32 = 0;
        for event in &self.events {
            total += event.ticks();
        }
        total
    }

    /// How many notes are struck: each one of a chord counts, and a tied one only where it starts
    fn note_count(&self) -> usize {
        let mut count = 0;
        for (index, event) in self.events.iter().enumerate() {
            count += event.pitches().len() - self.held_at(index).len();
            for grace in [event.grace(), event.after_grace()].into_iter().flatten() {
                for note in &grace.notes {
                    count += note.pitches().len();
                }
            }
        }
        count
    }

    /// The pitches of the event at `index` that a tie before it holds on, so they already sound
    fn held_at(&self, index: usize) -> Vec<Pitch> {
        if index == 0 {
            return Vec::new();
        }
        self.events[index - 1].held_into(&self.events[index])
    }

    /// The pitches of the event at `index` that a tie holds on into the next one
    fn held_after(&self, index: usize) -> Vec<Pitch> {
        if index + 1 == self.events.len() {
            return Vec::new();
        }
        self.events[index].held_into(&self.events[index + 1])
    }

    /// The grace notes that are played at the end of the event at `index`: its own ones there, and
    /// then those of the next event
    fn graces_at_end(&self, index: usize) -> Vec<Event> {
        let mut notes: Vec<Event> = Vec::new();
        if let Some(grace) = self.events[index].after_grace() {
            notes.extend_from_slice(&grace.notes);
        }
        if index + 1 < self.events.len()
            && let Some(grace) = self.events[index + 1].grace()
        {
            notes.extend_from_slice(&grace.notes);
        }
        notes
    }

    /// The moment `ticks` after the start
    fn at(&self, ticks: u32) -> Duration {
        self.timeline.at(f64::from(ticks))
    }

    /// How much of its length an event sounds that starts `start` ticks after the music does:
    /// 1 is all of it
    ///
    /// The tempo at its start decides, even when another one begins during it
    fn sounding_part(&self, event: &Event, start: u32) -> f64 {
        let ticks = f64::from(event.ticks());
        let tempo = self.timeline.tempo(start);
        let full = Duration::from_secs_f64(ticks * tempo.seconds_per_tick());
        sounding_time(event.articulations(), full).div_duration_f64(full)
    }

    /// Plays every event at its place in time: a note or chord sounds until the next event starts,
    /// a tied note is held on into the next one instead of being struck again, a rest is silent;
    /// dynamics, hairpins and accents say how hard each note is struck, and a staccato, for
    /// example, ends it sooner; what the pedal holds rings on;
    /// grace notes are played at the end of the event before them, or of the one that they are
    /// written after, which is as much shorter; the notes of an ornament share the time of theirs
    pub fn play(&mut self, waiter: &mut dyn Waiter) {
        let start = self.meter.start();
        // As musicians count them: bar 1 is the first whole one, after the pickup
        let pickup_bars = if start == 0 { 0 } else { 1 };
        let bar_count = self.meter.bars(start + self.ticks()).len() - pickup_bars as usize;
        info!("{}: playing {} notes", self.name, self.note_count());

        let mut sounding: Vec<u8> = Vec::new();
        let mut pedals = PedalState::new(self.pedals.clone());
        let velocities = velocities(&self.events);
        let ornaments = ornaments(&self.events, &self.meter, &self.keys);
        let mut position = start;
        let mut last_bar_logged: Option<u32> = None;
        let mut finished = true;
        for (index, event) in self.events.iter().enumerate() {
            let this_bar = self.meter.bar_at(position).index;
            if last_bar_logged != Some(this_bar) {
                if this_bar < pickup_bars {
                    debug!("{}: pickup", self.name);
                } else {
                    let number = this_bar + 1 - pickup_bars;
                    debug!("{}: bar {number} of {bar_count}", self.name);
                }
                last_bar_logged = Some(this_bar);
            }

            if index == 0
                && let Some(grace) = event.grace()
            {
                // There is nothing before it, so it starts later itself
                let times = (0.0, grace_ticks(&grace.notes, event));
                let velocity = velocities[0].grace_velocity;
                // Those of this event come with its own notes, after these
                let mut no_pedals = PedalState::new(Vec::new());
                if !play_grace(
                    &mut self.player,
                    waiter,
                    &self.timeline,
                    &mut no_pedals,
                    &grace.notes,
                    times,
                    velocity,
                ) {
                    finished = false;
                    break;
                }
            }

            let event_start = position - start;
            let part = self.sounding_part(event, event_start);
            let end = f64::from(event_start) + part * f64::from(event.ticks());
            let event_end = f64::from(event_start + event.ticks());
            let graces = self.graces_at_end(index);
            let grace_start = event_end - grace_ticks(&graces, event);

            let mut held = note_numbers(&self.held_at(index));
            let mut notes = note_numbers(event.pitches());
            let mut ornament_notes: Vec<OrnamentNote> = Vec::new();
            if let Some(ornament) = &ornaments[index] {
                let ticks_per_second = 1.0 / self.timeline.tempo(event_start).seconds_per_tick();
                ornament_notes = ornament.notes(
                    f64::from(event_start),
                    end.min(grace_start),
                    ticks_per_second,
                    !self.held_after(index).is_empty(),
                );
                let first = ornament_notes.remove(0).number;
                if first != ornament.note {
                    // It starts on a note next to the written one, which then does not sound, even
                    // where a tie would hold it on
                    held.retain(|&number| number != ornament.note);
                    replace(&mut notes, ornament.note, first);
                }
            }
            for &note_number in &sounding {
                if !held.contains(&note_number) {
                    self.player.note_off(note_number);
                }
            }
            let pedal_change = pedals.before_notes(&mut self.player, position - start);
            for &note_number in &notes {
                if !held.contains(&note_number) {
                    self.player.note_on(note_number, velocities[index].velocity);
                }
            }
            if let Some(change) = pedal_change {
                pedals.after_notes(&mut self.player, &change);
            }
            sounding = notes;

            if let Some(ornament) = &ornaments[index] {
                let chord = note_numbers(event.pitches());
                for note in &ornament_notes {
                    if !pedals.wait_until(note.at, &mut self.player, waiter, &self.timeline) {
                        finished = false;
                        break;
                    }
                    let mut next = chord.clone();
                    replace(&mut next, ornament.note, note.number);
                    change_notes(
                        &mut self.player,
                        &sounding,
                        &next,
                        velocities[index].velocity,
                    );
                    sounding = next;
                }
                if !finished {
                    break;
                }
            }
            if part < 1.0 && end < grace_start {
                if !pedals.wait_until(end, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                // What a tie holds on is as long as the note it is tied to
                let held_on = note_numbers(&self.held_after(index));
                for &note_number in &sounding {
                    if !held_on.contains(&note_number) {
                        self.player.note_off(note_number);
                    }
                }
                sounding = held_on;
            }

            position += event.ticks();
            if !graces.is_empty() {
                if !pedals.wait_until(grace_start, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                let held_on = note_numbers(&self.held_after(index));
                for &note_number in &sounding {
                    if !held_on.contains(&note_number) {
                        self.player.note_off(note_number);
                    }
                }
                sounding = held_on;
                let times = (grace_start, event_end);
                let velocity = velocities[index].end_velocity;
                if !play_grace(
                    &mut self.player,
                    waiter,
                    &self.timeline,
                    &mut pedals,
                    &graces,
                    times,
                    velocity,
                ) {
                    finished = false;
                    break;
                }
            } else if !pedals.wait_until(event_end, &mut self.player, waiter, &self.timeline) {
                finished = false;
                break;
            }
        }
        for &note_number in &sounding {
            self.player.note_off(note_number);
        }
        pedals.lift_all(&mut self.player);

        if finished {
            info!("{}: finished all {bar_count} bars", self.name);
        } else {
            info!("{}: stopped before the end", self.name);
        }
    }
}

/// Puts another note number in the place of this one, unless it is there already
fn replace(numbers: &mut Vec<u8>, old: u8, new: u8) {
    numbers.retain(|&number| number != old);
    if !numbers.contains(&new) {
        numbers.push(new);
    }
}

/// Ends the notes that are not among the next ones, and strikes those that are new
fn change_notes(player: &mut MidiPlayer, sounding: &[u8], next: &[u8], velocity: u8) {
    for &note_number in sounding {
        if !next.contains(&note_number) {
            player.note_off(note_number);
        }
    }
    for &note_number in next {
        if !sounding.contains(&note_number) {
            player.note_on(note_number, velocity);
        }
    }
}

/// Plays these notes from tick `from` to tick `to`, and waits until then; false when it was stopped
fn play_grace(
    player: &mut MidiPlayer,
    waiter: &mut dyn Waiter,
    timeline: &Timeline,
    pedals: &mut PedalState,
    notes: &[Event],
    (from, to): (f64, f64),
    velocity: u8,
) -> bool {
    let total = f64::from(written_ticks(notes));
    let mut done = 0;
    for note in notes {
        let numbers = note_numbers(note.pitches());
        for &note_number in &numbers {
            player.note_on(note_number, velocity);
        }
        done += note.ticks();
        let end = from + (to - from) * f64::from(done) / total;
        let goes_on = pedals.wait_until(end, player, waiter, timeline);
        for &note_number in &numbers {
            player.note_off(note_number);
        }
        if !goes_on {
            return false;
        }
    }
    true
}

/// How many ticks these grace notes take from the event `giver`; 0 without any
fn grace_ticks(notes: &[Event], giver: &Event) -> f64 {
    (GRACE_PART * f64::from(written_ticks(notes))).min(MOST_TAKEN * f64::from(giver.ticks()))
}

fn written_ticks(notes: &[Event]) -> u32 {
    let mut ticks = 0;
    for note in notes {
        ticks += note.ticks();
    }
    ticks
}

/// The MIDI note numbers of these pitches, each one once: C sharp and D flat share one
fn note_numbers(pitches: &[Pitch]) -> Vec<u8> {
    let mut numbers: Vec<u8> = Vec::new();
    for pitch in pitches {
        let number = pitch.midi_note_number();
        if !numbers.contains(&number) {
            numbers.push(number);
        }
    }
    numbers
}

/// On a thread of its own a musician plays the whole part
impl Job for Musician {
    fn run(&mut self, waiter: &mut dyn Waiter) {
        self.play(waiter);
    }
}
