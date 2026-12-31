/// Where one note is played on the strings of a guitar or the like, for a staff that shows that
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteFret {
    /// Which one of the event's pitches, counted from 0
    pub note: usize,
    /// 1 is the highest one
    pub string: u8,
    /// 0 is the open string
    pub fret: u8,
}
