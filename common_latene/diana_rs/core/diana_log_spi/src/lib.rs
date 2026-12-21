mod level;
mod macros;
mod sink;

pub use level::Level;
#[doc(hidden)]
pub use sink::__log;
pub use sink::{LogSink, install};
