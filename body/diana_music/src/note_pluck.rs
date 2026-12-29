/// The finger of the right hand that plucks one note, as on a guitar; it is only drawn
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NotePluck {
    /// Which one of the event's pitches, counted from 0
    pub note: usize,
    /// From 1, the thumb, to 5: p, i, m, a and x
    pub finger: u8,
}
