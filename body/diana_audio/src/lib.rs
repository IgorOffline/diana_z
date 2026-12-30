//! How music sounds: a musician for each voice plays its notes over MIDI, and the pages turn with
//! them

mod articulation;
mod channel;
mod ensemble;
mod loudness;
mod midi_player;
mod musician;
mod ornament;
mod page_time;
mod pedal;
mod slide;
mod staff_change;
mod timeline;

pub use channel::{Channels, channels};
pub use ensemble::Ensemble;
pub use midi_player::MidiPlayer;
pub use musician::Musician;
pub use page_time::{PageTime, page_times};
pub use staff_change::StaffChanges;
