/// Music drawn as SVG, such as one page of it, and the size to show it at
#[derive(Clone)]
pub struct Sheet {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
}
