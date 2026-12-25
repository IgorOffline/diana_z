//! When each tick of the music is played

use std::time::Duration;

use diana_music::{Tempo, TempoChange};

/// Turns ticks into time, through all changes of tempo
pub(crate) struct Timeline {
    /// In order
    changes: Vec<TempoChange>,
}

impl Timeline {
    pub(crate) fn new(changes: Vec<TempoChange>) -> Timeline {
        Timeline { changes }
    }

    /// The moment `ticks` after the start of the music, which may be between two ticks
    pub(crate) fn at(&self, ticks: f64) -> Duration {
        let mut seconds = 0.0;
        let mut from = 0.0;
        let mut tempo = Tempo::DEFAULT;
        for change in &self.changes {
            let to = f64::from(change.at);
            if to >= ticks {
                break;
            }
            seconds += (to - from) * tempo.seconds_per_tick();
            from = to;
            tempo = change.tempo;
        }
        Duration::from_secs_f64(seconds + (ticks - from) * tempo.seconds_per_tick())
    }

    /// The tempo of what starts at this tick
    pub(crate) fn tempo(&self, tick: u32) -> Tempo {
        let mut tempo = Tempo::DEFAULT;
        for change in &self.changes {
            if change.at > tick {
                break;
            }
            tempo = change.tempo;
        }
        tempo
    }
}
