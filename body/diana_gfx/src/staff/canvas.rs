//! The SVG being drawn: glyphs, lines, ties and beams, and the box they fill

use diana_glyph_spi::Outline;

use crate::Engraver;

const TIE_MAX_HEIGHT: f32 = 0.8;
const TIE_THICKNESS: f32 = 0.12;
const SLUR_THICKNESS: f32 = 0.2;
/// The most that a steep slur grows
const MOST_STEEPNESS: f32 = 3.0;
/// How many parts a slur is measured in, for the box around it
const SLUR_STEPS: u32 = 16;

/// A curve from (from_x, from_y) to (to_x, to_y); in the middle it is `height` away from the
/// straight line between them: over it, or under it when negative
pub(super) struct Curve {
    pub(super) from_x: f32,
    pub(super) from_y: f32,
    pub(super) to_x: f32,
    pub(super) to_y: f32,
    pub(super) height: f32,
}

impl Curve {
    /// How high it is at `x`, or at the nearer end when it does not reach that far
    pub(super) fn y(&self, x: f32) -> f32 {
        let run = (self.to_x - self.from_x).max(f32::EPSILON);
        let t = ((x - self.from_x) / run).clamp(0.0, 1.0);
        self.from_y + t * (self.to_y - self.from_y) + 4.0 * t * (1.0 - t) * self.height
    }

    /// How many times higher and thicker than others it has to be to look like them: 1 unless it
    /// rises or falls more than it goes to the right, as from one staff to another
    pub(super) fn steepness(&self) -> f32 {
        let run = (self.to_x - self.from_x).max(f32::EPSILON);
        ((self.to_y - self.from_y).abs() / run).clamp(1.0, MOST_STEEPNESS)
    }
}

/// Where a hairpin is, and how far its lines are apart at both ends
pub(super) struct Wedge {
    pub(super) from_x: f32,
    pub(super) to_x: f32,
    pub(super) from_open: f32,
    pub(super) to_open: f32,
}

/// The paths drawn so far, in font units with y going up,
/// and the box around all of them
pub(super) struct Canvas {
    paths: Vec<String>,
    is_hiding: bool,
    min_x: f32,
    min_y: f32,
    max_x: f32,
    max_y: f32,
}

/// The corners of the right half of a hollow x from its middle, from the top to the bottom, each as
/// a part of its width
const HALF_CROSS: [(f32, f32); 6] = [
    (0.0, 0.15),
    (0.27, 0.37),
    (0.47, 0.22),
    (0.2, 0.0),
    (0.47, -0.22),
    (0.27, -0.37),
];
const CROSS_EDGE: f32 = 0.06;

impl Canvas {
    pub(super) fn new() -> Canvas {
        Canvas {
            paths: Vec::new(),
            is_hiding: false,
            min_x: f32::INFINITY,
            min_y: f32::INFINITY,
            max_x: f32::NEG_INFINITY,
            max_y: f32::NEG_INFINITY,
        }
    }

    /// What is drawn while `is_hiding` takes its room, but cannot be seen
    pub(super) fn hide(&mut self, is_hiding: bool) {
        self.is_hiding = is_hiding;
    }

    fn draw(&mut self, path: String) {
        if !self.is_hiding {
            self.paths.push(path);
        }
    }

    fn include(&mut self, x: f32, y: f32) {
        self.min_x = self.min_x.min(x);
        self.min_y = self.min_y.min(y);
        self.max_x = self.max_x.max(x);
        self.max_y = self.max_y.max(y);
    }

    /// Returns how far the glyph reaches to the right of x, or None when the font has no such glyph
    pub(super) fn glyph(
        &mut self,
        engraver: &Engraver,
        character: char,
        x: f32,
        y: f32,
    ) -> Option<f32> {
        let outline = engraver.outline(character)?;
        let path = outline.svg_path;
        let bounds = outline.bounds;
        self.draw(format!(
            r#"<path transform="translate({x} {y})" d="{path}"/>"#
        ));
        self.include(x + bounds.x_min, y + bounds.y_min);
        self.include(x + bounds.x_max, y + bounds.y_max);
        Some(bounds.x_max)
    }

