use crate::Pitch;

/// The second note of a trill, which it plays in turns with its own note
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TrillNote {
    /// Any pitch, also one below its own note
    pub pitch: Pitch,
    /// Whether its accidental is drawn even where it would not be needed
    pub shows_accidental: bool,
}
