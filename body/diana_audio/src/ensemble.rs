use diana_clock_spi::{Running, Scheduler};

use crate::Musician;

/// Musicians playing together, each on a thread of its own;
/// they stop when it is stopped or dropped
pub struct Ensemble {
    performances: Vec<Box<dyn Running>>,
}

impl Ensemble {
    pub fn perform(musicians: Vec<Musician>, scheduler: &dyn Scheduler) -> Ensemble {
        let mut performances: Vec<Box<dyn Running>> = Vec::new();
        for musician in musicians {
            performances.push(scheduler.start(Box::new(musician)));
        }
        Ensemble { performances }
    }

    pub fn stop(&mut self) {
        for performance in &mut self.performances {
            performance.stop();
        }
    }
}

impl Drop for Ensemble {
    fn drop(&mut self) {
        self.stop();
    }
}
