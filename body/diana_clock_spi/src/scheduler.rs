use crate::{Running, Waiter};

/// What a scheduler runs next to the rest of the program, on a thread of its own
pub trait Job: Send {
    /// Runs once, from start to end; the waiter says when to go on, or to stop
    fn run(&mut self, waiter: &mut dyn Waiter);
}

/// Starts jobs that run next to the rest of the program
pub trait Scheduler {
    fn start(&self, job: Box<dyn Job>) -> Box<dyn Running>;
}
