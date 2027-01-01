//! The SVG being drawn: glyphs, lines, ties and beams, and the box they fill

mod shape;

pub(super) use shape::ShapeNote;

use diana_glyph_spi::Outline;
use diana_music::{Color, CurveStyle};

use super::ink::Ink;
use crate::Engraver;

/// How high a very long tie is, and how long one is that is half as high
const TIE_MAX_HEIGHT: f32 = 0.78;
const TIE_HALF_LENGTH: f32 = 2.0;
const TIE_THICKNESS: f32 = 0.2;
const SLUR_THICKNESS: f32 = 0.2;
/// The most that a steep slur grows
const MOST_STEEPNESS: f32 = 3.0;
/// How many parts a slur is measured in, for the box around it
const SLUR_STEPS: u32 = 16;
/// For curves of dashes or dots, in staff spaces: about how long one of them is with the gap
/// after it; only about, as each curve starts and ends with one
const DASH_PERIOD: f32 = 0.75;
/// How much of that is the dash or the dot itself
const DASH: f32 = 0.4;
const DOT: f32 = 0.1;
/// The width of the line around each of them, so that they can be seen at the thin ends too
const DASH_PEN: f32 = 0.08;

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

    /// The same curve between the same ends, but this much higher in the middle
    fn raised(&self, more: f32) -> Curve {
        Curve {
            height: self.height + more,
            ..*self
        }
    }

    /// How far it is, in a straight line, between these two parts of the way, each from 0 to 1
    fn distance(&self, start: f32, end: f32) -> f32 {
        let from_x = self.from_x + start * (self.to_x - self.from_x);
        let to_x = self.from_x + end * (self.to_x - self.from_x);
        (to_x - from_x).hypot(self.y(to_x) - self.y(from_x))
    }

    /// Where the dashes of this style start and end, as parts of the way from 0 to 1
    fn dashes(&self, style: CurveStyle, space: f32) -> Vec<(f32, f32)> {
        let mut dashes: Vec<(f32, f32)> = Vec::new();
        match style {
            CurveStyle::Solid => dashes.push((0.0, 1.0)),
            CurveStyle::Dashed => self.add_dashes(&mut dashes, 0.0, 1.0, DASH, space),
            CurveStyle::Dotted => self.add_dashes(&mut dashes, 0.0, 1.0, DOT, space),
            CurveStyle::HalfDashed => {
                self.add_dashes(&mut dashes, 0.0, 0.5, DASH, space);
                dashes.push((0.5, 1.0));
            }
            CurveStyle::HalfSolid => {
                dashes.push((0.0, 0.5));
                self.add_dashes(&mut dashes, 0.5, 1.0, DASH, space);
            }
        }
        dashes
    }

    /// Adds as many as there is room for from `start` to `end`, with one at both; `dash` is how
    /// much of the period each one takes
    fn add_dashes(
        &self,
        dashes: &mut Vec<(f32, f32)>,
        start: f32,
        end: f32,
        dash: f32,
        space: f32,
    ) {
        let gaps = (self.distance(start, end) / (DASH_PERIOD * space)).floor();
        let period = (end - start) / (gaps + dash);
        for index in 0..=gaps as u32 {
            let from = start + period * index as f32;
            dashes.push((from, from + period * dash));
        }
    }

    /// How many times higher and thicker than others it has to be to look like them: 1 unless it
    /// rises or falls more than it goes to the right, as from one staff to another
    pub(super) fn steepness(&self) -> f32 {
        let run = (self.to_x - self.from_x).max(f32::EPSILON);
        ((self.to_y - self.from_y).abs() / run).clamp(1.0, MOST_STEEPNESS)
    }
}

