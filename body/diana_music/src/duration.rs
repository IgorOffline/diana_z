/// How long a note or rest is without its dots, as Luna writes it: 4 is a quarter
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Duration {
    Whole,
    Half,
    Quarter,
    Eighth,
    Sixteenth,
    ThirtySecond,
    SixtyFourth,
}

impl Duration {
    /// So that a 64th lasts 12 ticks, which two dots (12 + 6 + 3) and a triplet (8) still divide
    /// evenly
    const TICKS_PER_WHOLE: u32 = 768;

    /// The number it is written with, in Luna and in time signatures: a quarter is 4
    pub const fn number(self) -> u32 {
        match self {
            Duration::Whole => 1,
            Duration::Half => 2,
            Duration::Quarter => 4,
            Duration::Eighth => 8,
            Duration::Sixteenth => 16,
            Duration::ThirtySecond => 32,
            Duration::SixtyFourth => 64,
        }
    }

    /// How many ticks this duration lasts: a quarter is 192
    ///
    /// A tick is a twelfth of a 64th note, so that double-dotted 64ths and the notes of triplets
    /// all last a whole number of them
    pub const fn ticks(self) -> u32 {
        Duration::TICKS_PER_WHOLE / self.number()
    }

    /// How many flags a single note has, or how many beams join it to its neighbors: 1 for an
    /// eighth, one more for each shorter duration up to 4 for a 64th, and 0 for a quarter or longer
    pub const fn beams(self) -> u32 {
        match self {
            Duration::Whole | Duration::Half | Duration::Quarter => 0,
            Duration::Eighth => 1,
            Duration::Sixteenth => 2,
            Duration::ThirtySecond => 3,
            Duration::SixtyFourth => 4,
        }
    }
}
