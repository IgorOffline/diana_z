//! Shows and plays luna/module/practice.luna, a score of two staves

use diana_app::show_and_play;
use diana_env_logger::EnvLogger;
use luna_generated::practice::practice;

fn main() -> Result<(), String> {
    EnvLogger::install();
    show_and_play(&practice(), &["melody", "octaves"])
}
