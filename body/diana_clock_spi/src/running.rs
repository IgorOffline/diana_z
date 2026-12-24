/// A job that a scheduler has started
pub trait Running {
    /// Asks the job to stop, and waits until it has
    fn stop(&mut self);
}
