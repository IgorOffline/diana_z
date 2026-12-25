//! Shows luna/module/practice.luna, a score of two staves, and plays it with a musician for each
//! voice on each staff that it goes to

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{
    EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, Fonts, LELAND_OTF, RASTRAL_II_XML,
};
use diana_midir::MidirOut;
use diana_music::{Event, Meter, PedalChange, Score, pedal_changes, voices};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::practice::practice;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let music = SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?;
    let text = SkrifaFont::load(EDWIN_ROMAN_OTF).ok_or("Edwin-Roman.otf is not a valid font")?;
    let bold_text = SkrifaFont::load(EDWIN_BOLD_OTF).ok_or("Edwin-Bold.otf is not a valid font")?;
    let italic_text =
        SkrifaFont::load(EDWIN_ITALIC_OTF).ok_or("Edwin-Italic.otf is not a valid font")?;
    let engraver = Engraver::new(Fonts {
        music,
        text,
        bold_text,
        italic_text,
    });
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
    // They play the events of their voice, dots and ties included
    let mut musicians: Vec<Musician> = Vec::new();
    for (index, part) in ["melody", "octaves"].into_iter().enumerate() {
        for voice in voices(&played.staves[index].events, index) {
            let name = format!("Musician {} ({part})", musicians.len() + 1);
            let pedals = pedal_changes(&played.staves[voice.staff].events);
            musicians.push(musician(&name, voice.events, pedals, &played, &meter));
        }
    }
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(musicians, &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: drawing.svg,
        width_px: drawing.width_px,
        height_px: drawing.height_px,
    }))
}

/// A musician for these events of the score as it is played, with a MIDI connection of their own
fn musician(
    name: &str,
    events: Vec<Event>,
    pedals: Vec<PedalChange>,
    score: &Score,
    meter: &Meter,
) -> Musician {
    let player = MidiPlayer::new(MidirOut::connect("diana"));
    Musician::new(
        name,
        events,
        meter.clone(),
        score.tempo_changes(),
        pedals,
        player,
    )
}
