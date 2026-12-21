use diana_clock_spi::{Running, Scheduler};

use crate::Musician;

pub struct Ensemble {
    performances: Vec<Box<dyn Running>>,
}

impl Ensemble {
    pub fn perform(musicians: Vec<Musician>, scheduler: &dyn Scheduler) -> Ensemble {
        let performances: Vec<Box<dyn Running>> = musicians
            .into_iter()
            .map(|musician| scheduler.start(Box::new(move |waiter| musician.play(waiter))))
            .collect();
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
