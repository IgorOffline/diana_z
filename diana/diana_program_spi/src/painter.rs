use crate::Color;

/// What a Diana gfx_render draws with, in window pixels: x grows to the right, y grows down
///
/// The `_lines` shapes draw only an outline `thickness` wide, centered on the shape's edge
pub trait Painter {
    /// x and y are the top-left corner
    fn rectangle(&mut self, x: f32, y: f32, w: f32, h: f32, color: Color);

    fn rectangle_lines(&mut self, x: f32, y: f32, w: f32, h: f32, thickness: f32, color: Color);

    /// x and y are the center
    fn circle(&mut self, x: f32, y: f32, r: f32, color: Color);

    fn circle_lines(&mut self, x: f32, y: f32, r: f32, thickness: f32, color: Color);

    /// x and y are the center, rx and ry the half-widths before rotating;
    /// rotation is clockwise, in degrees
    fn ellipse(&mut self, x: f32, y: f32, rx: f32, ry: f32, rotation: f32, color: Color);

    #[allow(
        clippy::too_many_arguments,
        reason = "three corners and a color, as Diana passes them"
    )]
    fn triangle(&mut self, x1: f32, y1: f32, x2: f32, y2: f32, x3: f32, y3: f32, color: Color);

    fn line(&mut self, x1: f32, y1: f32, x2: f32, y2: f32, thickness: f32, color: Color);
}
