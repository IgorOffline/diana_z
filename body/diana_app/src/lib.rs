//! What the programs that show and play music have in common

use std::time::Instant;

use diana_audio::{Ensemble, MidiPlayer, Musician, page_times};
use diana_gfx::{
    EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, FontGroup, LELAND_OTF,
    RASTRAL_II_XML,
};
use diana_midir::MidirOut;
use diana_music::{Score, pedal_changes, voices};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, SheetMusic, TimedTurn, Ui, WINDOW_HEIGHT_PX, WINDOW_WIDTH_PX};
use diana_zgui::ZguiUi;

/// Shows the score in a window and plays it with a musician for each voice on each staff that it
/// goes to; returns when the window is closed, which also stops the music
///
/// `parts` has a name for each staff, from the top down, which the log calls its musicians by
pub fn show_and_play(score: &Score, parts: &[&str]) -> Result<(), String> {
    if score.staves.len() != parts.len() {
        return Err(format!(
            "the score has {} staves, and there are names for {}",
            score.staves.len(),
            parts.len()
        ));
    }
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let drawings = engraver()?
        .window_pages(&rastral, score, WINDOW_WIDTH_PX, WINDOW_HEIGHT_PX)
        .ok_or("Rastral II and Leland cannot draw this score")?;
    let mut pages: Vec<Sheet> = Vec::new();
    let mut page_starts: Vec<u32> = Vec::new();
    for drawing in drawings {
        page_starts.push(drawing.start);
        pages.push(Sheet {
            svg: drawing.svg,
            width_px: drawing.width_px,
            height_px: drawing.height_px,
        });
    }
    let musicians = musicians(score, parts)?;

    // The musicians start now, and the pages turn with them
    let started = Instant::now();
    let mut turns: Vec<TimedTurn> = Vec::new();
    for time in page_times(score, &page_starts) {
        turns.push(TimedTurn {
            at: started + time.after,
            page: time.page,
        });
    }
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(musicians, &ThreadScheduler);
    ZguiUi.show(Screen::SheetMusic(SheetMusic { pages, turns }))
}

/// Draws with the fonts and symbols that Diana brings along
pub fn engraver() -> Result<Engraver, String> {
    Ok(Engraver::new(FontGroup {
        music: SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?,
        text: SkrifaFont::load(EDWIN_ROMAN_OTF).ok_or("Edwin-Roman.otf is not a valid font")?,
        bold_text: SkrifaFont::load(EDWIN_BOLD_OTF).ok_or("Edwin-Bold.otf is not a valid font")?,
        italic_text: SkrifaFont::load(EDWIN_ITALIC_OTF)
            .ok_or("Edwin-Italic.otf is not a valid font")?,
    }))
}

/// They play the events of their voice, dots and ties included, each with a MIDI connection of
/// their own
fn musicians(score: &Score, parts: &[&str]) -> Result<Vec<Musician>, String> {
    let played = score.unfolded();
    let meter = played
        .meter()
        .ok_or("the staves of the score must have the same bars")?;
    let mut musicians: Vec<Musician> = Vec::new();
    for (index, part) in parts.iter().enumerate() {
        for voice in voices(&played.staves[index].events, index) {
            let name = format!("Musician {} ({part})", musicians.len() + 1);
            musicians.push(Musician::new(
                &name,
                voice.events,
                meter.clone(),
                played.tempo_changes(),
                pedal_changes(&played.staves[voice.staff].events),
                played.staves[voice.staff].key_changes(),
                MidiPlayer::new(MidirOut::connect("diana")),
            ));
        }
    }
    Ok(musicians)
}
