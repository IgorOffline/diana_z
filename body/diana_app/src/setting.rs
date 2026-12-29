//! The sizes in regina.dini, as the body takes them: this is the one place that works in the scale

use diana_generated::regina::{
    DEMO_CORNER_HEIGHT_PX, DEMO_CORNER_MARGIN_PX, DEMO_CORNER_WIDTH_PX, STAFF_HEIGHT_MM,
    STAFF_LINE_COUNT, STAFF_LINE_THICKNESS_MM, WINDOW_END_MARGIN_MM, WINDOW_HEIGHT_PX,
    WINDOW_PX_PER_INCH, WINDOW_SCALE, WINDOW_SIDE_MARGIN_MM, WINDOW_WIDTH_PX,
};
use diana_gfx::Paper;
use diana_rastral_spi::Rastral;
use diana_ui_spi::WindowSize;
use diana_zgui::{CornerSize, ZguiUi};

const MM_PER_INCH: f32 = 25.4;

/// Opens the windows, all of them of the size in regina.dini
pub fn ui() -> ZguiUi {
    ZguiUi {
        window: window_size(),
        corner: CornerSize {
            width_px: DEMO_CORNER_WIDTH_PX * WINDOW_SCALE,
            height_px: DEMO_CORNER_HEIGHT_PX * WINDOW_SCALE,
            margin_px: DEMO_CORNER_MARGIN_PX * WINDOW_SCALE,
        },
        scale: WINDOW_SCALE,
    }
}

/// The size of each window, in pixels on screen
pub fn window_size() -> WindowSize {
    WindowSize {
        width_px: WINDOW_WIDTH_PX * WINDOW_SCALE,
        height_px: WINDOW_HEIGHT_PX * WINDOW_SCALE,
    }
}

/// How many pixels an inch of music is
pub fn px_per_inch() -> f32 {
    WINDOW_PX_PER_INCH * WINDOW_SCALE
}

/// The window as paper: the scale leaves it the same, so the music has the same line breaks at
/// any scale
pub fn window_paper() -> Paper {
    Paper {
        width_mm: WINDOW_WIDTH_PX / WINDOW_PX_PER_INCH * MM_PER_INCH,
        height_mm: WINDOW_HEIGHT_PX / WINDOW_PX_PER_INCH * MM_PER_INCH,
        side_margin_mm: WINDOW_SIDE_MARGIN_MM,
        end_margin_mm: WINDOW_END_MARGIN_MM,
    }
}

/// The staff size of all music
pub fn rastral() -> Rastral {
    Rastral {
        staff_height_mm: STAFF_HEIGHT_MM,
        line_count: STAFF_LINE_COUNT,
        line_thickness_mm: STAFF_LINE_THICKNESS_MM,
    }
}
