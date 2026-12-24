//! Shows luna/module/practice.luna, a score of two staves, and plays it with two musicians

mod bass_part;

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_midir::MidirOut;
use diana_music::{Event, Time};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::practice::practice;

use crate::bass_part::{BassParts, bass_parts};

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let parts: BassParts = bass_parts(&practice())?;
    if parts.events.len() != 2 {
        return Err("practice.luna must have exactly two staves".to_string());
    }
    let melody = &parts.events[0];
    let octaves = &parts.events[1];
    let staff = engraver
        .bass_score(&rastral, &[melody, octaves], parts.key, parts.time)
        .ok_or("Rastral II and Leland cannot draw the two parts")?;
    // One musician per staff: they play its events, dots and ties included
    let musicians = vec![
        musician("Musician 1 (melody)", melody, parts.time),
        musician("Musician 2 (octaves)", octaves, parts.time),
    ];
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(musicians, &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: staff.svg,
        width_px: staff.width_px,
        height_px: staff.height_px,
    }))
}

/// A musician with a MIDI connection of their own
fn musician(name: &'static str, events: &[Event], time: Time) -> Musician {
    let player = MidiPlayer::new(MidirOut::connect("diana"));
    Musician::new(name, events.to_vec(), time, player)
}
