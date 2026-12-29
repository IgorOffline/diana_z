/// A sign that a note or rest would have, but that is left out: it takes no room either, and all
/// sounds the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Omission {
    /// The flag or the beam at its end stays
    Stem,
    Flag,
    Dots,
    /// One in parentheses stays
    Accidental,
    /// Only the note or rest that a tuplet starts with counts for this and for its bracket
    TupletNumber,
    TupletBracket,
}
