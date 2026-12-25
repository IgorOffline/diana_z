/// The last part of a repeat, which is another one in some of its passes: a first ending, a second
/// one and so on, each played after the same music
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Ending {
    /// It is played in the passes from this one, counted from 1, to `last`
    pub first: u32,
    pub last: u32,
    /// How many passes the whole repeat has
    pub passes: u32,
}

impl Ending {
    /// Whether the music goes back after it, and not on
    pub fn goes_back(self) -> bool {
        self.last < self.passes
    }
}
