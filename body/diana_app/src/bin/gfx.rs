//! Shows diana/module/gfx.diana, a slideshow of everything Diana can draw

use diana_app::ui;
use diana_generated::gfx::gfx_main;
use diana_ui_spi::{Screen, Ui};

fn main() -> Result<(), String> {
    ui().show(Screen::Program(gfx_main()))
}
