use std::time::Duration;

use diana_clock_spi::Waiter;
use diana_log_spi::{debug, info};
use diana_music::{Event, Time};

use crate::MidiPlayer;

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
        Musician::at(self.events.iter().map(length_of).sum())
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
    pub fn play(mut self, waiter: &mut dyn Waiter) {
        let bar = self.time.bar_sixty_fourths().max(1);
        let total: u32 = self.events.iter().map(length_of).sum();
        let bar_count = total.div_ceil(bar);
        let struck = self
            .events
            .iter()
            .filter(|event| matches!(event, Event::Note(..)))
            .count();
        info!("{}: playing {struck} notes", self.name);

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

            let pitch = match *event {
                Event::Note(pitch, _) | Event::TiedNote(pitch, _) => Some(pitch.midi_note_number()),
                Event::Rest(_) => None,
            };
            let continues_tie = held_from_tie && pitch.is_some() && pitch == sounding;
            if !continues_tie {
                if let Some(note_number) = sounding.take() {
                    self.player.note_off(note_number);
                }
                if let Some(note_number) = pitch {
                    self.player.note_on(note_number);
                    sounding = Some(note_number);
                }
            }
            held_from_tie = matches!(event, Event::TiedNote(..));

            position += length_of(event);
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

fn length_of(event: &Event) -> u32 {
    match *event {
        Event::Note(_, length) | Event::TiedNote(_, length) | Event::Rest(length) => {
            length.sixty_fourths()
        }
    }
}
