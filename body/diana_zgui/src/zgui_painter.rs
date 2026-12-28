use diana_program_spi::{Color, Painter};
use zgui::canvas::zgui_color::Color as ZguiColor;
use zgui::canvas::{Brush, CanvasScene, ShapeBuilder};
use zgui::elements::kurbo::{self, Affine, BezPath, Shape};

/// How far a curve may stray from the exact shape, in pixels:
/// small, as noteheads are only a few pixels wide
const TOLERANCE: f64 = 0.01;

/// Draws a Diana gfx_render onto a zgui canvas
pub(crate) struct ZguiPainter<'a> {
    pub(crate) scene: &'a mut CanvasScene,
    /// How much larger than its numbers everything is drawn
    pub(crate) scale: f32,
}

impl ZguiPainter<'_> {
    fn fill(&mut self, path: BezPath, color: Color) {
        let path = self.scaled(path);
        self.scene
            .push(ShapeBuilder::new(path).fill(brush(color)).build());
    }

    fn stroke(&mut self, path: BezPath, thickness: f32, color: Color) {
        let path = self.scaled(path);
        self.scene.push(
            ShapeBuilder::new(path)
                .stroke(brush(color), f64::from(thickness * self.scale))
                .build(),
        );
    }

    fn scaled(&self, mut path: BezPath) -> BezPath {
        path.apply_affine(Affine::scale(f64::from(self.scale)));
        path
    }
}

impl Painter for ZguiPainter<'_> {
    fn rectangle(&mut self, x: f32, y: f32, w: f32, h: f32, color: Color) {
        self.fill(rect(x, y, w, h), color);
    }

    fn rectangle_lines(&mut self, x: f32, y: f32, w: f32, h: f32, thickness: f32, color: Color) {
        self.stroke(rect(x, y, w, h), thickness, color);
    }

    fn circle(&mut self, x: f32, y: f32, r: f32, color: Color) {
        self.fill(circle(x, y, r), color);
    }

    fn circle_lines(&mut self, x: f32, y: f32, r: f32, thickness: f32, color: Color) {
        self.stroke(circle(x, y, r), thickness, color);
    }

    fn ellipse(&mut self, x: f32, y: f32, rx: f32, ry: f32, rotation: f32, color: Color) {
        let radii = kurbo::Vec2::new(f64::from(rx), f64::from(ry));
        // y grows down, so a positive angle turns clockwise on screen
        let ellipse = kurbo::Ellipse::new(point(x, y), radii, f64::from(rotation).to_radians());
        self.fill(ellipse.to_path(TOLERANCE), color);
    }

    fn triangle(&mut self, x1: f32, y1: f32, x2: f32, y2: f32, x3: f32, y3: f32, color: Color) {
        let mut path = BezPath::new();
        path.move_to(point(x1, y1));
        path.line_to(point(x2, y2));
        path.line_to(point(x3, y3));
        path.close_path();
        self.fill(path, color);
    }

    fn line(&mut self, x1: f32, y1: f32, x2: f32, y2: f32, thickness: f32, color: Color) {
        let line = kurbo::Line::new(point(x1, y1), point(x2, y2));
        self.stroke(line.to_path(TOLERANCE), thickness, color);
    }
}

fn brush(color: Color) -> Brush {
    Brush::Solid(ZguiColor::srgb_u8(
        color.red,
        color.green,
        color.blue,
        u8::MAX,
    ))
}

fn point(x: f32, y: f32) -> kurbo::Point {
    kurbo::Point::new(f64::from(x), f64::from(y))
}

fn circle(x: f32, y: f32, r: f32) -> BezPath {
    kurbo::Circle::new(point(x, y), f64::from(r)).to_path(TOLERANCE)
}

fn rect(x: f32, y: f32, w: f32, h: f32) -> BezPath {
    kurbo::Rect::new(
        f64::from(x),
        f64::from(y),
        f64::from(x + w),
        f64::from(y + h),
    )
    .to_path(TOLERANCE)
}
