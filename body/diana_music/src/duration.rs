/// How long a note or rest is without its dots, as Luna writes it: 4 is a quarter
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Duration {
    Whole,
    Half,
    Quarter,
    Eighth,
    Sixteenth,
}

impl Duration {
    /// How many sixteenth notes fit in this duration: a quarter is 4
    pub const fn sixteenths(self) -> u32 {
        match self {
            Duration::Whole => 16,
            Duration::Half => 8,
            Duration::Quarter => 4,
            Duration::Eighth => 2,
            Duration::Sixteenth => 1,
        }
    }

    /// How many ticks this duration lasts: a quarter is 48
    ///
    /// A tick is a third of a 64th note, so that double-dotted sixteenths and the notes of
    /// triplets all last a whole number of them
    pub const fn ticks(self) -> u32 {
        self.sixteenths() * 12
    }
}
