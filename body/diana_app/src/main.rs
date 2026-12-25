//! Shows a note with a rectangle in each corner:
//! pressing a top one shows another note, pressing a bottom one a rest

use std::rc::Rc;

use diana_env_logger::EnvLogger;
use diana_fastrand::FastRandom;
use diana_gfx::{EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, Fonts, LELAND_OTF};
use diana_music::{Duration, Symbol};
use diana_skrifa::SkrifaFont;
use diana_ui_spi::{Screen, SymbolPicker, Ui};
use diana_zgui::ZguiUi;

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
    let svgs = engraver
        .symbol_svgs(&[Symbol::NOTES, Symbol::RESTS].concat())
        .ok_or("Leland is missing a note or rest")?;
    ZguiUi.show(Screen::SymbolPicker(SymbolPicker {
        svgs,
        first: Symbol::Note(Duration::Quarter),
        top_choices: &Symbol::NOTES,
        bottom_choices: &Symbol::RESTS,
        random: Rc::new(FastRandom),
    }))
}
