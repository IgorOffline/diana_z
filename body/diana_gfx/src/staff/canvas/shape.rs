//! Shapes drawn with lines and curves: crosses, slashes, diamonds, circles, frames, cups, rings
//! and brackets

use diana_music::ScaleStep;

use super::Canvas;

/// How far over the middle of a shape note the round side of a bowl starts, and that of a cone, as
/// parts of its height
const BOWL_EDGE: f32 = 0.17;
const CONE_EDGE: f32 = 0.13;

/// What the head of a shape note looks like
pub(in crate::staff) struct ShapeNote {
    pub(in crate::staff) step: ScaleStep,
    pub(in crate::staff) stem_up: bool,
    pub(in crate::staff) is_hollow: bool,
    /// How thick its sides are
    pub(in crate::staff) side: f32,
}

impl Canvas {
    /// A filled shape with this path, whose edge is drawn too, with round corners
    pub(in crate::staff) fn round_shape(
        &mut self,
        points: &[(f32, f32)],
        path: &str,
        thickness: f32,
    ) {
        self.draw(format!(
            r#"<path fill="currentColor" stroke="currentColor" stroke-linejoin="round" stroke-width="{thickness}" d="{path}"/>"#
        ));
        for &(x, y) in points {
            self.include(x, y);
        }
    }