    /// The same for a glyph drawn at `scale`: 0.5 is half as large
    pub(super) fn scaled_glyph(
        &mut self,
        engraver: &Engraver,
        character: char,
        x: f32,
        y: f32,
        scale: f32,
    ) -> Option<f32> {
        let outline = engraver.outline(character)?;
        self.outline(&outline, x, y, scale);
        Some(scale * outline.bounds.x_max)
    }

    /// A glyph of any font, drawn at `scale`
    pub(super) fn outline(&mut self, outline: &Outline, x: f32, y: f32, scale: f32) {
        let path = &outline.svg_path;
        let bounds = outline.bounds;
        self.draw(format!(
            r#"<path transform="translate({x} {y}) scale({scale})" d="{path}"/>"#
        ));
        self.include(x + scale * bounds.x_min, y + scale * bounds.y_min);
        self.include(x + scale * bounds.x_max, y + scale * bounds.y_max);
    }

    pub(super) fn rect(&mut self, x: f32, y: f32, width: f32, height: f32) {
        self.draw(format!(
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
        self.draw(format!(
            r#"<path d="M {from_x} {y} Q {middle} {outer} {to_x} {y} Q {middle} {inner} {from_x} {y} Z"/>"#
        ));
        self.include(from_x, y);
        self.include(to_x, y + height);
    }

    /// A slur, thickest in the middle, where its outer edge is this curve
    pub(super) fn slur(&mut self, curve: &Curve, space: f32) {
        let Curve {
            from_x,
            from_y,
            to_x,
            to_y,
            height,
        } = *curve;
        let first_x = from_x + (to_x - from_x) / 3.0;
        let second_x = to_x - (to_x - from_x) / 3.0;
        let first_y = from_y + (to_y - from_y) / 3.0;
        let second_y = to_y - (to_y - from_y) / 3.0;
        // Such a curve gets three quarters of the way to its two control points
        let outer = height * 4.0 / 3.0;
        let inner =
            outer - height.signum() * SLUR_THICKNESS * space * curve.steepness() * 4.0 / 3.0;
        self.draw(format!(
            r#"<path d="M {from_x} {from_y} C {first_x} {} {second_x} {} {to_x} {to_y} C {second_x} {} {first_x} {} {from_x} {from_y} Z"/>"#,
            first_y + outer,
            second_y + outer,
            second_y + inner,
            first_y + inner,
        ));
        for step in 0..=SLUR_STEPS {
            let x = from_x + (to_x - from_x) * step as f32 / SLUR_STEPS as f32;
            self.include(x, curve.y(x));
        }
    }

    /// A hairpin, from two lines `from_open` apart to the same two `to_open` apart;
    /// `y` is in the middle between them
    pub(super) fn hairpin(&mut self, wedge: &Wedge, y: f32, thickness: f32) {
        let Wedge {
            from_x,
            to_x,
            from_open,
            to_open,
        } = *wedge;
        let from = from_open / 2.0;
        let to = to_open / 2.0;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {from_x} {} L {to_x} {} M {from_x} {} L {to_x} {}"/>"#,
            y + from,
            y + to,
            y - from,
            y - to,
        ));
        let half = from.max(to) + thickness / 2.0;
        self.include(from_x, y - half);
        self.include(to_x, y + half);
    }

