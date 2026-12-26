use crate::{Accidental, Letter};

/// A note's pitch; octave 4 starts at middle C, which Luna writes c'
///
/// The octave is that of the letter: C flat 4 is written on middle C, and sounds like B 3
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Pitch {
    pub letter: Letter,
    pub accidental: Accidental,
    pub octave: i32,
}

impl Pitch {
    const SEMITONES_PER_OCTAVE: i32 = 12;
    const HIGHEST_MIDI_NOTE_NUMBER: i32 = 127;

    pub const fn new(letter: Letter, accidental: Accidental, octave: i32) -> Pitch {
        Pitch {
            letter,
            accidental,
            octave,
        }
    }

    /// 60 for middle C, kept within 0 to 127
    pub fn midi_note_number(self) -> u8 {
        let octave_starting_at_midi_zero: i32 = self.octave + 1;
        let number: i32 = octave_starting_at_midi_zero * Pitch::SEMITONES_PER_OCTAVE
            + self.letter.semitones_above_c()
            + self.accidental.semitones();
        number.clamp(0, Pitch::HIGHEST_MIDI_NOTE_NUMBER) as u8
    }

    /// The note so many steps of a C major scale higher, or lower when below 0, without any
    /// accidental
    pub fn natural_step(self, steps: i32) -> Pitch {
        const LETTERS: [Letter; 7] = [
            Letter::C,
            Letter::D,
            Letter::E,
            Letter::F,
            Letter::G,
            Letter::A,
            Letter::B,
        ];
        let index = self.diatonic_index() + steps;
        let letter = LETTERS[index.rem_euclid(7) as usize];
        Pitch::new(letter, Accidental::Natural, index.div_euclid(7))
    }

    /// How many steps of a C major scale it is above C0, without its accidental,
    /// so C sharp and C flat share one line or space on the staff
    pub const fn diatonic_index(self) -> i32 {
        self.octave * 7 + self.letter as i32
    }
}
