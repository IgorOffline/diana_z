use std::time::Duration;

pub trait Waiter {
    fn wait_until(&mut self, since_start: Duration) -> bool;
}
