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

impl Pitch {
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
