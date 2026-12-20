use crate::{Keyboard, Painter};

/// A Diana gfx_main: a window that draws, listens to the keyboard and closes itself
///
/// While it is open, `render` keeps the window's picture and `key_down` runs once a frame;
/// when `close_after_ms` have passed, `on_close` runs and the window closes
pub struct Program {
    pub title: &'static str,
    pub close_after_ms: u32,
    pub render: Option<fn(&mut dyn Painter)>,
    pub key_down: Option<fn(&dyn Keyboard)>,
    pub on_close: Box<dyn FnOnce()>,
}
