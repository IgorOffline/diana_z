use crate::Duration;

/// A time signature such as \time 7/4: seven beats a bar, each a quarter note
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Time {
    pub beats: u32,
    pub beat: Duration,
}

impl Time {
    pub const fn bar_sixteenths(self) -> u32 {
        self.beats * self.beat.sixteenths()
    }

    pub const fn bar_sixty_fourths(self) -> u32 {
        self.bar_sixteenths() * 4
    }
}
