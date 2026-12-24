use std::time::Duration;

use diana_clock_spi::{Job, Waiter};
use diana_music::{Event, Time};
use log::{debug, info};

use crate::MidiPlayer;

/// Plays one part, at 72 quarter notes a minute
pub struct Musician {
    name: String,
    events: Vec<Event>,
    time: Time,
    player: MidiPlayer,
}

impl Musician {
    const QUARTER_NOTES_PER_MINUTE: f32 = 72.0;
    const SECONDS_PER_MINUTE: f32 = 60.0;
    const SIXTY_FOURTHS_PER_QUARTER: u32 = 16;

    pub fn new(name: &str, events: Vec<Event>, time: Time, player: MidiPlayer) -> Musician {
        Musician {
            name: name.to_string(),
            events,
            time,
            player,
        }
    }

    /// How long the whole part takes to play, from its first event to the end of its last
    pub fn duration(&self) -> Duration {
        Musician::at(self.sixty_fourths())
    }

    fn sixty_fourths(&self) -> u32 {
        let mut total: u32 = 0;
        for event in &self.events {
            total += event.length().sixty_fourths();
        }
        total
    }

    fn note_count(&self) -> usize {
        let mut count = 0;
        for event in &self.events {
            if event.pitch().is_some() && !event.is_tied() {
                count += 1;
            }
        }
        count
    }

    /// The moment `sixty_fourths` 64th notes after the start, at the musician's tempo
    fn at(sixty_fourths: u32) -> Duration {
        let quarter_note = Duration::from_secs_f32(
            Musician::SECONDS_PER_MINUTE / Musician::QUARTER_NOTES_PER_MINUTE,
        );
        quarter_note * sixty_fourths / Musician::SIXTY_FOURTHS_PER_QUARTER
    }

    /// Plays every event at its place in time: a note sounds until the next event starts, a tied
    /// note is held on into the next note instead of being struck again, a rest is silent
    pub fn play(&mut self, waiter: &mut dyn Waiter) {
        let bar = self.time.bar_sixty_fourths().max(1);
        let bar_count = self.sixty_fourths().div_ceil(bar);
        info!("{}: playing {} notes", self.name, self.note_count());

        let mut sounding: Option<u8> = None;
        let mut held_from_tie = false;
        let mut position: u32 = 0;
        let mut last_bar_logged: Option<u32> = None;
        let mut finished = true;
        for event in &self.events {
            let this_bar = position / bar;
            if last_bar_logged != Some(this_bar) {
                debug!("{}: bar {} of {bar_count}", self.name, this_bar + 1);
                last_bar_logged = Some(this_bar);
            }

            let mut note: Option<u8> = None;
            if let Some(pitch) = event.pitch() {
                note = Some(pitch.midi_note_number());
            }
            let continues_tie = held_from_tie && note.is_some() && note == sounding;
            if !continues_tie {
                if let Some(note_number) = sounding {
                    self.player.note_off(note_number);
                }
                if let Some(note_number) = note {
                    self.player.note_on(note_number);
                }
                sounding = note;
            }
            held_from_tie = event.is_tied();

            position += event.length().sixty_fourths();
            if !waiter.wait_until(Musician::at(position)) {
                finished = false;
                break;
            }
        }
        if let Some(note_number) = sounding {
            self.player.note_off(note_number);
        }

        if finished {
            info!("{}: finished all {bar_count} bars", self.name);
        } else {
            info!("{}: stopped before the end", self.name);
        }
    }
}

/// On a thread of its own a musician plays the whole part
impl Job for Musician {
    fn run(&mut self, waiter: &mut dyn Waiter) {
        self.play(waiter);
    }
}
