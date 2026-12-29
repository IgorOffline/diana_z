//! How music sounds: a musician for each voice plays its notes over MIDI, and the pages turn with
//! them

mod articulation;
mod ensemble;
mod loudness;
mod midi_player;
mod musician;
mod ornament;
mod page_time;
mod pedal;
mod slide;
mod timeline;

pub use ensemble::Ensemble;
pub use midi_player::MidiPlayer;
pub use musician::Musician;
pub use page_time::{PageTime, page_times};
