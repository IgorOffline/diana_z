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
    /// The string of `pitches()[note]`
    NoteString(usize),
    /// The finger that plucks `pitches()[note]`, which is after the note without a side
    NotePluck(usize),
    Fermata,
    Bow,
    Slur,
    Phrase,
    TrillLine,
    WordsLine,
    Dynamic,
    /// A hairpin, or a word such as cresc. in place of it
    Hairpin,
    /// The number and bracket of each tuplet that starts here
    Tuplet,
    /// Above for one that goes up
    Stem,
    /// Those of all its notes to the next one
    Tie,
}
