use zgui::prelude::*;

pub(crate) const WIDTH: f32 = 1152.0;
pub(crate) const HEIGHT: f32 = 648.0;

pub(crate) const STYLE: &str = css!(
    ":root {
        background-color: #585b70;
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .note { width: 400px; height: 400px; color: #cdd6f4; }

    .staff { color: #cdd6f4; }

    .color-rect { position: absolute; }

    .program-root { width: 1152px; height: 648px; }

    .program { width: 1152px; height: 648px; }"
);

/// A length as the style attributes take it
pub(crate) fn pixels(value: f32) -> Option<String> {
    Some(format!("{value}px"))
}
