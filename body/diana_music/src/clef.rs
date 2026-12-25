use crate::{Accidental, Letter, Pitch};

/// The sign at the start of a staff, or where it changes, which says which line each note sits on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Clef {
    Treble,
    Alto,
    Tenor,
    Bass,
}

impl Clef {
    /// The note on the bottom line of the staff
    pub const fn bottom_line(self) -> Pitch {
        match self {
            Clef::Treble => Pitch::new(Letter::E, Accidental::Natural, 4),
            Clef::Alto => Pitch::new(Letter::F, Accidental::Natural, 3),
            Clef::Tenor => Pitch::new(Letter::D, Accidental::Natural, 3),
            Clef::Bass => Pitch::new(Letter::G, Accidental::Natural, 2),
        }
    }
}
