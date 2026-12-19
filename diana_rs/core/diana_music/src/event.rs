use crate::{Length, Pitch};

/// One thing a musician plays: a note with its pitch and length, or a rest with its length
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Event {
    Note(Pitch, Length),

    /// A note held on into the next note
    TiedNote(Pitch, Length),

    Rest(Length),
}
