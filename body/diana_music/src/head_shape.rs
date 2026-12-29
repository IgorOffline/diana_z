/// The heads of notes; they are only drawn: when played these notes sound the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum HeadShape {
    Normal,
    /// An x, as for words that are spoken or a muted string
    Cross,
    /// As for harmonics, where a string is only touched
    Diamond,
    /// The same, but wider and filled for a quarter or shorter, as for a splash cymbal
    FilledDiamond,
    /// A narrow diamond, filled for a quarter or shorter, as for a Chinese cymbal
    ThinDiamond,
    /// As for a cowbell, filled for a quarter or shorter
    Triangle,
    /// An x in a circle, however long the note is
    CircledCross,
    /// A slanting bar without an accidental, where only the rhythm counts, as in jazz
    Slash,
}
