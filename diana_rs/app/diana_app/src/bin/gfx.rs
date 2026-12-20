//! Runs one gfx program from diana_lang/diana/modules: cargo run --bin gfx -- gfx_circles

use diana_generated::{
    gfx_basic, gfx_circles, gfx_corners, gfx_key_down, gfx_outlines, gfx_triangles_lines,
};
use diana_ui_spi::{Program, Screen, Ui};
use diana_zgui::ZguiUi;

/// A module's gfx_main, which builds its program
type GfxMain = fn() -> Program;

/// Every module with a gfx_main, by name
const PROGRAMS: &[(&str, GfxMain)] = &[
    ("gfx_basic", gfx_basic::gfx_main),
    ("gfx_circles", gfx_circles::gfx_main),
    ("gfx_corners", gfx_corners::gfx_main),
    ("gfx_key_down", gfx_key_down::gfx_main),
    ("gfx_outlines", gfx_outlines::gfx_main),
    ("gfx_triangles_lines", gfx_triangles_lines::gfx_main),
];

fn main() -> Result<(), String> {
    let names = || {
        PROGRAMS
            .iter()
            .map(|(name, _)| *name)
            .collect::<Vec<_>>()
            .join(", ")
    };
    let name = std::env::args()
        .nth(1)
        .ok_or_else(|| format!("which program? one of {}", names()))?;
    let (_, program) = PROGRAMS
        .iter()
        .find(|(known, _)| *known == name)
        .ok_or_else(|| format!("no program '{name}', expected one of {}", names()))?;
    ZguiUi.show(Screen::Program(program()))
}
