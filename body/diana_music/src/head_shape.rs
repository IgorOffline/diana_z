/// The heads of notes; they are only drawn: when played these notes sound the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum HeadShape {
    Normal,
    /// An x, as for words that are spoken or a muted string
    Cross,
    /// As for harmonics, where a string is only touched
    Diamond,
    /// A slanting bar without an accidental, where only the rhythm counts, as in jazz
    Slash,
}
