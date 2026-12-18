use crate::{Running, Waiter};

pub type Job = Box<dyn FnOnce(&mut dyn Waiter) + Send>;

pub trait Scheduler {
    fn start(&self, job: Job) -> Box<dyn Running>;
}
