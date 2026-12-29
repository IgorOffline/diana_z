use std::sync::mpsc::Sender;
use std::thread::JoinHandle;

use diana_clock_spi::Running;
use log::error;

/// A job on a thread of its own: dropping `stop` tells the thread to end, and stopping waits
/// until it has
pub(crate) struct ThreadRunning {
    pub(crate) stop: Option<Sender<()>>,
    pub(crate) thread: Option<JoinHandle<()>>,
}

impl Running for ThreadRunning {
    fn stop(&mut self) {
        self.stop = None;
        if let Some(thread) = self.thread.take() {
            let stopped_well = thread.join().is_ok();
            if !stopped_well {
                error!("A scheduled job stopped with a panic");
            }
        }
    }
}

impl Drop for ThreadRunning {
    fn drop(&mut self) {
        self.stop();
    }
}
