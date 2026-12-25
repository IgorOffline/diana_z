use crate::{Accidental, Letter};

/// A key such as \key d \major: its tonic, without an octave, and its mode
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Key {
    pub letter: Letter,
    pub accidental: Accidental,
    pub mode: Mode,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Mode {
    Major,
    Minor,
}

impl Key {
    /// Sharps a major key has for each tonic letter, going around the circle of fifths from C
    const fn major_fifths(letter: Letter) -> i32 {
        match letter {
            Letter::C => 0,
            Letter::D => 2,
            Letter::E => 4,
            Letter::F => -1,
            Letter::G => 1,
            Letter::A => 3,
            Letter::B => 5,
        }
    }

    /// How many sharps (positive) or flats (negative) the key signature has:
    /// D major is 2, F major is -1, A minor is 0;
    /// a sharp on the tonic adds 7, and a flat takes 7 away, so B flat major is 5 - 7 = -2
    ///
    /// Past 7 either way the key needs double sharps or double flats, such as D sharp major
    pub const fn fifths(self) -> i32 {
        let major = Key::major_fifths(self.letter) + 7 * self.accidental.semitones();
        match self.mode {
            Mode::Major => major,
            // A minor key shares its signature with the major key a minor third above it
            Mode::Minor => major - 3,
        }
    }

    /// What the key signature does to `letter`: 1 for a sharp, -1 for a flat, 0 for neither
    pub const fn alteration(self, letter: Letter) -> i32 {
        let fifths = self.fifths();
        let mut index = 0;
        while index < 7 {
            if index < fifths && SHARPS_IN_ORDER[index as usize] as u8 == letter as u8 {
                return 1;
            }
            if index < -fifths && FLATS_IN_ORDER[index as usize] as u8 == letter as u8 {
                return -1;
            }
            index += 1;
        }
        0
    }
}

/// The order sharps are added to a key signature, and the order flats are
pub const SHARPS_IN_ORDER: [Letter; 7] = [
    Letter::F,
    Letter::C,
    Letter::G,
    Letter::D,
    Letter::A,
    Letter::E,
    Letter::B,
];
pub const FLATS_IN_ORDER: [Letter; 7] = [
    Letter::B,
    Letter::E,
    Letter::A,
    Letter::D,
    Letter::G,
    Letter::C,
    Letter::F,
];
