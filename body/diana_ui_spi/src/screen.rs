use diana_program_spi::Program;

use crate::{Sheet, SymbolPicker};

/// What a window shows
pub enum Screen {
    Sheet(Sheet),
    SymbolPicker(SymbolPicker),
    Program(Program),
}
