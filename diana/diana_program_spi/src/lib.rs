//! All that a Diana program asks of the app that shows it: to draw, to read the keyboard and to
//! close its window

mod color;
mod key;
mod keyboard;
mod painter;
mod program;

pub use color::Color;
pub use key::Key;
pub use keyboard::Keyboard;
pub use painter::Painter;
pub use program::Program;
