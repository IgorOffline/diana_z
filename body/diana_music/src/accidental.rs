/// How far a note is raised or lowered from the letter it is written with
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Accidental {
    DoubleFlat,
    /// Three quarter tones lower
    FlatAndHalf,
    Flat,
    /// A quarter tone lower
    HalfFlat,
    Natural,
    /// A quarter tone higher
    HalfSharp,
    Sharp,
    /// Three quarter tones higher
    SharpAndHalf,
    DoubleSharp,
}

impl Accidental {
    /// 2 for a sharp, which is a semitone, -2 for a flat, 0 for a natural
    pub const fn quarter_tones(self) -> i32 {
        match self {
            Accidental::DoubleFlat => -4,
            Accidental::FlatAndHalf => -3,
            Accidental::Flat => -2,
            Accidental::HalfFlat => -1,
            Accidental::Natural => 0,
            Accidental::HalfSharp => 1,
            Accidental::Sharp => 2,
            Accidental::SharpAndHalf => 3,
            Accidental::DoubleSharp => 4,
        }
    }

    /// Whether it is between two keys of a piano
    pub const fn is_between_keys(self) -> bool {
        self.quarter_tones() % 2 != 0
    }
}
