use crate::Event;

/// A dynamic, or the start or end of a hairpin, that comes while a note, chord or rest goes on
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Later {
    /// How long after the start of the note it comes: more than 0, and less than the note lasts
    pub ticks: u32,
    /// A silence that has the marks, and is as long as the wait for them
    pub marks: Event,
}
