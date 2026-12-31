//! Small grids that show where the fingers of a chord go, over a staff or among words

use diana_music::{Barre, Color, DiagramDot, DiagramFingers, FretDiagram};

use super::canvas::Canvas;
use super::text::{TextBox, sized_text};
use crate::Engraver;

/// All as parts of the way from one string to the next, which is that from fret to fret too
const THICKNESS: f32 = 0.05;
const NUT_THICKNESS: f32 = 3.0 * THICKNESS;
/// How far the strings go on after the last fret
const OVERHANG: f32 = 1.0;
/// How far a finger is into its fret, and the size of its dot, which is larger with a number in it
const DOT_DOWN: f32 = 0.6;
const DOT_RADIUS: f32 = 0.25;
const NUMBERED_DOWN: f32 = 0.525;
const NUMBERED_RADIUS: f32 = 0.425;
/// A barre: how high its arch is, how thick, and how far each of its ends is from flat
const BARRE_HEIGHT: f32 = 0.5;
const BARRE_THICKNESS: f32 = 0.1;
/// The letters: an x or o over a string, the number of the first fret, and those of the fingers
const SIGN_SIZE: f32 = 0.9;
const FRET_SIZE: f32 = 1.1;
const FINGER_SIZE: f32 = 1.3;
const IN_DOT_SIZE: f32 = 0.85;
const SIGN_GAP: f32 = 0.2;
const FRET_GAP: f32 = 0.7;
const FINGER_GAP: f32 = 0.3;
/// How much of its width is left of the note that it is over
const LEFT_PART: f32 = 0.3;
const WHITE: Color = Color::new(255, 255, 255);

/// Where a grid is: its nut at the height `y`, and its lowest string at `x`
#[derive(Clone, Copy)]
struct Grid {
    x: f32,
    y: f32,
    /// From string to string
    step: f32,
    strings: u8,
    first_fret: u8,
    fret_count: u8,
}

impl Grid {
    fn string(self, string: u8) -> f32 {
        self.x + f32::from(self.strings - string) * self.step
    }

    /// The height of a finger that is this far into its fret
    fn finger(self, fret: u8, down: f32) -> f32 {
        self.y - (f32::from(fret - self.first_fret) + down) * self.step
    }

    fn bottom(self) -> f32 {
        self.y - (f32::from(self.fret_count) + OVERHANG) * self.step
    }
}

