use zgui::prelude::*;

/// `sheet-root` and `program-root` fill the window, whose size is in diana_ui_spi
pub(crate) const STYLE: &str = css!(
    ":root {
        background-color: #585b70;
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .note { width: 400px; height: 400px; color: #cdd6f4; }

    .sheet-root {
        width: 1152px;
        height: 648px;
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .staff { color: #cdd6f4; }

    .color-rect { position: absolute; }

    .program-root { width: 1152px; height: 648px; }

    .program { width: 1152px; height: 648px; }"
);

/// A length as the style attributes take it
pub(crate) fn pixels(value: f32) -> Option<String> {
    Some(format!("{value}px"))
}
