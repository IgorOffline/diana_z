use crate::Duration;

/// A time signature such as \time 7/4: seven beats a bar, each a quarter note
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Time {
    pub beats: u32,
    pub beat: Duration,
}

impl Time {
    /// How long a bar lasts, in the ticks of [`Duration::ticks`]: 768 in 4/4
    pub const fn bar_ticks(self) -> u32 {
        self.beats * self.beat.ticks()
    }
}
