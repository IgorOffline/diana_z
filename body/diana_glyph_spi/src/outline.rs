use crate::Bounds;

#[derive(Clone, PartialEq, Debug)]
pub struct Outline {
    /// The d of an SVG path, in font units with y going up
    pub svg_path: String,
    pub bounds: Bounds,
}
