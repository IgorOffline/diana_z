/// The finger that plays one note of a chord
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteFinger {
    /// Which one of the chord's pitches, counted from 0
    pub note: usize,
    /// See [`crate::Event::with_finger`]
    pub finger: u8,
}
