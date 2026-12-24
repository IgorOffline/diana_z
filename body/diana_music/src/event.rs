use crate::{Length, Pitch};

/// One thing a musician plays: a note with its pitch and length, or a rest with its length
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Event {
    Note(Pitch, Length),

    /// A note held on into the next note
    TiedNote(Pitch, Length),

    Rest(Length),
}

impl Event {
    /// None for a rest
    pub fn pitch(self) -> Option<Pitch> {
        match self {
            Event::Note(pitch, _) => Some(pitch),
            Event::TiedNote(pitch, _) => Some(pitch),
            Event::Rest(_) => None,
        }
    }

    pub fn length(self) -> Length {
        match self {
            Event::Note(_, length) => length,
            Event::TiedNote(_, length) => length,
            Event::Rest(length) => length,
        }
    }

    /// Whether it is a note held on into the next one
    pub fn is_tied(self) -> bool {
        match self {
            Event::TiedNote(_, _) => true,
            Event::Note(_, _) | Event::Rest(_) => false,
        }
    }
}
