use std::fmt::Arguments;
use std::sync::OnceLock;

use crate::Level;

pub trait LogSink: Send + Sync {
    fn log(&self, level: Level, target: &str, message: Arguments<'_>);
}

static SINK: OnceLock<Box<dyn LogSink>> = OnceLock::new();

pub fn install<S: LogSink + 'static>(sink: S) -> bool {
    SINK.set(Box::new(sink)).is_ok()
}

#[doc(hidden)]
pub fn __log(level: Level, target: &str, message: Arguments<'_>) {
    if let Some(sink) = SINK.get() {
        sink.log(level, target, message);
    }
}
