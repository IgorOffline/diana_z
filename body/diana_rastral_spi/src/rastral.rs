/// A staff size, named after the pen that draws all five lines at once
#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Rastral {
    /// From the bottom line to the top one
    pub staff_height_mm: f32,
    pub line_count: usize,
    pub line_thickness_mm: f32,
}
