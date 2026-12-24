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

pub fn other_symbol(random: &dyn RandomSource, choices: &[Symbol], current: Symbol) -> Symbol {
    let others: Vec<Symbol> = choices
        .iter()
        .copied()
        .filter(|&symbol| symbol != current)
        .collect();
    if others.is_empty() {
        return current;
    }
    others[random.below(others.len())]
}
