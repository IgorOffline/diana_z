/// The smallest box around a glyph, in font units with y going up
#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Bounds {
    pub x_min: f32,
    pub y_min: f32,
    pub x_max: f32,
    pub y_max: f32,
}
