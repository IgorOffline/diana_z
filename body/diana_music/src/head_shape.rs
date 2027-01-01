use crate::ScaleStep;

/// The heads of notes; they are only drawn: when played these notes sound the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum HeadShape {
    Normal,
    /// As in old music, where a breve is square; shorter notes have the usual ones
    Square,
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
    /// The number of a fret, on the line of its string
    Fret(u8),
    /// The same between ⟨ ⟩, where the string is only touched
    HarmonicFret(u8),
    /// An x in place of that number, on a muted string, however long the note is
    MutedString,
    /// That of a step, by which singers see the place of the note in the scale
    Scale(ScaleStep),
}
