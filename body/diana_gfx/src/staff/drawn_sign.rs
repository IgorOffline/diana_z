//! Signs at a note that the font has no glyphs for, all in staff spaces

use diana_music::{Fermata, Side, Technique};

use super::canvas::{Canvas, Wedge};

const THICKNESS: f32 = 0.13;
const SWELL_WIDTH: f32 = 3.6;
const SWELL_HEIGHT: f32 = 0.9;
/// Between its two halves
const SWELL_GAP: f32 = 0.3;
const FOOT_WIDTH: f32 = 1.0;
const FOOT_HEIGHT: f32 = 1.1;
const THUMB_WIDTH: f32 = 0.8;
const THUMB_HEIGHT: f32 = 1.4;
/// Of the line under the ring of a thumb
const THUMB_STEM: f32 = 0.4;

const RING_SIZE: f32 = 0.75;
/// How far the line through a ring goes beyond it on each side
const BEYOND_RING: f32 = 0.12;

#[derive(Clone, Copy)]
pub(super) enum DrawnSign {
    /// < and > for a note that swells and fades
    Swell,
    /// A ring with a slanting line through it
    CutRing,
    /// A ring on a short line
    Thumb,
    /// A U, or one upside down when it opens to the bottom
    Heel {
        opens: Side,
    },
    /// A V, or one upside down when it opens to the bottom
    Toe {
        opens: Side,
    },
    Ring,
    /// One tent in another one
    VeryShortFermata(Side),
    /// Half an arc; the empty half on the right keeps its dot over the middle of the note
    HenzeShortFermata(Side),
    HenzeLongFermata(Side),
    /// An S between two dots
    Signum(Side),
}

impl DrawnSign {
    /// None when the font has a glyph for it
    pub(super) fn of(technique: Technique, side: Side) -> Option<DrawnSign> {
        match technique {
            Technique::HalfOpen => Some(DrawnSign::CutRing),
            Technique::Espressivo => Some(DrawnSign::Swell),
            Technique::RoundHeel => Some(DrawnSign::Ring),
            Technique::SignumCongruentiae => Some(DrawnSign::Signum(side)),
            Technique::Heel | Technique::LeftHeel => Some(DrawnSign::Heel { opens: Side::Above }),
            Technique::RightHeel | Technique::UpsideDownHeel => {
                Some(DrawnSign::Heel { opens: Side::Below })
            }
            Technique::LeftToe | Technique::UpsideDownToe => {
                Some(DrawnSign::Toe { opens: Side::Above })
            }
            Technique::Toe | Technique::RightToe => Some(DrawnSign::Toe { opens: Side::Below }),
            _ => None,
        }
    }

    /// The same for a fermata on this side
    pub(super) fn of_fermata(fermata: Fermata, side: Side) -> Option<DrawnSign> {
        match fermata {
            Fermata::VeryShort => Some(DrawnSign::VeryShortFermata(side)),
            Fermata::HenzeShort => Some(DrawnSign::HenzeShortFermata(side)),
            Fermata::HenzeLong => Some(DrawnSign::HenzeLongFermata(side)),
            _ => None,
        }
    }

    pub(super) fn size(self) -> (f32, f32) {
        match self {
            DrawnSign::Swell => (SWELL_WIDTH, SWELL_HEIGHT),
            DrawnSign::CutRing => (RING_SIZE + 2.0 * BEYOND_RING, RING_SIZE + 2.0 * BEYOND_RING),
            DrawnSign::Thumb => (THUMB_WIDTH, THUMB_HEIGHT),
            DrawnSign::Heel { .. } | DrawnSign::Toe { .. } => (FOOT_WIDTH, FOOT_HEIGHT),
            DrawnSign::Ring => (FOOT_WIDTH, FOOT_WIDTH),
            DrawnSign::VeryShortFermata(_) => (2.5, 2.4),
            DrawnSign::HenzeShortFermata(_) => (2.56, 1.55),
            DrawnSign::HenzeLongFermata(_) => (2.65, 1.55),
            DrawnSign::Signum(_) => (1.36, 2.47),
        }
    }

