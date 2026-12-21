use crate::{Program, Sheet, SymbolPicker};

pub enum Screen {
    Sheet(Sheet),
    SymbolPicker(SymbolPicker),
    Program(Program),
}
