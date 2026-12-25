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
    /// The one that starts here
    Slur,
    /// The longer slur, around others, that starts here
    Phrase,
    /// The trill with a wavy line that starts here
    TrillLine,
    /// The words with a dashed line that start here
    WordsLine,
    /// Above for one that goes up
    Stem,
    /// Those of all its notes to the next one
    Tie,
}
