//! The pages that a score is divided into: how many bars fit on a line, how far they are spread out
//! to fill it, and the paper around them

use diana_music::{Event, Score};
use diana_rastral_spi::Rastral;

use super::canvas::Canvas;
use super::heading::NameColumn;
use super::system::STAFF_DISTANCE;
use super::{PX_PER_MM, Part, Staff, System};
use crate::Engraver;

/// How many times, at most, a line is drawn again to make it as wide as the page
const MOST_TRIES: usize = 6;
/// How far from the margin a line may still end, in staff spaces
const TOLERANCE: f32 = 0.05;
/// Notes are never nearer to each other than this part of the usual room between them
const LEAST_STRETCH: f32 = 0.3;
/// The first guess of the stretch is this much more than the line has to grow, as the notes
/// themselves do not grow and the room between them has to make up for that
const FIRST_GUESS: f32 = 1.1;

/// The size of a page, and how much of it stays empty
#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Paper {
    pub width_mm: f32,
    pub height_mm: f32,
    /// On the left and on the right
    pub side_margin_mm: f32,
    /// At the top and at the bottom
    pub end_margin_mm: f32,
}

impl Paper {
    pub const A4: Paper = Paper {
        width_mm: 210.0,
        height_mm: 297.0,
        side_margin_mm: 15.0,
        end_margin_mm: 10.0,
    };

    /// Paper of the size of a window, where nothing has to stay empty for a printer
    fn of_window(width_px: f32, height_px: f32) -> Paper {
        Paper {
            width_mm: width_px / PX_PER_MM,
            height_mm: height_px / PX_PER_MM,
            side_margin_mm: 8.0,
            end_margin_mm: 5.0,
        }
    }

    /// The usual size in the United States
    pub const LETTER: Paper = Paper {
        width_mm: 215.9,
        height_mm: 279.4,
        side_margin_mm: 15.0,
        end_margin_mm: 10.0,
    };
}

/// A page in font units, as everything on it is drawn
pub(super) struct Page {
    paper: Paper,
    mm_per_unit: f32,
    /// Between the margins
    pub(super) width: f32,
    pub(super) height: f32,
}

impl Page {
    /// None when the margins leave no room
    pub(super) fn new(paper: Paper, mm_per_unit: f32) -> Option<Page> {
        let width = (paper.width_mm - 2.0 * paper.side_margin_mm) / mm_per_unit;
        let height = (paper.height_mm - 2.0 * paper.end_margin_mm) / mm_per_unit;
        if width <= 0.0 || height <= 0.0 {
            return None;
        }
        Some(Page {
            paper,
            mm_per_unit,
            width,
            height,
        })
    }

    /// The whole page, where what is on the canvas starts at the top margin, and its music at the
    /// tick `start`
    pub(super) fn sheet(&self, canvas: &Canvas, start: u32) -> Staff {
        let side = self.paper.side_margin_mm / self.mm_per_unit;
        let end = self.paper.end_margin_mm / self.mm_per_unit;
        Staff {
            svg: canvas.svg_of(
                -side,
                canvas.top() + end,
                self.paper.width_mm / self.mm_per_unit,
                self.paper.height_mm / self.mm_per_unit,
            ),
            width_px: self.paper.width_mm * PX_PER_MM,
            height_px: self.paper.height_mm * PX_PER_MM,
            start,
        }
    }
}

impl Engraver {
    /// The score for a window of this size: a single drawing, as `score` makes it, when all of it
    /// fits, and otherwise as many pages as it needs, each as large as the window
    pub fn window_pages(
        &self,
        rastral: &Rastral,
        score: &Score,
        width_px: f32,
        height_px: f32,
    ) -> Option<Vec<Staff>> {
        let whole = self.score(rastral, score)?;
        if whole.width_px <= width_px && whole.height_px <= height_px && !has_page_break(score) {
            return Some(vec![whole]);
        }
        self.pages(rastral, score, Paper::of_window(width_px, height_px))
    }

    /// How much room the names and the braces need in front of this system
    pub(super) fn indent(&self, system: &System, names: &NameColumn) -> Option<f32> {
        let mut trial = system.clone();
        for (index, staff) in trial.staves.iter_mut().enumerate() {
            *staff = -(index as f32) * STAFF_DISTANCE * system.lines.space;
        }
        let mut canvas = Canvas::new();
        let left = self.braces(&mut canvas, &trial)?;
        self.names(&mut canvas, &trial, names, left)?;
        Some(canvas.left_reach())
    }

    /// This system with only as many of its bars as fit in `width`, but at least one, and spread
    /// out to fill it; the last system of the music keeps its own width, unless that is too wide
    ///
    /// `likely` is how many bars may fit, such as those of the system before: the search starts
    /// there
    pub(super) fn fit(
        &self,
        system: &System,
        parts: &[Part],
        width: f32,
        likely: usize,
    ) -> Option<System> {
        let mut fitting = system.with_bars(likely.clamp(1, system.bars.len()));
        let mut natural = self.staves_width(&fitting, parts)?;
        while natural > width && fitting.bars.len() > 1 {
            fitting = system.with_bars(fitting.bars.len() - 1);
            natural = self.staves_width(&fitting, parts)?;
        }
        for count in fitting.bars.len() + 1..=system.bars.len() {
            let longer = system.with_bars(count);
            let longer_width = self.staves_width(&longer, parts)?;
            if longer_width > width {
                break;
            }
            fitting = longer;
            natural = longer_width;
        }
        if !fitting.is_last || natural > width {
            self.stretch(&mut fitting, parts, natural, width)?;
        }
        Some(fitting)
    }

    /// Gives its notes so much more or less room after them that the system is `width` wide;
    /// `natural` is how wide it is with the usual room
    fn stretch(&self, system: &mut System, parts: &[Part], natural: f32, width: f32) -> Option<()> {
        let mut last_stretch = 1.0;
        let mut last_width = natural;
        system.stretch = (width / natural * FIRST_GUESS).max(LEAST_STRETCH);
        for _ in 0..MOST_TRIES {
            let new_width = self.staves_width(system, parts)?;
            if (new_width - width).abs() < TOLERANCE * system.lines.space {
                break;
            }
            // How much wider it gets for each 1 that the stretch grows
            let growth = (new_width - last_width) / (system.stretch - last_stretch);
            if !growth.is_normal() {
                break;
            }
            last_stretch = system.stretch;
            last_width = new_width;
            system.stretch = (last_stretch + (width - new_width) / growth).max(LEAST_STRETCH);
            if system.stretch == last_stretch {
                break;
            }
        }
        Some(())
    }

    /// How wide its staves are with its own stretch
    fn staves_width(&self, system: &System, parts: &[Part]) -> Option<f32> {
        self.system(&mut Canvas::new(), system, &mut parts.to_vec())
    }
}

/// Whether the music asks for a new page anywhere
fn has_page_break(score: &Score) -> bool {
    for staff in &score.staves {
        if asks_for_page(&staff.events) {
            return true;
        }
    }
    false
}

/// Whether one of these events does, or one of the other voices next to them
fn asks_for_page(events: &[Event]) -> bool {
    for event in events {
        if event.has_page_break() {
            return true;
        }
        for voice in event.other_voices() {
            if asks_for_page(voice) {
                return true;
            }
        }
    }
    false
}
