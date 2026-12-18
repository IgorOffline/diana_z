use std::fmt::Arguments;

use diana_log_spi::{Level, LogSink};
use env_logger::Env;
use log::Record;

pub struct EnvLogger;

impl EnvLogger {
    const DEFAULT_FILTER: &'static str = "warn,diana=debug";

    pub fn install() {
        env_logger::Builder::from_env(Env::default().default_filter_or(EnvLogger::DEFAULT_FILTER))
            .init();
        diana_log_spi::install(EnvLogger);
    }

    fn to_log_level(level: Level) -> log::Level {
        match level {
            Level::Error => log::Level::Error,
            Level::Warn => log::Level::Warn,
            Level::Info => log::Level::Info,
            Level::Debug => log::Level::Debug,
            Level::Trace => log::Level::Trace,
        }
    }
}

impl LogSink for EnvLogger {
    fn log(&self, level: Level, target: &str, message: Arguments<'_>) {
        log::logger().log(
            &Record::builder()
                .level(EnvLogger::to_log_level(level))
                .target(target)
                .args(message)
                .build(),
        );
    }
}
