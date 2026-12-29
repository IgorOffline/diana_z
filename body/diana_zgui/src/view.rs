use std::rc::Rc;

use diana_ui_spi::{SymbolPicker, WindowSize};
use zgui::prelude::*;

use crate::corner::{CornerSize, CornersProps};
use crate::window::pixels;

/// How large the note is, before the scale
const NOTE_PX: f32 = 400.0;

/// One note or rest at a time, with a rectangle in each corner that shows another one
pub(crate) fn picker_view(
    picker: &SymbolPicker,
    window: WindowSize,
    corner: CornerSize,
    scale: f32,
) -> AnyView {
    let shown = RwSignal::new(picker.first);
    let svgs = picker.svgs.clone();
    let top = picker.top_choices;
    let bottom = picker.bottom_choices;
    let random = Rc::clone(&picker.random);

    AnyView::new(view! {
        vector(
            class = "note",
            prop:svg = move || PropValue::from(svgs[&shown.get()].as_str()),
            style:width = {pixels(NOTE_PX * scale)},
            style:height = {pixels(NOTE_PX * scale)}
        )
        Corners(shown = shown, top_choices = top, bottom_choices = bottom, random = random, window = window, size = corner)
    })
}