    /// Its lower left corner is there, and `space` is the size of a staff space
    pub(super) fn draw(self, canvas: &mut Canvas, space: f32, (left, bottom): (f32, f32)) {
        let (width, height) = self.size();
        let (right, top) = (left + width * space, bottom + height * space);
        let thickness = THICKNESS * space;
        // The middles of the lines at its edges
        let half = thickness / 2.0;
        let (low, high) = match self {
            DrawnSign::Heel { opens: Side::Below } | DrawnSign::Toe { opens: Side::Below } => {
                (top - half, bottom + half)
            }
            _ => (bottom + half, top - half),
        };
        match self {
            DrawnSign::Swell => {
                let middle = (left + right) / 2.0;
                let gap = SWELL_GAP / 2.0 * space;
                let open = height * space - thickness;
                let y = (bottom + top) / 2.0;
                let louder = Wedge {
                    from_x: left,
                    to_x: middle - gap,
                    from_open: 0.0,
                    to_open: open,
                };
                let softer = Wedge {
                    from_x: middle + gap,
                    to_x: right,
                    from_open: open,
                    to_open: 0.0,
                };
                canvas.hairpin(&louder, y, thickness);
                canvas.hairpin(&softer, y, thickness);
            }
            DrawnSign::CutRing => {
                let middle = ((left + right) / 2.0, (bottom + top) / 2.0);
                canvas.circle(middle, RING_SIZE / 2.0 * space - half, thickness);
                canvas.slide((left, bottom), (right, top), thickness);
            }
            DrawnSign::Ring => {
                let middle = ((left + right) / 2.0, (bottom + top) / 2.0);
                canvas.circle(middle, FOOT_WIDTH / 2.0 * space - half, thickness);
            }
            DrawnSign::VeryShortFermata(side) => {
                let mut shape = Shape::new(side, true, space, (left, bottom), (right, top));
                shape.dot((1.06, 0.25), 0.25);
                shape.corners(&[
                    (0.0, 0.08),
                    (1.25, 2.4),
                    (2.5, 0.0),
                    (1.97, 0.0),
                    (1.07, 1.72),
                    (0.17, 0.0),
                ]);
                shape.corners(&[
                    (0.33, 0.0),
                    (1.11, 1.47),
                    (1.86, 0.0),
                    (1.58, 0.0),
                    (1.06, 1.0),
                    (0.53, 0.0),
                ]);
                shape.draw(canvas);
            }
            DrawnSign::HenzeShortFermata(side) => {
                let mut shape = Shape::new(side, false, space, (left, bottom), (right, top));
                shape.dot((1.28, 0.28), 0.28);
                shape.start((0.0, 0.08));
                shape.curve((0.15, 0.9), (0.7, 1.5), (1.36, 1.55));
                shape.line((1.36, 1.15));
                shape.curve((0.8, 1.12), (0.35, 0.7), (0.17, 0.03));
                shape.draw(canvas);
            }
            DrawnSign::HenzeLongFermata(side) => {
                let mut shape = Shape::new(side, false, space, (left, bottom), (right, top));
                shape.dot((0.89, 0.28), 0.28);
                shape.dot((1.76, 0.28), 0.28);
                shape.start((0.0, 0.08));
                shape.curve((0.3, 2.04), (2.35, 2.04), (2.65, 0.08));
                shape.line((2.48, 0.03));
                shape.curve((2.2, 1.52), (0.45, 1.52), (0.17, 0.03));
                shape.draw(canvas);
            }
            DrawnSign::Signum(side) => {
                let mut shape = Shape::new(side, true, space, (left, bottom), (right, top));
                shape.dot((0.16, 0.22), 0.16);
                shape.dot((1.2, 0.22), 0.16);
                shape.start((1.3, 2.47));
                shape.curve((0.6, 2.4), (0.0, 2.15), (0.0, 1.75));
                shape.curve((0.0, 1.2), (0.75, 1.15), (0.75, 0.72));
                shape.curve((0.75, 0.4), (0.6, 0.2), (0.5, 0.0));
                shape.curve((0.9, 0.2), (1.08, 0.45), (1.08, 0.8));
                shape.curve((1.08, 1.35), (0.36, 1.4), (0.36, 1.85));
                shape.curve((0.36, 2.2), (0.75, 2.2), (1.05, 2.0));
                shape.curve((1.15, 2.1), (1.2, 2.25), (1.3, 2.47));
                shape.draw(canvas);
            }
            DrawnSign::Thumb => {
                let stem = THUMB_STEM * space;
                canvas.ring_on_stem((left, bottom), (right, top), stem, thickness);
            }
            DrawnSign::Heel { .. } => canvas.cup((left + half, right - half), low, high, thickness),
            DrawnSign::Toe { .. } => {
                canvas.point((left + half, right - half), low, high, thickness)
            }
        }
    }
}

/// The outline of a filled sign, whose points are written as they are over a note, in staff spaces
/// from its lower left corner
struct Shape {
    path: String,
    /// Where that corner is
    from: (f32, f32),
    /// How far a staff space goes to the right and up from there: below 0 when the sign is the
    /// other way around
    step: (f32, f32),
    space: f32,
    corners: [(f32, f32); 2],
}

impl Shape {
    /// Under a note it is turned around, or only upside down
    fn new(side: Side, turns: bool, space: f32, low: (f32, f32), high: (f32, f32)) -> Shape {
        let mut from = low;
        let mut step = (space, space);
        if side == Side::Below {
            from.1 = high.1;
            step.1 = -space;
            if turns {
                from.0 = high.0;
                step.0 = -space;
            }
        }
        Shape {
            path: String::new(),
            from,
            step,
            space,
            corners: [low, high],
        }
    }

    fn at(&self, (x, y): (f32, f32)) -> String {
        let x = self.from.0 + x * self.step.0;
        let y = self.from.1 + y * self.step.1;
        format!("{x} {y}")
    }

    fn dot(&mut self, (x, y): (f32, f32), radius: f32) {
        let left = self.at((x - radius, y));
        let right = self.at((x + radius, y));
        let size = radius * self.space;
        self.path +=
            &format!("M {left} A {size} {size} 0 1 0 {right} A {size} {size} 0 1 0 {left} Z ");
    }

    fn start(&mut self, point: (f32, f32)) {
        self.path += &format!("M {} ", self.at(point));
    }

    fn line(&mut self, to: (f32, f32)) {
        self.path += &format!("L {} ", self.at(to));
    }

    /// Pulled toward the first two points on its way to the third one
    fn curve(&mut self, one: (f32, f32), other: (f32, f32), to: (f32, f32)) {
        self.path += &format!("C {} {} {} ", self.at(one), self.at(other), self.at(to));
    }

    fn corners(&mut self, points: &[(f32, f32)]) {
        self.start(points[0]);
        for &point in &points[1..] {
            self.line(point);
        }
        self.path.push_str("Z ");
    }

    fn draw(self, canvas: &mut Canvas) {
        canvas.shape(&format!("{}Z", self.path), self.corners);
    }
}
