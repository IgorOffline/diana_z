use crate::{SignOffset, TimeMark};

/// Which part of a rehearsal mark is at its barline
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum MarkSide {
    /// It ends there
    Left,
    Middle,
    /// It starts there
    Right,
}

/// Where a mark is that stands between two lines of music
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum MarkLine {
    /// At the start of the second one
    #[default]
    Next,
    /// At the end of the first one
    Last,
    Both,
}

/// How a rehearsal mark is drawn, when that is not as usual
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub struct MarkLook {
    pub offset: SignOffset,
    /// None for the middle, or for the start at the start of a line
    pub side: Option<MarkSide>,
    /// Where it is at a new time signature; None when it is always at its barline
    pub at_time: Option<TimeMark>,
    pub line: MarkLine,
    /// Whether it is under all staves, and not over them
    pub is_under: bool,
}
