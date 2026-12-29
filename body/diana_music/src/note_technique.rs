use crate::Technique;

/// The sign over a chord that is for one of its notes
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteTechnique {
    /// Which one of the chord's pitches, counted from 0
    pub note: usize,
    pub technique: Technique,
}
