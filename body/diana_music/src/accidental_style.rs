/// Which notes have an accidental; they are only drawn: when played these notes sound the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum AccidentalStyle {
    /// Those that differ from the key, or from the last accidental at their height in the bar
    Default,
    /// Those too that differ from the last note with that letter in the bar, in any octave, or from
    /// the last one at their height in the bar before
    Modern,
    /// The same, with these further ones in parentheses
    ModernCautionary,
    /// All that differ from the key, and no others: an accidental is only for its own note
    Forget,
    /// All, also those without a sharp or flat, as in music without a key
    Dodecaphonic,
}
