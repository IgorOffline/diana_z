use std::time::Duration;

/// How a job waits for the moment of its next step
pub trait Waiter {
    /// Waits until `since_start` after the job started;
    /// false when the job was asked to stop instead, and should end
    fn wait_until(&mut self, since_start: Duration) -> bool;
}