impl Engraver {
    /// Draws a grid at a note that starts at `x`, with its nut at the height `y`
    pub(super) fn fret_diagram(
        &self,
        canvas: &mut Canvas,
        diagram: &FretDiagram,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<TextBox> {
        let (first_fret, last_fret) = diagram.frets();
        let mut grid = Grid {
            x: 0.0,
            y,
            step: space * f32::from(diagram.percent) / 100.0,
            strings: diagram.strings,
            first_fret,
            fret_count: last_fret + 1 - first_fret,
        };
        let mut measured = Canvas::new();
        self.grid(&mut measured, diagram, grid)?;
        let left = -measured.left_reach();
        let width = measured.right() - left;
        grid.x = x - LEFT_PART * width - left;
        self.grid(canvas, diagram, grid)?;
        Some(TextBox {
            left: grid.x + left,
            right: grid.x + left + width,
            low: measured.bottom(),
            high: measured.top(),
        })
    }

    fn grid(&self, canvas: &mut Canvas, diagram: &FretDiagram, grid: Grid) -> Option<()> {
        let step = grid.step;
        let thickness = THICKNESS * step;
        let half = thickness / 2.0;
        let right = grid.string(1);
        for string in 1..=grid.strings {
            let left = grid.string(string) - half;
            let height = grid.y - grid.bottom();
            canvas.rect(left, grid.bottom(), thickness, height);
        }
        for fret in 0..=grid.fret_count {
            let y = grid.y - f32::from(fret) * step;
            canvas.line(grid.x - half, right + half, y, thickness);
        }
        let mut top = grid.y + half;
        if grid.first_fret == 1 {
            let nut = NUT_THICKNESS * step;
            top = grid.y - half + nut;
            canvas.rect(
                grid.x - half,
                grid.y - half,
                right - grid.x + thickness,
                nut,
            );
        }
        for barre in &diagram.barres {
            draw_barre(canvas, grid, barre, finger_place(diagram).0);
        }
        for dot in &diagram.dots {
            self.finger_dot(canvas, diagram, grid, dot)?;
        }
        let y = top + SIGN_GAP * step;
        for (strings, sign) in [(&diagram.muted, "X"), (&diagram.open, "O")] {
            for string in strings {
                self.letters_over(canvas, sign, grid.string(*string), y, SIGN_SIZE * step)?;
            }
        }
        if grid.first_fret > 1 {
            let words = format!("{}fr", grid.first_fret);
            let size = FRET_SIZE * step;
            let height = self
                .diagram_letters(&mut Canvas::new(), "1", 0.0, 0.0, size)?
                .high;
            let base = grid.y - (step + height) / 2.0;
            self.diagram_letters(canvas, &words, right + FRET_GAP * step, base, size)?;
        }
        Some(())
    }

    /// A dot in its fret, with its finger where the grid shows those
    fn finger_dot(
        &self,
        canvas: &mut Canvas,
        diagram: &FretDiagram,
        grid: Grid,
        dot: &DiagramDot,
    ) -> Option<()> {
        let step = grid.step;
        let (down, radius) = finger_place(diagram);
        let x = grid.string(dot.string);
        let y = grid.finger(dot.fret, down);
        canvas.disc((x, y), (radius + THICKNESS / 2.0) * step);
        let Some(finger) = dot.finger else {
            return Some(());
        };
        let words = finger.to_string();
        match diagram.fingers {
            DiagramFingers::Hidden => Some(()),
            DiagramFingers::InDot => {
                let size = IN_DOT_SIZE * step;
                let height = self
                    .diagram_letters(&mut Canvas::new(), &words, 0.0, 0.0, size)?
                    .high;
                let before = canvas.dip_color(WHITE);
                self.letters_over(canvas, &words, x, y - height / 2.0, size)?;
                canvas.dip(before);
                Some(())
            }
            DiagramFingers::UnderString => {
                let size = FINGER_SIZE * step;
                let height = self
                    .diagram_letters(&mut Canvas::new(), &words, 0.0, 0.0, size)?
                    .high;
                let base = grid.bottom() - FINGER_GAP * step - height;
                self.letters_over(canvas, &words, x, base, size)
            }
        }
    }

    /// Letters with their middle at `x`, on a line at `base`
    fn letters_over(
        &self,
        canvas: &mut Canvas,
        words: &str,
        x: f32,
        base: f32,
        size: f32,
    ) -> Option<()> {
        let width = self
            .diagram_letters(&mut Canvas::new(), words, 0.0, 0.0, size)?
            .right;
        self.diagram_letters(canvas, words, x - width / 2.0, base, size)?;
        Some(())
    }

    fn diagram_letters(
        &self,
        canvas: &mut Canvas,
        words: &str,
        x: f32,
        base: f32,
        size: f32,
    ) -> Option<TextBox> {
        sized_text(canvas, self.fonts.text.as_ref(), words, x, base, size, 1.0)
    }
}

/// How far a finger is into its fret, and the radius of its dot
const fn finger_place(diagram: &FretDiagram) -> (f32, f32) {
    match diagram.fingers {
        DiagramFingers::InDot => (NUMBERED_DOWN, NUMBERED_RADIUS),
        DiagramFingers::Hidden | DiagramFingers::UnderString => (DOT_DOWN, DOT_RADIUS),
    }
}

/// An arch from the middle of one dot to that of another
fn draw_barre(canvas: &mut Canvas, grid: Grid, barre: &Barre, down: f32) {
    let step = grid.step;
    let y = grid.finger(barre.fret, down);
    let (left, right) = (grid.string(barre.from), grid.string(barre.to));
    let inset = (right - left + step) * BARRE_THICKNESS;
    let (from, to) = (left + inset, right - inset);
    let high = y + BARRE_HEIGHT * step;
    let low = high - BARRE_THICKNESS * step;
    let path = format!(
        "M {left} {y} C {from} {low} {to} {low} {right} {y} \
         C {to} {high} {from} {high} {left} {y} Z"
    );
    // A curve goes three quarters of the way to what pulls it
    let top = y + 0.75 * BARRE_HEIGHT * step;
    canvas.round_shape(&[(left, y), (right, top)], &path, BARRE_THICKNESS * step);
}
