use crate::{Articulation, Technique};

/// Something at an event that can be on either side of it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Sign {
    Articulation(Articulation),
    /// `note_articulations()[index]` of the event
    NoteArticulation(usize),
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
    /// A longer slur, around others
    Phrase,
    /// Slurs that overlap others in the same voice: the one with this label ends at the next event
    /// that ends one with the same label
    LabeledSlur(u32),
    LabeledPhrase(u32),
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
    /// Those of its notes on lines: in the spaces over these, or under them
    Dots,
    /// Those of all its notes, where [`crate::Event::has_accidentals_outside`]
    Accidental,
}

impl Sign {
    /// Whether it is one of the longer slurs, around others
    pub fn is_phrase(self) -> bool {
        matches!(self, Sign::Phrase | Sign::LabeledPhrase(_))
    }
}
