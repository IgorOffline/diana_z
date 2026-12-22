//! Shows luna_latene/modules/practice.luna, a score of two staves, and plays it with two musicians

mod bass_parts;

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

use crate::bass_parts::{BassParts, bass_parts};

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::new(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let BassParts { events, key, time } = bass_parts(&practice())?;
    let [melody, octaves]: [Vec<Event>; 2] = events
        .try_into()
        .map_err(|_| "practice.luna must have exactly two staves")?;
    let staff = engraver
        .bass_score(&rastral, &[&melody, &octaves], key, time)
        .ok_or("Rastral II and Leland cannot draw the two parts")?;
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(two_musicians(melody, octaves, time), &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: staff.svg,
        width_px: staff.width_px,
        height_px: staff.height_px,
    }))
}

/// One musician per staff: they play its events, dots and ties included
fn two_musicians(melody: Vec<Event>, octaves: Vec<Event>, time: Time) -> Vec<Musician> {
    let connect = || MidiPlayer::new(MidirOut::connect("diana"));
    vec![
        Musician::new("Musician 1 (melody)", melody, time, connect()),
        Musician::new("Musician 2 (octaves)", octaves, time, connect()),
    ]
}
