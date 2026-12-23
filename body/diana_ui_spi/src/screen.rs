use diana_program_spi::Program;

use crate::{Sheet, SymbolPicker};

pub enum Screen {
    Sheet(Sheet),
    SymbolPicker(SymbolPicker),
    Program(Program),
}
