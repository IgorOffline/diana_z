use std::time::Duration;

use diana_clock_spi::Waiter;
use diana_log_spi::{debug, info};
use diana_music::Pitch;

use crate::MidiPlayer;

pub struct Musician {
    name: String,
    pitches: Vec<Pitch>,
    bar_length: usize,
    player: MidiPlayer,
}

impl Musician {
    const QUARTER_NOTES_PER_MINUTE: f32 = 72.0;
    const SECONDS_PER_MINUTE: f32 = 60.0;

    pub fn new(name: &str, pitches: Vec<Pitch>, bar_length: usize, player: MidiPlayer) -> Musician {
        Musician {
            name: name.to_string(),
            pitches,
            bar_length: bar_length.max(1),
            player,
        }
    }

    fn quarter_note() -> Duration {
        Duration::from_secs_f32(Musician::SECONDS_PER_MINUTE / Musician::QUARTER_NOTES_PER_MINUTE)
    }

    pub(crate) fn play(mut self, waiter: &mut dyn Waiter) {
        let bar_count: usize = self.pitches.len().div_ceil(self.bar_length);
        info!("{}: playing {} notes", self.name, self.pitches.len());

        let mut sounding_note: Option<u8> = None;
        let mut finished: bool = true;
        for (index, pitch) in self.pitches.iter().enumerate() {
            if index % self.bar_length == 0 {
                debug!(
                    "{}: bar {} of {bar_count}",
                    self.name,
                    index / self.bar_length + 1
                );
            }
            if let Some(note_number) = sounding_note {
                self.player.note_off(note_number);
            }
            let note_number: u8 = pitch.midi_note_number();
            self.player.note_on(note_number);
            sounding_note = Some(note_number);

            let note_end: Duration = Musician::quarter_note() * (index as u32 + 1);
            if !waiter.wait_until(note_end) {
                finished = false;
                break;
            }
        }
        if let Some(note_number) = sounding_note {
            self.player.note_off(note_number);
        }

        if finished {
            info!("{}: finished all {bar_count} bars", self.name);
        } else {
            info!("{}: stopped before the end", self.name);
        }
    }
}
