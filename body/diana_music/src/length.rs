use crate::Duration;

/// How long a note or rest lasts: its duration and up to two dots
///
/// Each dot adds half of what the previous one added: 4. is a quarter and an eighth
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Length {
    pub duration: Duration,
    pub dots: u8,
}

impl Length {
    pub const fn new(duration: Duration, dots: u8) -> Length {
        Length { duration, dots }
    }

    /// How many 64th notes this length lasts: a quarter is 16, a dotted quarter 24
    pub const fn sixty_fourths(self) -> u32 {
        let base = self.duration.sixteenths() * 4;
        let mut total = base;
        let mut dot = 1;
        while dot <= self.dots as u32 {
            total += base >> dot;
            dot += 1;
        }
        total
    }
}
