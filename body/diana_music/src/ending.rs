/// One of the different last parts of a repeat, each played in some of its passes: a first ending,
/// a second one and so on, each after the same music
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Ending {
    /// The passes it is played in, counted from 1, in order: from the first to the second of each
    ranges: Vec<(u32, u32)>,
    /// How many passes the whole repeat has
    passes: u32,
}

impl Ending {
    /// For the passes from `first` to `last` of a repeat that has this many
    pub fn new(first: u32, last: u32, passes: u32) -> Ending {
        Ending {
            ranges: vec![(first, last)],
            passes,
        }
    }

    /// The same, also for these passes, which come after the others and not right after them
    pub fn and(mut self, first: u32, last: u32) -> Ending {
        self.ranges.push((first, last));
        self
    }

    /// The first and the last one of all passes that follow each other, such as 1 to 3 and 5 to 5
    pub fn ranges(&self) -> &[(u32, u32)] {
        &self.ranges
    }

    /// How many passes the whole repeat has
    pub fn passes(&self) -> u32 {
        self.passes
    }

    pub fn plays(&self, pass: u32) -> bool {
        for &(first, last) in &self.ranges {
            if (first..=last).contains(&pass) {
                return true;
            }
        }
        false
    }

    /// Whether it is the one that is written first
    pub fn is_first(&self) -> bool {
        self.plays(1)
    }

    /// Whether the music goes back to the start of the repeat after it, the first time at least
    pub fn goes_back(&self) -> bool {
        self.ranges[0].0 < self.passes
    }

    /// In how many passes it is played
    pub(crate) fn count(&self) -> u32 {
        let mut count = 0;
        for &(first, last) in &self.ranges {
            count += last - first + 1;
        }
        count
    }
}
