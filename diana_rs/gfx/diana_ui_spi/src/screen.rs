use crate::{Sheet, SymbolPicker};

pub enum Screen {
    Sheet(Sheet),
    SymbolPicker(SymbolPicker),
}
