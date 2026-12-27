use crate::{Articulation, Technique};

/// Something at an event that can be on either side of it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Sign {
    Articulation(Articulation),
    Technique(Technique),
    /// `fingers()[index]` of the event
    Finger(usize),
    /// That of `pitches()[note]`
    NoteFinger(usize),
    Fermata,
    Bow,
    Slur,
    Phrase,
    TrillLine,
    WordsLine,
    /// Above for one that goes up
    Stem,
    /// Those of all its notes to the next one
    Tie,
}
