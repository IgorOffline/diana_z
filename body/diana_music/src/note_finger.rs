/// Among the fingers, the thumb of a cellist, which lies across the strings; that of a pianist is 1
pub const THUMB: u8 = 10;

/// The finger that plays one note of a chord
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteFinger {
    /// Which one of the chord's pitches, counted from 0
    pub note: usize,
    /// See [`crate::Event::with_finger`]
    pub finger: u8,
}
