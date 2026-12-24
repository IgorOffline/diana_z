use std::collections::HashMap;
use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;

/// One note or rest at a time, with a rectangle in each corner:
/// the top ones show one of `top_choices`, and the bottom ones one of `bottom_choices`
pub struct SymbolPicker {
    pub svgs: HashMap<Symbol, String>,
    pub first: Symbol,
    pub top_choices: &'static [Symbol],
    pub bottom_choices: &'static [Symbol],
    pub random: Rc<dyn RandomSource>,
}

/// One of the choices at random, but not the current one unless there is no other
pub fn other_symbol(random: &dyn RandomSource, choices: &[Symbol], current: Symbol) -> Symbol {
    let mut others: Vec<Symbol> = Vec::new();
    for &symbol in choices {
        if symbol != current {
            others.push(symbol);
        }
    }
    if others.is_empty() {
        return current;
    }
    others[random.below(others.len())]
}
