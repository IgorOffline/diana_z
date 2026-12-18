use crate::Screen;

pub trait Ui {
    fn show(&self, screen: Screen) -> Result<(), String>;
}
