use std::sync::mpsc::{Receiver, RecvTimeoutError};
use std::time::{Duration, Instant};

use diana_clock_spi::Waiter;

/// Sleeps until the moment, or until the job is asked to stop
pub(crate) struct ChannelWaiter {
    pub(crate) started: Instant,
    /// Hears when its sender is dropped, which asks the job to stop
    pub(crate) stop_requested: Receiver<()>,
}

impl Waiter for ChannelWaiter {
    fn wait_until(&mut self, since_start: Duration) -> bool {
        let deadline: Instant = self.started + since_start;
        let remaining: Duration = deadline.saturating_duration_since(Instant::now());
        // Nothing is ever sent: the time runs out, or the sender is gone, which means stop
        self.stop_requested.recv_timeout(remaining) == Err(RecvTimeoutError::Timeout)
    }
}
