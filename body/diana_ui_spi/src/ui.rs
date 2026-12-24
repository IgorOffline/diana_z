use crate::Screen;

/// Opens a window
pub trait Ui {
    /// Returns once the window is closed
    fn show(&self, screen: Screen) -> Result<(), String>;
}
