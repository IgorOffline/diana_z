use crate::{Accidental, Letter, Pitch};

/// The sign of a clef; each names the note on the line that it stands on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum ClefSign {
    /// The G over middle C
    G,
    /// Middle C
    C,
    /// The F under middle C
    F,
    /// Two for G next to each other: the G under middle C
    DoubleG,
    /// The same, but with one of them and an old sign for C
    TenorG,
    /// Two thick strokes, for drums; a note with a pitch is where the C clef on its line has it
    Percussion,
    /// The same as a tall box
    PercussionBox,
    /// The letters TAB, for a staff whose lines are strings
    Tab,
}

/// What is around the small number at a clef
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum ClefNumber {
    Plain,
    /// The octave is up to the player
    InParentheses,
    InBrackets,
}

/// The sign at the start of a staff, or where it changes, which says which line each note sits on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Clef {
    pub sign: ClefSign,
    /// The line that it stands on, in steps above the bottom line: 0, 2, 4, 6 or 8
    pub line: i32,
    /// How many octaves higher its notes are than without the small number at the sign:
    /// -1 with an 8 under it, 2 with a 15 over it, and 0 without one
    pub octaves: i32,
    /// How that number is written
    pub number: ClefNumber,
}

impl Clef {
    pub const TREBLE: Clef = Clef::new(ClefSign::G, 2);
    pub const DOUBLE_G: Clef = Clef::new(ClefSign::DoubleG, 2);
    pub const TENOR_G: Clef = Clef::new(ClefSign::TenorG, 2);
    pub const FRENCH: Clef = Clef::new(ClefSign::G, 0);
    pub const SOPRANO: Clef = Clef::new(ClefSign::C, 0);
    pub const MEZZO_SOPRANO: Clef = Clef::new(ClefSign::C, 2);
    pub const ALTO: Clef = Clef::new(ClefSign::C, 4);
    pub const TENOR: Clef = Clef::new(ClefSign::C, 6);
    pub const BARITONE: Clef = Clef::new(ClefSign::C, 8);
    /// Puts every note where the other baritone clef does, but with the sign for F
    pub const F_BARITONE: Clef = Clef::new(ClefSign::F, 4);
    pub const BASS: Clef = Clef::new(ClefSign::F, 6);
    pub const SUBBASS: Clef = Clef::new(ClefSign::F, 8);

    pub const PERCUSSION: Clef = Clef::new(ClefSign::Percussion, 4);
    pub const PERCUSSION_BOX: Clef = Clef::new(ClefSign::PercussionBox, 4);

    /// In the middle of its staff, however many lines that has
    pub const TAB: Clef = Clef::new(ClefSign::Tab, 4);

    const fn new(sign: ClefSign, line: i32) -> Clef {
        Clef {
            sign,
            line,
            octaves: 0,
            number: ClefNumber::Plain,
        }
    }

    /// The same clef with a small number at its sign: -1 for an 8 under it
    pub const fn with_octaves(self, octaves: i32) -> Clef {
        Clef {
            sign: self.sign,
            line: self.line,
            octaves,
            number: self.number,
        }
    }

    /// The same clef with this around its small number
    pub const fn with_number(self, number: ClefNumber) -> Clef {
        Clef {
            sign: self.sign,
            line: self.line,
            octaves: self.octaves,
            number,
        }
    }

    /// The note on the bottom line of the staff, as its [`Pitch::diatonic_index`]
    pub const fn bottom_line(self) -> i32 {
        let named = match self.sign {
            ClefSign::G => Pitch::new(Letter::G, Accidental::Natural, 4),
            ClefSign::DoubleG | ClefSign::TenorG => Pitch::new(Letter::G, Accidental::Natural, 3),
            ClefSign::C | ClefSign::Percussion | ClefSign::PercussionBox | ClefSign::Tab => {
                Pitch::new(Letter::C, Accidental::Natural, 4)
            }
            ClefSign::F => Pitch::new(Letter::F, Accidental::Natural, 3),
        };
        named.diatonic_index() - self.line + 7 * self.octaves
    }
}