    /// The outline of an x that is `width` wide, whose left end is at `x` and whose middle at `y`
    pub(in crate::staff) fn hollow_cross(&mut self, (x, y): (f32, f32), width: f32) {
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

    /// The head of a shape note whose left end is at `x` and whose middle is at the height `y`
    pub(in crate::staff) fn shape_note(
        &mut self,
        (x, y): (f32, f32),
        (width, height): (f32, f32),
        head: &ShapeNote,
    ) {
        // The line around it is as thick as its sides, with half of that on each side of the path
        let half = head.side / 2.0;
        let (left, right) = (x + half, x + width - half);
        let (low, high) = (y - height / 2.0 + half, y + height / 2.0 - half);
        let middle = x + width / 2.0;
        let path = match head.step {
            ScaleStep::Do => format!("M {left} {low} L {right} {low} L {middle} {high} Z"),
            ScaleStep::Re => {
                let edge = y + BOWL_EDGE * height;
                let round = low - (edge - low) / 3.0;
                format!(
                    "M {left} {high} L {right} {high} L {right} {edge} \
                     C {right} {round} {left} {round} {left} {edge} Z"
                )
            }
            ScaleStep::Mi => {
                format!("M {left} {y} L {middle} {high} L {right} {y} L {middle} {low} Z")
            }
            // Its upright edge is at the stem
            ScaleStep::Fa if head.stem_up => {
                format!("M {left} {high} L {right} {high} L {right} {low} Z")
            }
            ScaleStep::Fa => format!("M {right} {low} L {left} {low} L {left} {high} Z"),
            ScaleStep::La => {
                format!("M {left} {low} L {left} {high} L {right} {high} L {right} {low} Z")
            }
            ScaleStep::Ti => {
                let edge = y + CONE_EDGE * height;
                let round = high + (high - edge) / 3.0;
                let quarter = (right - left) / 4.0;
                format!(
                    "M {middle} {low} L {left} {edge} \
                     C {} {round} {} {round} {right} {edge} Z",
                    left + quarter,
                    right - quarter
                )
            }
        };
        let fill = if head.is_hollow {
            "none"
        } else {
            "currentColor"
        };
        self.draw(format!(
            r#"<path fill="{fill}" stroke="currentColor" stroke-linejoin="round" stroke-width="{}" d="{path}"/>"#,
            head.side
        ));
        self.include(x, y - height / 2.0);
        self.include(x + width, y + height / 2.0);
    }

    /// A slanting bar from its lower left end at `x` to its upper right one, with its middle at the
    /// height `y`; its level edges are `edge` wide, and it is hollow with sides that are not None
    pub(in crate::staff) fn slash(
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

    /// A diamond whose left corner is at `x` and whose middle is at the height `y`; it is hollow
    /// when `side`, the width of its sides, is given
    pub(in crate::staff) fn diamond(
        &mut self,
        (x, y): (f32, f32),
        (width, height): (f32, f32),
        side: Option<f32>,
    ) {
        let middle = x + width / 2.0;
        let up = height / 2.0;
        let mut path = format!(
            "M {x} {y} L {middle} {} L {} {y} L {middle} {} Z",
            y + up,
            x + width,
            y - up
        );
        if let Some(side) = side {
            // The corners of the hole are farther in than its edges are
            let diagonal = (width * width + height * height).sqrt();
            let inner_x = side * diagonal / height;
            let inner_up = up - side * diagonal / width;
            path += &format!(
                " M {} {y} L {middle} {} L {} {y} L {middle} {} Z",
                x + inner_x,
                y + inner_up,
                x + width - inner_x,
                y - inner_up
            );
        }
        self.draw(format!(r#"<path fill-rule="evenodd" d="{path}"/>"#));
        self.include(x, y - up);
        self.include(x + width, y + up);
    }

    pub(in crate::staff) fn circle(&mut self, (x, y): (f32, f32), radius: f32, thickness: f32) {
        self.draw(format!(
            r#"<circle fill="none" stroke="currentColor" stroke-width="{thickness}" cx="{x}" cy="{y}" r="{radius}"/>"#
        ));
        let edge = radius + thickness / 2.0;
        self.include(x - edge, y - edge);
        self.include(x + edge, y + edge);
    }

    /// A filled circle
    pub(in crate::staff) fn disc(&mut self, (x, y): (f32, f32), radius: f32) {
        self.draw(format!(r#"<circle cx="{x}" cy="{y}" r="{radius}"/>"#));
        self.include(x - radius, y - radius);
        self.include(x + radius, y + radius);
    }

    /// A box between these two corners, which are the middle of its line; its own corners are round
    /// when they have a radius
    pub(in crate::staff) fn frame(
        &mut self,
        (left, low): (f32, f32),
        (right, high): (f32, f32),
        radius: f32,
        thickness: f32,
    ) {
        let (from_x, to_x) = (left + radius, right - radius);
        let (from_y, to_y) = (low + radius, high - radius);
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {from_x} {low} L {to_x} {low} Q {right} {low} {right} {from_y} L {right} {to_y} Q {right} {high} {to_x} {high} L {from_x} {high} Q {left} {high} {left} {to_y} L {left} {from_y} Q {left} {low} {from_x} {low} Z"/>"#
        ));
        self.include_line((left, low), (right, high), thickness);
    }

    /// A U whose round end is at the height `low`; it is upside down when that is over `high`
    pub(in crate::staff) fn cup(
        &mut self,
        (left, right): (f32, f32),
        low: f32,
        high: f32,
        thickness: f32,
    ) {
        let middle = (low + high) / 2.0;
        // The ends of a curve pull it three quarters of the way
        let pull = middle + (low - middle) * 4.0 / 3.0;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {left} {high} L {left} {middle} C {left} {pull} {right} {pull} {right} {middle} L {right} {high}"/>"#
        ));
        self.include_line((left, low.min(high)), (right, low.max(high)), thickness);
    }

    /// A V whose tip is at the height `low`; it is upside down when that is over `high`
    pub(in crate::staff) fn point(
        &mut self,
        (left, right): (f32, f32),
        low: f32,
        high: f32,
        thickness: f32,
    ) {
        let middle = (left + right) / 2.0;
        self.draw(format!(
            r#"<path fill="none" stroke="currentColor" stroke-width="{thickness}" d="M {left} {high} L {middle} {low} L {right} {high}"/>"#
        ));
        self.include_line((left, low.min(high)), (right, low.max(high)), thickness);
    }

    /// A filled shape, which is between these two corners
    pub(in crate::staff) fn shape(&mut self, path: &str, corners: [(f32, f32); 2]) {
        self.draw(format!(r#"<path d="{path}"/>"#));
        for (x, y) in corners {
            self.include(x, y);
        }
    }

    /// A ring that is higher than wide, with thicker sides, on an upright line `stem` high
    pub(in crate::staff) fn ring_on_stem(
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

    pub(super) fn include_line(
        &mut self,
        (left, low): (f32, f32),
        (right, high): (f32, f32),
        thickness: f32,
    ) {
        let half = thickness / 2.0;
        self.include(left - half, low - half);
        self.include(right + half, high + half);
    }

    /// A square bracket that is open to the right
    pub(in crate::staff) fn bracket(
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
}

/// The corners of the right half of a hollow x from its middle, from the top to the bottom, each as
/// a part of its width
pub(super) const HALF_CROSS: [(f32, f32); 6] = [
    (0.0, 0.15),
    (0.27, 0.37),
    (0.47, 0.22),
    (0.2, 0.0),
    (0.47, -0.22),
    (0.27, -0.37),
];
pub(super) const CROSS_EDGE: f32 = 0.06;
