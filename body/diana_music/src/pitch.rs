use crate::{Accidental, Letter, MidiNote};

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
    pub const MIDDLE_C: Pitch = Pitch::new(Letter::C, Accidental::Natural, 4);
    const SEMITONES_PER_OCTAVE: i32 = 12;

    pub const fn new(letter: Letter, accidental: Accidental, octave: i32) -> Pitch {
        Pitch {
            letter,
            accidental,
            octave,
        }
    }

    /// Number 60 for middle C, kept within what MIDI has
    pub fn midi_note(self) -> MidiNote {
        let octave_starting_at_midi_zero: i32 = self.octave + 1;
        let natural: i32 = octave_starting_at_midi_zero * Pitch::SEMITONES_PER_OCTAVE
            + self.letter.semitones_above_c();
        MidiNote::from_quarter_tones(2 * natural + self.accidental.quarter_tones())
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
