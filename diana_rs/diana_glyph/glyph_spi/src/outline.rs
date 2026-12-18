use crate::Bounds;

#[derive(Clone, PartialEq, Debug)]
pub struct Outline {
    pub svg_path: String,
    pub bounds: Bounds,
}
