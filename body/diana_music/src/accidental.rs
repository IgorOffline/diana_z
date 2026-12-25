/// How far a note is raised or lowered from the letter it is written with
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Accidental {
    DoubleFlat,
    Flat,
    Natural,
    Sharp,
    DoubleSharp,
}

impl Accidental {
    /// 1 for a sharp, -1 for a flat, 0 for a natural
    pub const fn semitones(self) -> i32 {
        match self {
            Accidental::DoubleFlat => -2,
            Accidental::Flat => -1,
            Accidental::Natural => 0,
            Accidental::Sharp => 1,
            Accidental::DoubleSharp => 2,
        }
    }
}
