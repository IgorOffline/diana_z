//! What the programs that show and play music have in common

mod engraver;
mod setting;
mod show_and_play;

pub use engraver::engraver;
pub use setting::{px_per_inch, rastral, ui, window_paper, window_size};
pub use show_and_play::show_and_play;
