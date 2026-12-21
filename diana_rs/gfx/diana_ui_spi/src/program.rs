use crate::{Keyboard, Painter};

/// A Diana gfx_main: a window that draws, listens to the keyboard and closes itself
///
/// It shows one slide after another and stays on the last, while `key_down` runs once a frame;
/// when the last slide has been there for `close_after_ms`, `on_close` runs and the window closes
pub struct Program {
    pub title: &'static str,
    /// Each draws one whole picture; a program without any shows an empty window
    pub slides: &'static [fn(&mut dyn Painter)],
    /// How long every slide but the last is shown
    pub next_slide_after_ms: u32,
    pub close_after_ms: u32,
    pub key_down: Option<fn(&dyn Keyboard)>,
    pub on_close: Box<dyn FnOnce()>,
}
