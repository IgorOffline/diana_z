use zgui::prelude::*;

/// `sheet-root`, `program-root` and `program` fill the window, and `note` has its size from the
/// scale: their views give them those sizes
pub(crate) const STYLE: &str = css!(
    ":root {
        background-color: #585b70;
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .note { color: #cdd6f4; }

    .sheet-root {
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .staff { color: #cdd6f4; }

    .color-rect { position: absolute; }"
);

/// A length as the style attributes take it
pub(crate) fn pixels(value: f32) -> Option<String> {
    Some(format!("{value}px"))
}
