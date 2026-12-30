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
    /// Those of Modern, and further ones for notes that differ from the key, where the last note at
    /// their height in the bar is not right before them
    NeoModern,
    NeoModernCautionary,
    /// Those of Default, and in parentheses those of the bar before and all further ones that are
    /// in the key or in the bar already, but for a note right after one at the same height
    Teaching,
    /// Those of Modern, where the notes of all staves of a piano count
    Piano,
    PianoCautionary,
    /// All that differ from the key, and no others: an accidental is only for its own note
    Forget,
    /// All, also those without a sharp or flat, as in music without a key
    Dodecaphonic,
}
