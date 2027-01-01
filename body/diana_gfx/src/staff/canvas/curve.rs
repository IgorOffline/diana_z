//! The curves of slurs and ties

use diana_music::{CurveShape, CurveStyle, SignOffset};

/// The most that a steep slur grows
const MOST_STEEPNESS: f32 = 3.0;
/// For curves of dashes or dots, in staff spaces: about how long one of them is with the gap
/// after it; only about, as each curve starts and ends with one
const DASH_PERIOD: f32 = 0.75;
/// How much of that is the dash or the dot itself
const DASH: f32 = 0.4;
const DOT: f32 = 0.1;
/// How often the way along a curve is halved to find the place over some x
const HALVINGS: u32 = 16;

/// A curve from (from_x, from_y) to (to_x, to_y); in the middle it is `height` away from the
/// straight line between them, over it, or under it when negative, before it gets another shape
pub(in crate::staff) struct Curve {
    pub(in crate::staff) from_x: f32,
    pub(in crate::staff) from_y: f32,
    pub(in crate::staff) to_x: f32,
    pub(in crate::staff) to_y: f32,
    pub(in crate::staff) height: f32,
    /// How far its two inner points are from where they usually are; None when they are there
    moved: Option<[(f32, f32); 2]>,
}

impl Curve {
    pub(in crate::staff) fn between(
        (from_x, from_y): (f32, f32),
        (to_x, to_y): (f32, f32),
        height: f32,
    ) -> Curve {
        Curve {
            from_x,
            from_y,
            to_x,
            to_y,
            height,
            moved: None,
        }
    }

    /// The same with each of its four points moved this far
    pub(in crate::staff) fn shaped(&self, shape: CurveShape, space: f32) -> Curve {
        let far = |offset: SignOffset| {
            let right = offset.right as f32 / 100.0 * space;
            (right, offset.up as f32 / 100.0 * space)
        };
        let [start, first, second, end] = shape.points.map(far);
        let mut curve = Curve {
            from_x: self.from_x + start.0,
            from_y: self.from_y + start.1,
            to_x: self.to_x + end.0,
            to_y: self.to_y + end.1,
            ..*self
        };
        let mut moved = [first, second];
        let usual = curve.pulls();
        for (index, (x, y)) in self.pulls().into_iter().enumerate() {
            moved[index].0 += x - usual[index].0;
            moved[index].1 += y - usual[index].1;
        }
        curve.moved = Some(moved);
        curve
    }

    /// The two points that pull it away from the line between its ends; it gets three quarters of
    /// the way to them
    pub(super) fn pulls(&self) -> [(f32, f32); 2] {
        let third = (self.to_x - self.from_x) / 3.0;
        let rise = (self.to_y - self.from_y) / 3.0;
        let up = self.height * 4.0 / 3.0;
        let [first, second] = self.moved.unwrap_or_default();
        [
            (
                self.from_x + third + first.0,
                self.from_y + rise + up + first.1,
            ),
            (
                self.to_x - third + second.0,
                self.to_y - rise + up + second.1,
            ),
        ]
    }

    /// How high it is at `x`, or at the nearer end when it does not reach that far
    pub(in crate::staff) fn y(&self, x: f32) -> f32 {
        if self.moved.is_some() {
            return self.point(self.part_at(x)).1;
        }
        let run = (self.to_x - self.from_x).max(f32::EPSILON);
        let t = ((x - self.from_x) / run).clamp(0.0, 1.0);
        self.from_y + t * (self.to_y - self.from_y) + 4.0 * t * (1.0 - t) * self.height
    }

    /// Where it is at this part of the way, from 0 to 1
    fn point(&self, t: f32) -> (f32, f32) {
        let [first, second] = self.pulls();
        let left = 1.0 - t;
        let parts = [
            left * left * left,
            3.0 * left * left * t,
            3.0 * left * t * t,
            t * t * t,
        ];
        let points = [
            (self.from_x, self.from_y),
            first,
            second,
            (self.to_x, self.to_y),
        ];
        let mut at = (0.0, 0.0);
        for (part, (x, y)) in parts.into_iter().zip(points) {
            at.0 += part * x;
            at.1 += part * y;
        }
        at
    }

    /// Which part of the way is over this x
    fn part_at(&self, x: f32) -> f32 {
        let (mut before, mut after) = (0.0, 1.0);
        for _ in 0..HALVINGS {
            let middle = (before + after) / 2.0;
            if self.point(middle).0 < x {
                before = middle;
            } else {
                after = middle;
            }
        }
        (before + after) / 2.0
    }

    /// The same curve between the same ends, but this much higher in the middle
    pub(super) fn raised(&self, more: f32) -> Curve {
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
    pub(super) fn dashes(&self, style: CurveStyle, space: f32) -> Vec<(f32, f32)> {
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
    pub(in crate::staff) fn steepness(&self) -> f32 {
        let run = (self.to_x - self.from_x).max(f32::EPSILON);
        ((self.to_y - self.from_y).abs() / run).clamp(1.0, MOST_STEEPNESS)
    }
}

/// The height of the control point for the part of this curve between these two places: such a part
/// gets halfway from the straight line between its ends to that point
pub(super) fn pull(curve: &Curve, from_x: f32, to_x: f32) -> f32 {
    2.0 * curve.y((from_x + to_x) / 2.0) - (curve.y(from_x) + curve.y(to_x)) / 2.0
}
