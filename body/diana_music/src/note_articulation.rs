use crate::Articulation;

/// The articulation of one note of a chord
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteArticulation {
    /// Which one of the chord's pitches, counted from 0
    pub note: usize,
    pub articulation: Articulation,
}
