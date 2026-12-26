//! Shows a note with a rectangle in each corner:
//! pressing a top one shows another note, pressing a bottom one a rest

use std::rc::Rc;

use diana_app::engraver;
use diana_env_logger::EnvLogger;
use diana_fastrand::FastRandom;
use diana_music::{Duration, Symbol};
use diana_ui_spi::{Screen, SymbolPicker, Ui};
use diana_zgui::ZguiUi;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let svgs = engraver()?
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
