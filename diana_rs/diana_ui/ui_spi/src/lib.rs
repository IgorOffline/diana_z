use std::collections::HashMap;
use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;

pub struct Sheet {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
}

pub struct SymbolPicker {
    pub svgs: HashMap<Symbol, String>,
    pub first: Symbol,
    pub top_choices: &'static [Symbol],
    pub bottom_choices: &'static [Symbol],
    pub random: Rc<dyn RandomSource>,
}

pub enum Screen {
    Sheet(Sheet),
    SymbolPicker(SymbolPicker),
}

pub trait Ui {
    fn show(&self, screen: Screen) -> Result<(), String>;
}
