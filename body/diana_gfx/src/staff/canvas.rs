//! The SVG being drawn: glyphs, lines, ties and beams, and the box they fill

use crate::Engraver;

pub(super) const TIE_MAX_HEIGHT: f32 = 0.8;
pub(super) const TIE_THICKNESS: f32 = 0.12;

pub(super) struct Canvas {
    pub(super) paths: Vec<String>,
    pub(super) min_x: f32,
    pub(super) min_y: f32,
    pub(super) max_x: f32,
    pub(super) max_y: f32,
}

impl Canvas {
    pub(super) fn new() -> Self {
        Self {
            paths: Vec::new(),
            min_x: f32::INFINITY,
            min_y: f32::INFINITY,
            max_x: f32::NEG_INFINITY,
            max_y: f32::NEG_INFINITY,
        }
    }

    pub(super) fn include(&mut self, x: f32, y: f32) {
        self.min_x = self.min_x.min(x);
        self.min_y = self.min_y.min(y);
        self.max_x = self.max_x.max(x);
        self.max_y = self.max_y.max(y);
    }

    pub(super) fn glyph(
        &mut self,
        engraver: &Engraver,
        character: char,
        x: f32,
        y: f32,
    ) -> Option<f32> {
        let (path, bounds) = engraver.outline(character)?;
        self.paths.push(format!(
            r#"<path transform="translate({x} {y})" d="{path}"/>"#
        ));
        self.include(x + bounds.x_min, y + bounds.y_min);
        self.include(x + bounds.x_max, y + bounds.y_max);
        Some(bounds.x_max)
    }

    pub(super) fn rect(&mut self, x: f32, y: f32, width: f32, height: f32) {
        self.paths.push(format!(
            r#"<rect x="{x}" y="{y}" width="{width}" height="{height}"/>"#
        ));
        self.include(x, y);
        self.include(x + width, y + height);
    }

    pub(super) fn line(&mut self, from_x: f32, to_x: f32, y: f32, thickness: f32) {
        self.rect(from_x, y - thickness / 2.0, to_x - from_x, thickness);
    }

    /// A tie: an arch from (from_x, y) to (to_x, y), thickest in the middle,
    /// bulging up when `above`, down otherwise
    pub(super) fn tie(&mut self, from_x: f32, to_x: f32, y: f32, space: f32, above: bool) {
        let up = if above { 1.0 } else { -1.0 };
        let height = up * (0.3 * space + 0.05 * (to_x - from_x)).min(TIE_MAX_HEIGHT * space);
        let middle = (from_x + to_x) / 2.0;
        let outer = y + 2.0 * height;
        let inner = outer - up * 2.0 * TIE_THICKNESS * space;
        self.paths.push(format!(
            r#"<path d="M {from_x} {y} Q {middle} {outer} {to_x} {y} Q {middle} {inner} {from_x} {y} Z"/>"#
        ));
        self.include(from_x, y);
        self.include(to_x, y + height);
    }

    /// A beam: a band from (from_x, from_y) to (to_x, to_y), `thickness` thick below that edge,
    /// or above it when `thickness` is negative
    pub(super) fn beam(&mut self, from: (f32, f32), to: (f32, f32), thickness: f32) {
        let ((from_x, from_y), (to_x, to_y)) = (from, to);
        let (inner_from, inner_to) = (from_y - thickness, to_y - thickness);
        self.paths.push(format!(
            r#"<path d="M {from_x} {from_y} L {to_x} {to_y} L {to_x} {inner_to} L {from_x} {inner_from} Z"/>"#
        ));
        for (x, y) in [
            (from_x, from_y),
            (to_x, to_y),
            (from_x, inner_from),
            (to_x, inner_to),
        ] {
            self.include(x, y);
        }
    }

    pub(super) fn finish(self) -> (String, f32, f32) {
        let (width, height) = (self.max_x - self.min_x, self.max_y - self.min_y);
        // Flip: fonts measure y upwards and SVG measures it downwards
        let svg = format!(
            r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{} {} {width} {height}"><g transform="scale(1 -1)" fill="currentColor">{}</g></svg>"#,
            self.min_x,
            -self.max_y,
            self.paths.concat(),
        );
        (svg, width, height)
    }
}
