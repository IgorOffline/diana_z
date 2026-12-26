//! Shows and plays luna/module/minuet.luna: its repeats turn the pages back and forth

use diana_app::show_and_play;
use diana_env_logger::EnvLogger;
use luna_generated::minuet::minuet;

fn main() -> Result<(), String> {
    EnvLogger::install();
    show_and_play(&minuet(), &["right hand", "left hand"])
}
