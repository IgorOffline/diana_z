#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Rastral {
    pub staff_height_mm: f32,
    pub line_count: usize,
    pub line_thickness_mm: f32,
}

pub trait RastralReader {
    fn read(&self, document: &str) -> Result<Rastral, String>;
}
