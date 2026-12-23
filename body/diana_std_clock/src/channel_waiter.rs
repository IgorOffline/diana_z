use std::sync::mpsc::{Receiver, RecvTimeoutError};
use std::time::{Duration, Instant};

use diana_clock_spi::Waiter;

pub(crate) struct ChannelWaiter {
    pub(crate) started: Instant,
    pub(crate) stop_requested: Receiver<()>,
}

impl Waiter for ChannelWaiter {
    fn wait_until(&mut self, since_start: Duration) -> bool {
        let deadline: Instant = self.started + since_start;
        let remaining: Duration = deadline.saturating_duration_since(Instant::now());
        matches!(
            self.stop_requested.recv_timeout(remaining),
            Err(RecvTimeoutError::Timeout)
        )
    }
}
