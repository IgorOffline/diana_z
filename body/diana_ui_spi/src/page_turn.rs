/// What a key does to the page that is shown
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum PageTurn {
    Next,
    Previous,
    First,
    Last,
}

impl PageTurn {
    /// The page to show instead of this one, counted from 0; there is nothing before the first one
    /// or after the last one of these `count` pages, so it stays there
    pub fn from(self, page: usize, count: usize) -> usize {
        let last = count.saturating_sub(1);
        match self {
            PageTurn::Next => (page + 1).min(last),
            PageTurn::Previous => page.saturating_sub(1),
            PageTurn::First => 0,
            PageTurn::Last => last,
        }
    }
}
