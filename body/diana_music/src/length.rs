use crate::Duration;

/// How long a note or rest lasts: its duration and up to two dots, and whether it is in a triplet
///
/// Each dot adds half of what the previous one added: 4. is a quarter and an eighth
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Length {
    pub duration: Duration,
    pub dots: u8,
    /// None outside of a triplet
    pub triplet: Option<TripletPart>,
}

/// Where in its triplet a note or rest is
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum TripletPart {
    /// More of the triplet follows
    Inside,
    /// The triplet ends with it
    Last,
}

impl Length {
    pub const fn new(duration: Duration, dots: u8) -> Length {
        Length {
            duration,
            dots,
            triplet: None,
        }
    }

    /// The same length in a triplet that goes on after it
    pub const fn in_triplet(self) -> Length {
        self.with_triplet(TripletPart::Inside)
    }

    /// The same length as the last one of a triplet
    pub const fn ends_triplet(self) -> Length {
        self.with_triplet(TripletPart::Last)
    }

    const fn with_triplet(self, part: TripletPart) -> Length {
        Length {
            duration: self.duration,
            dots: self.dots,
            triplet: Some(part),
        }
    }

    /// How long it sounds, in the ticks of [`Duration::ticks`]: a quarter is 192, a dotted one
    /// 288, and one in a triplet 128, as three of them last as long as two plain ones
    pub const fn ticks(self) -> u32 {
        let base = self.duration.ticks();
        let mut total = base;
        let mut dot = 1;
        while dot <= self.dots as u32 {
            total += base >> dot;
            dot += 1;
        }
        if self.triplet.is_some() {
            total = total * 2 / 3;
        }
        total
    }
}
