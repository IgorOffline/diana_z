/// How long a note or rest is without its dots, as written: 4 is a quarter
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
}
