#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Duration {
    Whole,
    Half,
    Quarter,
    Eighth,
    Sixteenth,
}

#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Symbol {
    Note(Duration),
    Rest(Duration),
}

impl Symbol {
    pub const NOTES: [Self; 5] = [
        Self::Note(Duration::Whole),
        Self::Note(Duration::Half),
        Self::Note(Duration::Quarter),
        Self::Note(Duration::Eighth),
        Self::Note(Duration::Sixteenth),
    ];

    pub const RESTS: [Self; 5] = [
        Self::Rest(Duration::Whole),
        Self::Rest(Duration::Half),
        Self::Rest(Duration::Quarter),
        Self::Rest(Duration::Eighth),
        Self::Rest(Duration::Sixteenth),
    ];
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Letter {
    C,
    D,
    E,
    F,
    G,
    A,
    B,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Pitch {
    pub letter: Letter,
    pub octave: i32,
    pub sharp: bool,
}

impl Letter {
    const fn semitones_above_c(self) -> i32 {
        match self {
            Letter::C => 0,
            Letter::D => 2,
            Letter::E => 4,
            Letter::F => 5,
            Letter::G => 7,
            Letter::A => 9,
            Letter::B => 11,
        }
    }
}

impl Pitch {
    const SEMITONES_PER_OCTAVE: i32 = 12;
    const HIGHEST_MIDI_NOTE_NUMBER: i32 = 127;

    pub const fn natural(letter: Letter, octave: i32) -> Self {
        Self {
            letter,
            octave,
            sharp: false,
        }
    }

    pub const fn sharp(letter: Letter, octave: i32) -> Self {
        Self {
            letter,
            octave,
            sharp: true,
        }
    }

    pub fn midi_note_number(self) -> u8 {
        let octave_starting_at_midi_zero: i32 = self.octave + 1;
        let number: i32 = octave_starting_at_midi_zero * Pitch::SEMITONES_PER_OCTAVE
            + self.letter.semitones_above_c()
            + self.sharp as i32;
        number.clamp(0, Pitch::HIGHEST_MIDI_NOTE_NUMBER) as u8
    }

    pub const fn diatonic_index(self) -> i32 {
        self.octave * 7 + self.letter as i32
    }
}

pub const D_MAJOR: [Pitch; 7] = [
    Pitch::natural(Letter::D, 3),
    Pitch::natural(Letter::E, 3),
    Pitch::sharp(Letter::F, 3),
    Pitch::natural(Letter::G, 3),
    Pitch::natural(Letter::A, 3),
    Pitch::natural(Letter::B, 3),
    Pitch::sharp(Letter::C, 4),
];

pub const D3: Pitch = Pitch::natural(Letter::D, 3);
pub const D4: Pitch = Pitch::natural(Letter::D, 4);

pub fn repeat(pitches: &[Pitch], times: u32) -> Vec<Pitch> {
    (0..times).flat_map(|_| pitches.iter().copied()).collect()
}

pub fn alternate(first: Pitch, second: Pitch, length: usize) -> Vec<Pitch> {
    [first, second].into_iter().cycle().take(length).collect()
}
