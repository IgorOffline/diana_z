use crate::Duration;

/// How long a note or rest lasts: its duration and up to two dots, and whether it is in a tuplet
/// or lasts longer or shorter than it is written
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Length {
    pub duration: Duration,
    pub dots: u8,
    /// It lasts `times / parts` of what is written: 2 and 3 for two thirds, and mostly 1 and 1
    pub times: u32,
    pub parts: u32,
    pub tuplet: Option<Tuplet>,
    pub inner_tuplet: Option<Tuplet>,
    /// It lasts exactly so many ticks, whatever the rest says; 0 when it goes by the rest
    pub exact_ticks: u32,
}

/// The tuplet that a note or rest is in, such as a triplet
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Tuplet {
    /// How many notes last as long as `normal` plain ones: 3 in the time of 2 in a triplet
    pub notes: u32,
    pub normal: u32,
    /// Whether the tuplet ends with this one, or the voice does that has only a part of it
    pub is_last: bool,
    /// Whether it is written around the voice of this one: its number is only for other notes then
    pub is_part: bool,
}

impl Tuplet {
    const fn new(notes: u32, normal: u32, is_last: bool) -> Tuplet {
        Tuplet {
            notes,
            normal,
            is_last,
            is_part: false,
        }
    }

    /// The same for a voice inside of it
    const fn part(self) -> Tuplet {
        Tuplet {
            is_part: true,
            ..self
        }
    }
}

impl Length {
    pub const fn new(duration: Duration, dots: u8) -> Length {
        Length {
            duration,
            dots,
            times: 1,
            parts: 1,
            tuplet: None,
            inner_tuplet: None,
            exact_ticks: 0,
        }
    }

    /// Written the same, but `times / parts` as long
    pub const fn multiplied(self, times: u32, parts: u32) -> Length {
        Length {
            times,
            parts,
            ..self
        }
    }

    /// Written the same, but so many ticks long, as in a tuplet of 13 notes, which cannot all have
    /// the same number of them, or where each note is a little longer than the one before
    pub const fn lasting(self, ticks: u32) -> Length {
        Length {
            exact_ticks: ticks,
            ..self
        }
    }

    pub const fn is_multiplied(self) -> bool {
        self.times != self.parts || self.exact_ticks > 0 && self.tuplet.is_none()
    }

    /// The same length in a tuplet that goes on after it: `notes` such lengths last as long as
    /// `normal` plain ones
    pub const fn in_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            tuplet: Some(Tuplet::new(notes, normal, false)),
            ..self
        }
    }

    pub const fn ends_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            tuplet: Some(Tuplet::new(notes, normal, true)),
            ..self
        }
    }

    /// The same in a voice that the tuplet is written around, which does not show its number
    pub const fn in_part_of_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            tuplet: Some(Tuplet::new(notes, normal, false).part()),
            ..self
        }
    }

    pub const fn ends_part_of_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            tuplet: Some(Tuplet::new(notes, normal, true).part()),
            ..self
        }
    }

    /// The same length in another tuplet inside of its tuplet
    pub const fn in_inner_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            inner_tuplet: Some(Tuplet::new(notes, normal, false)),
            ..self
        }
    }

    pub const fn ends_inner_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            inner_tuplet: Some(Tuplet::new(notes, normal, true)),
            ..self
        }
    }

    pub const fn in_part_of_inner_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            inner_tuplet: Some(Tuplet::new(notes, normal, false).part()),
            ..self
        }
    }

    pub const fn ends_part_of_inner_tuplet(self, notes: u32, normal: u32) -> Length {
        Length {
            inner_tuplet: Some(Tuplet::new(notes, normal, true).part()),
            ..self
        }
    }

    /// Another duration in the same tuplets, which go on after it
    pub(crate) fn before_end(self, duration: Duration) -> Length {
        let mut length = Length::new(duration, 0);
        if let Some(tuplet) = self.tuplet {
            length = length.in_tuplet(tuplet.notes, tuplet.normal);
        }
        if let Some(inner) = self.inner_tuplet {
            length = length.in_inner_tuplet(inner.notes, inner.normal);
        }
        length
    }

    /// How long it sounds, in the ticks of [`Duration::ticks`]: a quarter is 20160, a dotted
    /// one 30240, and one in a triplet 13440, as three of them last as long as two plain ones
    pub const fn ticks(self) -> u32 {
        if self.exact_ticks > 0 {
            return self.exact_ticks;
        }
        let base = self.duration.ticks();
        let mut total = base;
        let mut dot = 1;
        while dot <= self.dots as u32 {
            total += base >> dot;
            dot += 1;
        }
        total = total * self.times / self.parts;
        if let Some(inner) = self.inner_tuplet {
            total = total * inner.normal / inner.notes;
        }
        if let Some(tuplet) = self.tuplet {
            total = total * tuplet.normal / tuplet.notes;
        }
        total
    }
}
