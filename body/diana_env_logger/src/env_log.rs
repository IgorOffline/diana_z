use env_logger::{Builder, Env};

/// Writes the log to the terminal: everything from Diana's own crates down to debug messages,
/// but only warnings and errors from the libraries;
/// the RUST_LOG variable can choose other levels
pub struct EnvLogger;

impl EnvLogger {
    const DEFAULT_FILTER: &'static str = "warn,diana=debug";

    pub fn install() {
        Builder::from_env(Env::default().default_filter_or(EnvLogger::DEFAULT_FILTER)).init();
    }
}
