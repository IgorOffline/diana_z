/// What is in front of a chord whose notes are played one after another, or are not
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Arpeggio {
    /// A wavy line: from the lowest note up
    Wave,
    /// The same with an arrow at its top
    ArrowUp,
    /// With an arrow at its bottom: from the highest note down
    ArrowDown,
    /// The notes are played together, whatever is around them
    Bracket,
    Parenthesis,
}
