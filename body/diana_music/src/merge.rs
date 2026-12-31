/// Two notes of two voices at the same height that share one place all the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum MergeKind {
    /// One has a filled head and the other an open one, but never a quarter note and a half note,
    /// which would then look the same
    DifferentHeads,
    /// One has more dots than the other
    DifferentDots,
}

/// From this event on, or only there, the notes of its staff share their places or do not
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct MergeChange {
    pub kind: MergeKind,
    pub is_on: bool,
    /// Whether it is only for the notes that start at this place in the music
    pub is_once: bool,
}
