use std::time::Duration;

use diana_clock_spi::{Job, Waiter};
use diana_music::{Event, Meter, Pitch, TempoChange};
use log::{debug, info};

use crate::MidiPlayer;
use crate::articulation::sounding_time;
use crate::loudness::velocities;
use crate::timeline::Timeline;

/// Plays one part
pub struct Musician {
    name: String,
    events: Vec<Event>,
    meter: Meter,
    timeline: Timeline,
    player: MidiPlayer,
}

impl Musician {
    /// `events` are played one after another, so repeats must be written out already, as
    /// [`Score::unfolded`] does it; `meter` and `tempos` are those of that whole score, as
    /// [`Score::meter`] and [`Score::tempo_changes`] give them, so that all of its musicians stay
    /// together
    ///
    /// [`Score::unfolded`]: diana_music::Score::unfolded
    /// [`Score::meter`]: diana_music::Score::meter
    /// [`Score::tempo_changes`]: diana_music::Score::tempo_changes
    pub fn new(
        name: &str,
        events: Vec<Event>,
        meter: Meter,
        tempos: Vec<TempoChange>,
        player: MidiPlayer,
    ) -> Musician {
        Musician {
            name: name.to_string(),
            events,
            meter,
            timeline: Timeline::new(tempos),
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
            total += event.length().ticks();
        }
        total
    }

    /// How many notes are struck: each one of a chord counts, and a tied one only where it starts
    fn note_count(&self) -> usize {
        let mut count = 0;
        for (index, event) in self.events.iter().enumerate() {
            count += event.pitches().len() - self.held_at(index).len();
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

    /// The moment `ticks` after the start
    fn at(&self, ticks: u32) -> Duration {
        self.timeline.at(f64::from(ticks))
    }

    /// How much of its length the event sounds, which starts `start` ticks after the music does:
    /// 1 is all of it
    ///
    /// The tempo at its start decides, as in LilyPond, even when another one begins during it
    fn sounding_part(&self, event: &Event, start: u32) -> f64 {
        let ticks = f64::from(event.length().ticks());
        let tempo = self.timeline.tempo(start);
        let full = Duration::from_secs_f64(ticks * tempo.seconds_per_tick());
        sounding_time(event.articulations(), full).div_duration_f64(full)
    }

    /// Plays every event at its place in time: a note or chord sounds until the next event starts,
    /// a tied note is held on into the next one instead of being struck again, a rest is silent;
    /// dynamics, hairpins and accents say how hard each note is struck, and a staccato, say,
    /// ends it sooner
    pub fn play(&mut self, waiter: &mut dyn Waiter) {
        let start = self.meter.start();
        // As musicians count them: bar 1 is the first whole one, after the pickup
        let pickup_bars = if start == 0 { 0 } else { 1 };
        let bar_count = self.meter.bars(start + self.ticks()).len() - pickup_bars as usize;
        info!("{}: playing {} notes", self.name, self.note_count());

        let mut sounding: Vec<u8> = Vec::new();
        let velocities = velocities(&self.events);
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

            let held = note_numbers(&self.held_at(index));
            let notes = note_numbers(event.pitches());
            for &note_number in &sounding {
                if !held.contains(&note_number) {
                    self.player.note_off(note_number);
                }
            }
            for &note_number in &notes {
                if !held.contains(&note_number) {
                    self.player.note_on(note_number, velocities[index]);
                }
            }
            sounding = notes;

            let event_start = position - start;
            let part = self.sounding_part(event, event_start);
            if part < 1.0 {
                let end = f64::from(event_start) + part * f64::from(event.length().ticks());
                if !waiter.wait_until(self.timeline.at(end)) {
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

            position += event.length().ticks();
            if !waiter.wait_until(self.at(position - start)) {
                finished = false;
                break;
            }
        }
        for &note_number in &sounding {
            self.player.note_off(note_number);
        }

        if finished {
            info!("{}: finished all {bar_count} bars", self.name);
        } else {
            info!("{}: stopped before the end", self.name);
        }
    }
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
