use std::sync::mpsc::{self, Receiver, RecvTimeoutError, Sender};
use std::thread::{self, JoinHandle};
use std::time::{Duration, Instant};

use diana_clock_spi::{Job, Running, Scheduler, Waiter};
use diana_log_spi::error;

pub struct ThreadScheduler;

impl Scheduler for ThreadScheduler {
    fn start(&self, job: Job) -> Box<dyn Running> {
        let (stop, stop_requested): (Sender<()>, Receiver<()>) = mpsc::channel();
        let thread: JoinHandle<()> = thread::spawn(move || {
            let mut waiter: ChannelWaiter = ChannelWaiter {
                started: Instant::now(),
                stop_requested,
            };
            job(&mut waiter);
        });
        Box::new(ThreadRunning {
            stop: Some(stop),
            thread: Some(thread),
        })
    }
}

struct ChannelWaiter {
    started: Instant,
    stop_requested: Receiver<()>,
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

struct ThreadRunning {
    stop: Option<Sender<()>>,
    thread: Option<JoinHandle<()>>,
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
