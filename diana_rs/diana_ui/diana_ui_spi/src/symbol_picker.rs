use std::collections::HashMap;
use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;

pub struct SymbolPicker {
    pub svgs: HashMap<Symbol, String>,
    pub first: Symbol,
    pub top_choices: &'static [Symbol],
    pub bottom_choices: &'static [Symbol],
    pub random: Rc<dyn RandomSource>,
}
