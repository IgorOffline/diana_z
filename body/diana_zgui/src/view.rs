use std::rc::Rc;

use diana_ui_spi::{Sheet, SymbolPicker};
use zgui::prelude::*;

use crate::corner::CornersProps;
use crate::window::pixels;

pub(crate) fn sheet_view(sheet: &Sheet) -> AnyView {
    let svg = sheet.svg.clone();
    AnyView::new(view! {
        vector(
            class = "staff",
            prop:svg = svg.as_str(),
            style:width = {pixels(sheet.width_px)},
            style:height = {pixels(sheet.height_px)}
        )
    })
}

pub(crate) fn picker_view(picker: &SymbolPicker) -> AnyView {
    let shown = RwSignal::new(picker.first);
    let svgs = picker.svgs.clone();
    let top = picker.top_choices;
    let bottom = picker.bottom_choices;
    let random = Rc::clone(&picker.random);

    AnyView::new(view! {
        vector(class = "note", prop:svg = move || PropValue::from(svgs[&shown.get()].as_str()))
        Corners(shown = shown, top_choices = top, bottom_choices = bottom, random = random)
    })
}
