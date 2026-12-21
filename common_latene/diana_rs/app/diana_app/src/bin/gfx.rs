//! Shows diana_latene/modules/gfx.diana, a slideshow of everything Diana can draw

use diana_generated::gfx::gfx_main;
use diana_ui_spi::{Screen, Ui};
use diana_zgui::ZguiUi;

fn main() -> Result<(), String> {
    ZguiUi.show(Screen::Program(gfx_main()))
}