/// The height of the control point for the part of this curve between these two places: such a part
/// gets halfway from the straight line between its ends to that point
fn pull(curve: &Curve, from_x: f32, to_x: f32) -> f32 {
    2.0 * curve.y((from_x + to_x) / 2.0) - (curve.y(from_x) + curve.y(to_x)) / 2.0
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
#[derive(Clone)]
pub(super) struct Canvas {
    paths: Vec<String>,
    ink: Ink,
    /// Between two staff lines, by which the ink moves signs; 0 where they are only measured
    space: f32,
    /// Where staff lines have a gap for what stands on them: from left to right, and how high
    gaps: Vec<(f32, f32, f32)>,
    min_x: f32,
    min_y: f32,
    max_x: f32,
    max_y: f32,
}

impl Canvas {
    pub(super) fn new() -> Canvas {
        Canvas {
            paths: Vec::new(),
            ink: Ink::PLAIN,
            space: 0.0,
            gaps: Vec::new(),
            min_x: f32::INFINITY,
            min_y: f32::INFINITY,
            max_x: f32::NEG_INFINITY,
            max_y: f32::NEG_INFINITY,
        }
    }

    /// One to draw on, for staves whose lines are so far apart
    pub(super) fn with_space(space: f32) -> Canvas {
        Canvas {
            space,
            ..Canvas::new()
        }
    }

    /// What is drawn while `is_hiding` takes its room, but cannot be seen
    pub(super) fn hide(&mut self, is_hiding: bool) {
        self.ink = Ink::PLAIN.hidden_if(is_hiding);
    }

    /// What is drawn from here on has this ink; returns the one before
    pub(super) fn dip(&mut self, ink: Ink) -> Ink {
        std::mem::replace(&mut self.ink, ink)
    }

    /// The same, but what could not be seen stays so
    pub(super) fn dip_unless_hidden(&mut self, ink: Ink) -> Ink {
        self.dip(ink.hidden_if(self.ink.is_hidden))
    }

    /// The same with a color for whatever can be seen
    pub(super) fn dip_color(&mut self, color: Color) -> Ink {
        self.dip(Ink {
            color: Some(color),
            ..self.ink
        })
    }

    fn draw(&mut self, path: String) {
        if self.ink.is_hidden {
            return;
        }
        let (right, up) = self.offset();
        let path = if (right, up) == (0.0, 0.0) {
            path
        } else {
            format!(r#"<g transform="translate({right} {up})">{path}</g>"#)
        };
        let Some(color) = self.ink.color else {
            self.paths.push(path);
            return;
        };
        let Color { red, green, blue } = color;
        let name = format!("#{red:02x}{green:02x}{blue:02x}");
        let path = path.replace("currentColor", &name);
        self.paths.push(format!(r#"<g fill="{name}">{path}</g>"#));
    }

    /// How far what is drawn now is from its place, in font units
    fn offset(&self) -> (f32, f32) {
        let offset = self.ink.offset;
        let unit = self.space / 100.0;
        (offset.right as f32 * unit, offset.up as f32 * unit)
    }

    /// Has room for this point, and for where it is drawn when it is moved from there
    fn include(&mut self, x: f32, y: f32) {
        let (right, up) = self.offset();
        self.min_x = self.min_x.min(x).min(x + right);
        self.min_y = self.min_y.min(y).min(y + up);
        self.max_x = self.max_x.max(x).max(x + right);
        self.max_y = self.max_y.max(y).max(y + up);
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
        if scale == 1.0 {
            return self.glyph(engraver, character, x, y);
        }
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

    /// A line from (from_x, from_y) to (to_x, to_y) whose two ends are upright
    pub(super) fn tilted_line(
        &mut self,
        (from_x, from_y): (f32, f32),
        (to_x, to_y): (f32, f32),
        thickness: f32,
    ) {
        if from_y == to_y {
            self.line(from_x, to_x, from_y, thickness);
            return;
        }
        let width = to_x - from_x;
        let rise = to_y - from_y;
        let low = from_y - thickness / 2.0;
        self.draw(format!(
            r#"<path d="M {from_x} {low} l {width} {rise} v {thickness} l {} {} Z"/>"#,
            -width, -rise
        ));
        for y in [-thickness / 2.0, thickness / 2.0] {
            self.include(from_x, from_y + y);
            self.include(to_x, to_y + y);
        }
    }

    /// Leaves this part of a staff line at the height `y` out when it is drawn later, unless what
    /// is drawn now cannot be seen
    pub(super) fn leave_gap(&mut self, (from, to): (f32, f32), y: f32) {
        if !self.ink.is_hidden {
            self.gaps.push((from, to, y));
        }
    }

    pub(super) fn forget_gaps(&mut self) {
        self.gaps.clear();
    }

    /// A staff line without what was left out of it
    pub(super) fn cut_line(&mut self, (from, to): (f32, f32), y: f32, thickness: f32) {
        let mut gaps = self.gaps.clone();
        gaps.retain(|gap| (gap.2 - y).abs() < thickness);
        gaps.sort_by(|one, other| one.0.total_cmp(&other.0));
        let mut start = from;
        for (left, right, _) in gaps {
            if left > start {
                self.line(start, left.min(to), y, thickness);
            }
            start = start.max(right);
        }
        if start < to {
            self.line(start, to, y, thickness);
        }
    }

    /// A tie: an arch from (from_x, y) to (to_x, y), thickest in the middle,
    /// bulging up when `above`, down otherwise
    pub(super) fn tie(
        &mut self,
        from_x: f32,
        to_x: f32,
        y: f32,
        space: f32,
        above: bool,
        style: CurveStyle,
    ) {
        let up = if above { 1.0 } else { -1.0 };
        let length = to_x - from_x;
        let height = up * TIE_MAX_HEIGHT * space * length / (length + TIE_HALF_LENGTH * space);
        if style != CurveStyle::Solid {
            let curve = Curve {
                from_x,
                from_y: y,
                to_x,
                to_y: y,
                height,
            };
            self.dashes(&curve, TIE_THICKNESS, space, style);
            return;
        }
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
    pub(super) fn slur(&mut self, curve: &Curve, space: f32, style: CurveStyle) {
        if style != CurveStyle::Solid {
            self.dashes(curve, SLUR_THICKNESS * curve.steepness(), space, style);
            return;
        }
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
        self.include_curve(curve);
    }

    fn include_curve(&mut self, curve: &Curve) {
        for step in 0..=SLUR_STEPS {
            let x = curve.from_x + (curve.to_x - curve.from_x) * step as f32 / SLUR_STEPS as f32;
            self.include(x, curve.y(x));
        }
    }

    /// A tie or slur in one of the other styles: the same shape, with gaps; `thickness` is that of
    /// its middle, in staff spaces
    fn dashes(&mut self, curve: &Curve, thickness: f32, space: f32, style: CurveStyle) {
        let inward = -curve.height.signum() * space;
        let outer = curve.raised(inward * DASH_PEN / 2.0);
        let inner = outer.raised(inward * (thickness - DASH_PEN));
        let run = curve.to_x - curve.from_x;
        let mut path = String::new();
        for (start, end) in curve.dashes(style, space) {
            let from_x = curve.from_x + run * start;
            let to_x = curve.from_x + run * end;
            let middle = (from_x + to_x) / 2.0;
            if !path.is_empty() {
                path.push(' ');
            }
            path.push_str(&format!(
                "M {from_x} {} Q {middle} {} {to_x} {} L {to_x} {} Q {middle} {} {from_x} {} Z",
                outer.y(from_x),
                pull(&outer, from_x, to_x),
                outer.y(to_x),
                inner.y(to_x),
                pull(&inner, from_x, to_x),
                inner.y(from_x),
            ));
        }
        let pen = DASH_PEN * space;
        self.draw(format!(
            r#"<path stroke="currentColor" stroke-width="{pen}" stroke-linejoin="round" d="{path}"/>"#
        ));
        self.include_curve(curve);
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

    pub(super) fn left(&self) -> f32 {
        self.min_x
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
