/// One of the different last parts of a repeat, each played in some of its passes: a first ending,
/// a second one and so on, each after the same music
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Ending {
    /// It is played in the passes from this one, counted from 1, to `last`
    pub first: u32,
    pub last: u32,
    /// How many passes the whole repeat has
    pub passes: u32,
}

impl Ending {
    /// Whether the music goes back to the start of the repeat after it, instead of going on
    pub fn goes_back(self) -> bool {
        self.last < self.passes
    }
}
