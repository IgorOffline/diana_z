use crate::Letter;

/// A note's pitch; octave 4 starts at middle C, which Luna writes c'
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Pitch {
    pub letter: Letter,
    pub octave: i32,
    pub sharp: bool,
}

impl Pitch {
    const SEMITONES_PER_OCTAVE: i32 = 12;
    const HIGHEST_MIDI_NOTE_NUMBER: i32 = 127;

    pub const fn natural(letter: Letter, octave: i32) -> Pitch {
        Pitch {
            letter,
            octave,
            sharp: false,
        }
    }

    pub const fn sharp(letter: Letter, octave: i32) -> Pitch {
        Pitch {
            letter,
            octave,
            sharp: true,
        }
    }

    /// 60 for middle C, kept within 0 to 127
    pub fn midi_note_number(self) -> u8 {
        let octave_starting_at_midi_zero: i32 = self.octave + 1;
        let number: i32 = octave_starting_at_midi_zero * Pitch::SEMITONES_PER_OCTAVE
            + self.letter.semitones_above_c()
            + self.sharp as i32;
        number.clamp(0, Pitch::HIGHEST_MIDI_NOTE_NUMBER) as u8
    }

    /// How many steps of a C major scale it is above C0, without its sharp,
    /// so C sharp and C natural share one line or space on the staff
    pub const fn diatonic_index(self) -> i32 {
        self.octave * 7 + self.letter as i32
    }
}
