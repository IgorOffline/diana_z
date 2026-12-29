use crate::{Duration, Length};

const SECONDS_PER_MINUTE: f64 = 60.0;

/// How fast music is: how many of its beats there are in a minute
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Tempo {
    pub beat: Length,
    pub per_minute: u32,
    /// The same number again, unless the tempo is a range, which is played at its middle
    pub fastest: u32,
}

impl Tempo {
    /// Until the music says how fast it is: 60 quarters a minute
    pub const DEFAULT: Tempo = Tempo::new(Length::new(Duration::Quarter, 0), 60);

    pub const fn new(beat: Length, per_minute: u32) -> Tempo {
        Tempo {
            beat,
            per_minute,
            fastest: per_minute,
        }
    }

    /// Anything from this tempo to a faster one, as in 72 - 80
    pub const fn up_to(self, fastest: u32) -> Tempo {
        Tempo { fastest, ..self }
    }

    pub fn is_range(self) -> bool {
        self.fastest > self.per_minute
    }

    /// How long one tick of [`Length::ticks`] lasts
    pub fn seconds_per_tick(self) -> f64 {
        let per_minute = f64::from(self.per_minute + self.fastest) / 2.0;
        SECONDS_PER_MINUTE / (per_minute * f64::from(self.beat.ticks()))
    }
}
