use crate::Duration;

/// A time signature such as \time 7/4: seven beats a bar, each a quarter note
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Time {
    pub beats: u32,
    pub beat: Duration,
    /// How many beats are in each group, which has beams of its own: 2, 2 and 3 in \time 2,2,3 7/8;
    /// empty for the usual ones
    pub groups: &'static [u32],
}

impl Time {
    /// How long a bar lasts, in the ticks of [`Duration::ticks`]: 80640 in 4/4
    pub const fn bar_ticks(self) -> u32 {
        self.beats * self.beat.ticks()
    }
}
