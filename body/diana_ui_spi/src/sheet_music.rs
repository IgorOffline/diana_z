use std::time::Instant;

use crate::Sheet;

#[derive(Clone)]
pub struct SheetMusic {
    /// At least one
    pub pages: Vec<Sheet>,
    /// In order; empty when only keys turn the pages
    pub turns: Vec<TimedTurn>,
    pub close_at: Option<Instant>,
}

/// Shows this page from this moment on, whichever one is shown before
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TimedTurn {
    pub at: Instant,
    /// Counted from 0
    pub page: usize,
}
