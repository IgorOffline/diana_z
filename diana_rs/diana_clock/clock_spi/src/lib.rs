use std::time::Duration;

pub trait Waiter {
    fn wait_until(&mut self, since_start: Duration) -> bool;
}

pub type Job = Box<dyn FnOnce(&mut dyn Waiter) + Send>;

pub trait Running {
    fn stop(&mut self);
}

pub trait Scheduler {
    fn start(&self, job: Job) -> Box<dyn Running>;
}