    pub(super) fn slide(
        &mut self,
        (from_x, from_y): (f32, f32),
        (to_x, to_y): (f32, f32),
        thickness: f32,
    ) {
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {from_x} {from_y} L {to_x} {to_y}"/>"#
        ));
        self.include(from_x, from_y);
        self.include(to_x, to_y);
    }

    /// A curve that starts out level, and gets steeper toward its end
    pub(super) fn bend(
        &mut self,
        (from_x, from_y): (f32, f32),
        (to_x, to_y): (f32, f32),
        thickness: f32,
    ) {
        let level_x = from_x + (to_x - from_x) / 3.0;
        let steep_y = from_y + 0.66 * (to_y - from_y);
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {from_x} {from_y} C {level_x} {from_y} {to_x} {steep_y} {to_x} {to_y}"/>"#
        ));
        self.include(from_x, from_y);
        self.include(to_x, to_y);
    }

    /// A wavy line up from one y to another, around `x`; `width` is that of all its waves
    pub(super) fn wave(
        &mut self,
        x: f32,
        (from_y, to_y): (f32, f32),
        waves: usize,
        width: f32,
        thickness: f32,
    ) {
        let half = (to_y - from_y) / (2 * waves) as f32;
        let bend = width - thickness;
        let mut path = format!("M {x} {from_y}");
        for index in 0..2 * waves {
            let side = if index % 2 == 0 { bend } else { -bend };
            let y = from_y + index as f32 * half;
            path += &format!(" Q {} {} {x} {}", x + side, y + half / 2.0, y + half);
        }
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="{path}"/>"#
        ));
        self.include(x - width / 2.0, from_y);
        self.include(x + width / 2.0, to_y);
    }

    /// A filled shape with this path, whose edge is drawn too, with round corners
    pub(super) fn round_shape(&mut self, points: &[(f32, f32)], path: &str, thickness: f32) {
        self.draw(format!(
            r#"<path fill="currentColor" stroke="currentColor" stroke-linejoin="round" stroke-width="{thickness}" d="{path}"/>"#
        ));
        for &(x, y) in points {
            self.include(x, y);
        }
    }

    /// The outline of an x that is `width` wide, whose left end is at `x` and whose middle at `y`
    pub(super) fn hollow_cross(&mut self, (x, y): (f32, f32), width: f32) {
        let middle = x + width / 2.0;
        let mut path = String::new();
        for (index, (right, up)) in HALF_CROSS.iter().enumerate() {
            let start = if index == 0 { "M" } else { " L" };
            path += &format!("{start} {} {}", middle + right * width, y + up * width);
        }
        // The left half is the same from the bottom to the top
        for (right, up) in HALF_CROSS {
            path += &format!(" L {} {}", middle - right * width, y - up * width);
        }
        let thickness = CROSS_EDGE * width;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-linejoin="round" stroke-width="{thickness}" d="{path} Z"/>"#
        ));
        self.include(x, y - 0.4 * width);
        self.include(x + width, y + 0.4 * width);
    }

    /// A slanting bar from its lower left end at `x` to its upper right one, with its middle at the
    /// height `y`; its level edges are `edge` wide, and it is hollow with sides that are not None
    pub(super) fn slash(
        &mut self,
        (x, y): (f32, f32),
        (width, height): (f32, f32),
        edge: f32,
        sides: Option<f32>,
    ) {
        let slant = width - edge;
        let (low, high) = (y - height / 2.0, y + height / 2.0);
        let mut path = format!(
            "M {x} {low} L {} {low} L {} {high} L {} {high} Z",
            x + edge,
            x + width,
            x + slant
        );
        if let Some(side) = sides {
            // How far the slanting sides move for each step up
            let lean = slant / height;
            let (low, high) = (low + side, high - side);
            let left = x + side * (1.0 + lean);
            let right = left + edge - 2.0 * side;
            let rise = (high - low) * lean;
            path += &format!(
                " M {left} {low} L {right} {low} L {} {high} L {} {high} Z",
                right + rise,
                left + rise
            );
        }
        self.draw(format!(r#"<path fill-rule="evenodd" d="{path}"/>"#));
        self.include(x, low);
        self.include(x + width, high);
    }

    pub(super) fn circle(&mut self, (x, y): (f32, f32), radius: f32, thickness: f32) {
        self.draw(format!(
            r#"<circle fill="none" stroke="currentColor" stroke-width="{thickness}" cx="{x}" cy="{y}" r="{radius}"/>"#
        ));
        let edge = radius + thickness / 2.0;
        self.include(x - edge, y - edge);
        self.include(x + edge, y + edge);
    }

    /// A U whose round end is at the height `low`; it is upside down when that is over `high`
    pub(super) fn cup(&mut self, (left, right): (f32, f32), low: f32, high: f32, thickness: f32) {
        let middle = (low + high) / 2.0;
        // The ends of a curve pull it three quarters of the way
        let pull = middle + (low - middle) * 4.0 / 3.0;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {left} {high} L {left} {middle} C {left} {pull} {right} {pull} {right} {middle} L {right} {high}"/>"#
        ));
        self.include_line((left, low.min(high)), (right, low.max(high)), thickness);
    }

    /// A V whose tip is at the height `low`; it is upside down when that is over `high`
    pub(super) fn point(&mut self, (left, right): (f32, f32), low: f32, high: f32, thickness: f32) {
        let middle = (left + right) / 2.0;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {left} {high} L {middle} {low} L {right} {high}"/>"#
        ));
        self.include_line((left, low.min(high)), (right, low.max(high)), thickness);
    }

    /// A filled shape, which is between these two corners
    pub(super) fn shape(&mut self, path: &str, corners: [(f32, f32); 2]) {
        self.draw(format!(r#"<path d="{path}"/>"#));
        for (x, y) in corners {
            self.include(x, y);
        }
    }

    /// A ring that is higher than wide, with thicker sides, on an upright line `stem` high
    pub(super) fn ring_on_stem(
        &mut self,
        (left, bottom): (f32, f32),
        (right, top): (f32, f32),
        stem: f32,
        thickness: f32,
    ) {
        let x = (left + right) / 2.0;
        let y = (bottom + stem + top) / 2.0;
        let (width, height) = ((right - left) / 2.0, top - y);
        let mut path = String::new();
        for (width, height) in [
            (width, height),
            (width - 1.7 * thickness, height - thickness),
        ] {
            let (from, to) = (x - width, x + width);
            path += &format!(
                "M {from} {y} A {width} {height} 0 1 0 {to} {y} A {width} {height} 0 1 0 {from} {y} Z "
            );
        }
        self.draw(format!(
            r#"<path fill-rule="evenodd" d="{}"/>"#,
            path.trim_end()
        ));
        self.slide((x, bottom), (x, bottom + stem), 1.5 * thickness);
        self.include(left, bottom);
        self.include(right, top);
    }

    fn include_line(&mut self, (left, low): (f32, f32), (right, high): (f32, f32), thickness: f32) {
        let half = thickness / 2.0;
        self.include(left - half, low - half);
        self.include(right + half, high + half);
    }

    /// A square bracket that is open to the right
    pub(super) fn bracket(
        &mut self,
        (left, right): (f32, f32),
        (low, high): (f32, f32),
        thickness: f32,
    ) {
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {right} {low} L {left} {low} L {left} {high} L {right} {high}"/>"#
        ));
        self.include(left, low);
        self.include(right, high);
    }

    /// A beam: a band from (from_x, from_y) to (to_x, to_y), `thickness` thick below that edge,
    /// or above it when `thickness` is negative
    pub(super) fn beam(&mut self, from_x: f32, from_y: f32, to_x: f32, to_y: f32, thickness: f32) {
        let inner_from = from_y - thickness;
        let inner_to = to_y - thickness;
        self.draw(format!(
            r#"<path d="M {from_x} {from_y} L {to_x} {to_y} L {to_x} {inner_to} L {from_x} {inner_from} Z"/>"#
        ));
        self.include(from_x, from_y);
        self.include(to_x, to_y);
        self.include(from_x, inner_from);
        self.include(to_x, inner_to);
    }

    pub(super) fn right(&self) -> f32 {
        self.max_x
    }

    pub(super) fn top(&self) -> f32 {
        self.max_y
    }

    pub(super) fn bottom(&self) -> f32 {
        self.min_y
    }

    pub(super) fn width(&self) -> f32 {
        self.max_x - self.min_x
    }

    pub(super) fn height(&self) -> f32 {
        self.max_y - self.min_y
    }

    /// Takes over everything that is drawn on another canvas, moved `right` to the right
    pub(super) fn add(&mut self, other: Canvas, right: f32) {
        if right == 0.0 {
            self.paths.extend(other.paths);
        } else {
            let paths = other.paths.concat();
            self.draw(format!(
                r#"<g transform="translate({right} 0)">{paths}</g>"#
            ));
        }
        self.include(other.min_x + right, other.min_y);
        self.include(other.max_x + right, other.max_y);
    }

    pub(super) fn left_reach(&self) -> f32 {
        (-self.min_x).max(0.0)
    }

    pub(super) fn svg(&self) -> String {
        self.svg_of(self.min_x, self.max_y, self.width(), self.height())
    }

    /// Only what is in this box, which may be larger than what is drawn: the corner at `left` and
    /// `top` and the size are in font units, which measure y up
    pub(super) fn svg_of(&self, left: f32, top: f32, width: f32, height: f32) -> String {
        format!(
            r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{left} {} {width} {height}"><g transform="scale(1 -1)" fill="currentColor">{}</g></svg>"#,
            -top,
            self.paths.concat(),
        )
    }
}
