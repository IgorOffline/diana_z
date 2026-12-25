//! Shows luna/module/practice.luna, a score of two staves, and plays it with two musicians

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_midir::MidirOut;
use diana_music::{Meter, Score};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::practice::practice;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let score = practice();
    if score.staves.len() != 2 {
        return Err("practice.luna must have exactly two staves".to_string());
    }
    let drawing = engraver
        .score(&rastral, &score)
        .ok_or("Rastral II and Leland cannot draw practice.luna")?;
    let played = score.unfolded();
    let meter = played
        .meter()
        .ok_or("the staves of practice.luna must have the same bars")?;
    // One musician per staff: they play its events, dots and ties included
    let musicians = vec![
        musician("Musician 1 (melody)", &played, &meter, 0),
        musician("Musician 2 (octaves)", &played, &meter, 1),
    ];
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(musicians, &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: drawing.svg,
        width_px: drawing.width_px,
        height_px: drawing.height_px,
    }))
}

/// A musician for one staff of the score as it is played, with a MIDI connection of their own
fn musician(name: &str, score: &Score, meter: &Meter, index: usize) -> Musician {
    let staff = &score.staves[index];
    let player = MidiPlayer::new(MidirOut::connect("diana"));
    Musician::new(
        name,
        staff.events.clone(),
        meter.clone(),
        score.tempo_changes(),
        player,
    )
}
