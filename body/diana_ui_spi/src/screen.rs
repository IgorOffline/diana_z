use diana_program_spi::Program;

use crate::{SheetMusic, SymbolPicker};

/// What a window shows
pub enum Screen {
    /// One page at a time: keys turn them, and so does the music
    SheetMusic(SheetMusic),
    SymbolPicker(SymbolPicker),
    Program(Program),
}
