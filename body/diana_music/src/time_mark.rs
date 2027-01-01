/// Where a rehearsal mark is that goes by the start of a time signature, and not by its barline
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum TimeMark {
    /// It ends where the time signature starts
    Before,
    /// Its middle is there
    Over,
    /// It starts there too
    From,
}
