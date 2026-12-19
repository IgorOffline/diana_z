use diana_ui_spi::{Screen, Ui};
use zgui::prelude::*;

use crate::views::{picker_view, sheet_view};
use crate::window::{HEIGHT, STYLE, WIDTH};

pub struct ZguiUi;

impl Ui for ZguiUi {
    fn show(&self, screen: Screen) -> Result<(), String> {
        let window = app()
            .with_title("hello_zgui_svg_note")
            .with_size(WIDTH, HEIGHT)
            .with_resizable(false)
            // winit ignores `with_resizable(false)` on Xfce, so pin the size there too.
            .with_min_size(WIDTH, HEIGHT)
            .with_max_size(WIDTH, HEIGHT)
            .with_stylesheet(STYLE);

        let shown = match screen {
            Screen::Sheet(sheet) => window.run(move || sheet_view(&sheet)),
            Screen::SymbolPicker(picker) => window.run(move || picker_view(&picker)),
        };
        shown.map_err(|error| error.to_string())
    }
}
