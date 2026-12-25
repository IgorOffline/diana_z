/// How long a note or rest is without its dots, as Luna writes it: 4 is a quarter
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Duration {
    /// As long as two whole ones, also called a breve
    DoubleWhole,
    Whole,
    Half,
    Quarter,
    Eighth,
    Sixteenth,
    ThirtySecond,
    SixtyFourth,
    HundredTwentyEighth,
}

impl Duration {
    /// So that a 64th lasts 1260 ticks, or 4 * 5 * 7 * 9: two dots (1260 + 630 + 315) and
    /// tuplets of 3, 5, 6, 7, 9 and more notes still divide it evenly; a 128th of 630 has only one
    const TICKS_PER_WHOLE: u32 = 80640;

    /// The number it is written with, in Luna and in time signatures: a quarter is 4; 0 for a
    /// double whole, which has none: Luna writes it \breve, and no time signature counts it
    pub const fn number(self) -> u32 {
        match self {
            Duration::DoubleWhole => 0,
            Duration::Whole => 1,
            Duration::Half => 2,
            Duration::Quarter => 4,
            Duration::Eighth => 8,
            Duration::Sixteenth => 16,
            Duration::ThirtySecond => 32,
            Duration::SixtyFourth => 64,
            Duration::HundredTwentyEighth => 128,
        }
    }

    /// How many ticks this duration lasts: a quarter is 20160
    ///
    /// They are so short that double-dotted 64ths, dotted 128ths and the notes of tuplets all last a
    /// whole number of them
    pub const fn ticks(self) -> u32 {
        match self {
            Duration::DoubleWhole => 2 * Duration::TICKS_PER_WHOLE,
            _ => Duration::TICKS_PER_WHOLE / self.number(),
        }
    }

    /// How many flags a single note has, or how many beams join it to its neighbors: 1 for an
    /// eighth, one more for each shorter duration up to 5 for a 128th, and 0 for a quarter or longer
    pub const fn beams(self) -> u32 {
        match self {
            Duration::DoubleWhole | Duration::Whole | Duration::Half | Duration::Quarter => 0,
            Duration::Eighth => 1,
            Duration::Sixteenth => 2,
            Duration::ThirtySecond => 3,
            Duration::SixtyFourth => 4,
            Duration::HundredTwentyEighth => 5,
        }
    }

    /// Whether its notes have a stem: all but the two longest ones
    pub const fn has_stem(self) -> bool {
        !matches!(self, Duration::DoubleWhole | Duration::Whole)
    }
}
