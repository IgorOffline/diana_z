#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Bounds {
    pub x_min: f32,
    pub y_min: f32,
    pub x_max: f32,
    pub y_max: f32,
}

#[derive(Clone, PartialEq, Debug)]
pub struct Outline {
    pub svg_path: String,
    pub bounds: Bounds,
}

pub trait GlyphSource {
    fn outline(&self, character: char) -> Option<Outline>;

    fn units_per_em(&self) -> f32;
}
