use diana_ui_spi::{Screen, Ui};
use zgui::prelude::*;

use crate::program_view::program_view;
use crate::views::{picker_view, sheet_view};
use crate::window::{HEIGHT, STYLE, WIDTH};

pub struct ZguiUi;

impl Ui for ZguiUi {
    fn show(&self, screen: Screen) -> Result<(), String> {
        let title = match &screen {
            Screen::Program(program) => program.title,
            Screen::Sheet(_) | Screen::SymbolPicker(_) => "hello_zgui_svg_note",
        };
        let window = app()
            .with_title(title)
            .with_size(WIDTH, HEIGHT)
            .with_resizable(false)
            // winit ignores `with_resizable(false)` on Xfce, so pin the size there too
            .with_min_size(WIDTH, HEIGHT)
            .with_max_size(WIDTH, HEIGHT)
            .with_stylesheet(STYLE);

        let shown = match screen {
            Screen::Sheet(sheet) => window.run(move || sheet_view(&sheet)),
            Screen::SymbolPicker(picker) => window.run(move || picker_view(&picker)),
            Screen::Program(program) => {
                // run takes a closure it may call again, but a program runs once
                let program = std::cell::Cell::new(Some(program));
                window.run(move || {
                    program
                        .take()
                        .map(|program| program_view(program).into_view())
                })
            }
        };
        shown.map_err(|error| error.to_string())
    }
}
