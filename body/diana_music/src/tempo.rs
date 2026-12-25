use crate::{Duration, Length};

const SECONDS_PER_MINUTE: f64 = 60.0;

/// How fast music is: how many of its beats there are in a minute
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Tempo {
    pub beat: Length,
    pub per_minute: u32,
}

impl Tempo {
    /// Until the music says how fast it is, the same as in LilyPond's MIDI files
    pub const DEFAULT: Tempo = Tempo::new(Length::new(Duration::Quarter, 0), 60);

    pub const fn new(beat: Length, per_minute: u32) -> Tempo {
        Tempo { beat, per_minute }
    }

    /// How long one tick of [`Length::ticks`] lasts
    pub fn seconds_per_tick(self) -> f64 {
        SECONDS_PER_MINUTE / (f64::from(self.per_minute) * f64::from(self.beat.ticks()))
    }
}
