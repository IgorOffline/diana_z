/// A note of an event whose accidental is drawn even where the key or the bar already gives it, a
/// natural too: a reminder for whoever reads it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct ShownAccidental {
    /// Which one of the event's pitches, counted from 0
    pub note: usize,
    pub has_parentheses: bool,
}
