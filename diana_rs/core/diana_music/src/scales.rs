use crate::{Letter, Pitch};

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
