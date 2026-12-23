use env_logger::{Builder, Env};

pub struct EnvLogger;

impl EnvLogger {
    const DEFAULT_FILTER: &'static str = "warn,diana=debug";

    pub fn install() {
        Builder::from_env(Env::default().default_filter_or(EnvLogger::DEFAULT_FILTER)).init();
    }
}
