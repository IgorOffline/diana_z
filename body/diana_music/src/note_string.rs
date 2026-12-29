/// The string that one note is played on, as on a guitar; it is only drawn
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteString {
    /// Which one of the event's pitches, counted from 0
    pub note: usize,
    /// 1 is the highest one
    pub string: u8,
}
