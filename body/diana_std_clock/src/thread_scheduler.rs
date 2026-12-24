use std::sync::mpsc::{self, Receiver, Sender};
use std::thread::{self, JoinHandle};
use std::time::Instant;

use diana_clock_spi::{Job, Running, Scheduler};

use crate::channel_waiter::ChannelWaiter;
use crate::thread_running::ThreadRunning;

/// Runs each job on a thread of its own
pub struct ThreadScheduler;

impl Scheduler for ThreadScheduler {
    fn start(&self, mut job: Box<dyn Job>) -> Box<dyn Running> {
        let (stop, stop_requested): (Sender<()>, Receiver<()>) = mpsc::channel();
        let thread: JoinHandle<()> = thread::spawn(move || {
            let mut waiter: ChannelWaiter = ChannelWaiter {
                started: Instant::now(),
                stop_requested,
            };
            job.run(&mut waiter);
        });
        Box::new(ThreadRunning {
            stop: Some(stop),
            thread: Some(thread),
        })
    }
}
