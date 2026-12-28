use std::cell::Cell;

use diana_ui_spi::{Screen, Ui, WindowSize};
use zgui::prelude::*;

use crate::corner::CornerSize;
use crate::program_view::program_view;
use crate::sheet_view::sheet_view;
use crate::view::picker_view;
use crate::window::STYLE;

/// Opens windows with zgui, all of them of the same size
pub struct ZguiUi {
    pub window: WindowSize,
    pub corner: CornerSize,
    /// How much larger than their own numbers the drawings of a Diana program are, and the note
    /// among the four rectangles
    pub scale: f32,
}

impl Ui for ZguiUi {
    fn show(&self, screen: Screen) -> Result<(), String> {
        let title = match &screen {
            Screen::Program(program) => program.title,
            Screen::SheetMusic(_) | Screen::SymbolPicker(_) => "hello_zgui_svg_note",
        };
        let window = app()
            .with_title(title)
            .with_size(self.window.width_px, self.window.height_px)
            .with_resizable(false)
            // winit ignores `with_resizable(false)` on Xfce, so pin the size there too
            .with_min_size(self.window.width_px, self.window.height_px)
            .with_max_size(self.window.width_px, self.window.height_px)
            .with_stylesheet(STYLE);

        let size = self.window;
        let corner = self.corner;
        let scale = self.scale;
        let shown = match screen {
            Screen::SheetMusic(music) => {
                if music.pages.is_empty() {
                    return Err("there is no page to show".to_string());
                }
                window.run(move || sheet_view(music.clone(), size))
            }
            Screen::SymbolPicker(picker) => {
                window.run(move || picker_view(&picker, size, corner, scale))
            }
            Screen::Program(program) => {
                // run takes a closure it may call again, but a program runs once
                let program = Cell::new(Some(program));
                window.run(move || program.take().map(|shown| program_view(shown, size, scale)))
            }
        };
        match shown {
            Ok(()) => Ok(()),
            Err(error) => Err(error.to_string()),
        }
    }
}
