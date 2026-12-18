use std::fmt::Arguments;
use std::sync::OnceLock;

#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Debug)]
pub enum Level {
    Error,
    Warn,
    Info,
    Debug,
    Trace,
}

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

#[macro_export]
macro_rules! error {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Error, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! warn {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Warn, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! info {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Info, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! debug {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Debug, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! trace {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Trace, module_path!(), format_args!($($message)+))
    };
}
