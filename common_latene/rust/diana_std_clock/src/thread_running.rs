use std::sync::mpsc::Sender;
use std::thread::JoinHandle;

use diana_clock_spi::Running;
use diana_log_spi::error;

pub(crate) struct ThreadRunning {
    pub(crate) stop: Option<Sender<()>>,
    pub(crate) thread: Option<JoinHandle<()>>,
}

impl Running for ThreadRunning {
    fn stop(&mut self) {
        self.stop = None;
        if let Some(thread) = self.thread.take()
            && thread.join().is_err()
        {
            error!("A scheduled job stopped with a panic");
        }
    }
}

impl Drop for ThreadRunning {
    fn drop(&mut self) {
        self.stop();
    }
}
