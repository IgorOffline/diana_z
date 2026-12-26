//! The other two pedals of a piano: a Sost. Ped. with a bracket up to where the middle one goes up
//! again, and the words una corda and tre corde for the left one

use diana_music::{Event, Pedal, Side};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, lowest};
use super::line::LineGroup;
use super::outer_mark::{Place, free_place};
use super::text::{TextBox, text};
use crate::Engraver;

/// All in staff spaces: between these signs and the staff or what is above them
const CLEARANCE: f32 = 0.8;
/// Free room at both ends of una corda and tre corde
const SIDE_GAP: f32 = 0.4;
/// Between words and the bracket after them
const GAP: f32 = 0.5;
/// The shortest bracket, which is also how far one from the line before starts in front of a note
const MIN_BRACKET: f32 = 1.2;
/// How far the end of a bracket points up
const HOOK: f32 = 0.8;
/// Half of the width of the peak where the pedal goes up and down again
const HALF_PEAK: f32 = 0.4;
const THICKNESS: f32 = 0.12;

const SOSTENUTO: &str = "Sost. Ped.";
const SOFT: &str = "una corda";
const NOT_SOFT: &str = "tre corde";

/// What a pedal does at an event
#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum PedalMove {
    Down,
    Up,
    /// Up, and at once down again
    Again,
}

impl PedalMove {
    /// None when the pedal does not move there
    pub(super) fn of(event: &Event, pedal: Pedal) -> Option<PedalMove> {
        match (event.lifts_pedal(pedal), event.presses_pedal(pedal)) {
            (true, true) => Some(PedalMove::Again),
            (true, false) => Some(PedalMove::Up),
            (false, true) => Some(PedalMove::Down),
            (false, false) => None,
        }
    }
}

/// How far the sign of the middle pedal reaches to both sides of its column, with the shortest
/// bracket after it
pub(super) struct PedalReach {
    pub(super) left: f32,
    pub(super) right: f32,
}

/// The middle pedal at both ends of a system
pub(super) struct PedalEndPair {
    /// Whether it is down when the system starts
    pub(super) is_down: bool,
    /// Where the system ends
    pub(super) end: f32,
    pub(super) ends_music: bool,
    /// What it does next, in a later system; None when it does nothing
    pub(super) next: Option<PedalMove>,
}

/// What is drawn for the middle pedal in one system
#[derive(Default)]
struct Row {
    /// Where the words start and end
    words: Vec<(f32, f32)>,
    /// The same of the lines of the brackets
    lines: Vec<(f32, f32)>,
    hooks: Vec<f32>,
    /// Where the middles of the peaks are
    peaks: Vec<f32>,
}

/// Each of these gives None when the font does not have one of the letters
impl Engraver {
    /// `width` is that of the head or rest which the words are centered at
    pub(super) fn sostenuto_reach(
        &self,
        lines: LineGroup,
        moves: PedalMove,
        width: f32,
    ) -> Option<PedalReach> {
        let space = lines.space;
        Some(match moves {
            PedalMove::Down => {
                let words = self.pedal_words(lines, SOSTENUTO)?.right;
                PedalReach {
                    left: (words - width) / 2.0,
                    right: (words + width) / 2.0 + (GAP + MIN_BRACKET) * space,
                }
            }
            PedalMove::Up => PedalReach {
                left: 0.0,
                right: GAP * space,
            },
            PedalMove::Again => PedalReach {
                left: 0.0,
                right: (HALF_PEAK + MIN_BRACKET) * space,
            },
        })
    }

    /// The size of the words, as if they started at 0
    fn pedal_words(&self, lines: LineGroup, words: &str) -> Option<TextBox> {
        let font = self.fonts.italic_text.as_ref();
        text(&mut Canvas::new(), font, words, 0.0, 0.0, lines.space)
    }

    /// Draws the words for the left pedal at these events, which are those of one system on the
    /// staff whose bottom line is at `staff`, under all that is there, up to its end at `end`;
    /// adds their room to `changes`
    pub(super) fn soft_pedal(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let space = lines.space;
        let mut drawn: Vec<Place> = Vec::new();
        for event in events {
            let words = match event.soft_pedal {
                Some(PedalMove::Down) => SOFT,
                Some(PedalMove::Up) => NOT_SOFT,
                // It stays soft
                Some(PedalMove::Again) | None => continue,
            };
            let size = self.pedal_words(lines, words)?;
            let centered = event.dynamic_center() - size.right / 2.0;
            let left = centered.min(end - size.right).max(0.0);
            let right = left + size.right;
            let gap = SIDE_GAP * space;
            let above = lowest(events, changes, left - gap, right + gap).min(staff);
            let near = CLEARANCE * space - above;
            // Both words have a d, but no letter under the line they stand on
            let wanted = Place {
                side: Side::Below,
                left,
                right,
                near,
                far: near + size.high,
            };
            let place = free_place(&drawn, lines, wanted);
            let font = self.fonts.italic_text.as_ref();
            text(canvas, font, words, left, -place.far, space)?;
            drawn.push(place);
        }
        for place in drawn {
            changes.push(ChangeBox {
                left: place.left,
                right: place.right,
                low: -place.far,
                high: -place.near,
            });
        }
        Some(())
    }

    /// Draws the signs of the middle pedal the same way, but all at one height; returns
    /// whether it is down when the system ends
    pub(super) fn sostenuto_pedal(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
        ends: PedalEndPair,
    ) -> Option<bool> {
        let space = lines.space;
        let size = self.pedal_words(lines, SOSTENUTO)?;
        let mut row = Row::default();
        // Where the bracket that is open starts
        let mut open: Option<f32> = None;
        if ends.is_down
            && let Some(first) = events.first()
        {
            open = Some(first.start - MIN_BRACKET * space);
        }
        for event in events {
            let Some(moves) = event.sostenuto_pedal else {
                continue;
            };
            let x = event.start;
            match moves {
                // A bracket that is still open has no end, so it is not drawn
                PedalMove::Down => {
                    let left = event.dynamic_center() - size.right / 2.0;
                    let right = left + size.right;
                    row.words.push((left, right));
                    open = Some(right + GAP * space);
                }
                PedalMove::Up => {
                    if let Some(from) = open.take() {
                        row.lines.push((from, x));
                        row.hooks.push(x);
                    }
                }
                PedalMove::Again => {
                    if let Some(from) = open {
                        row.lines.push((from, x - HALF_PEAK * space));
                        row.peaks.push(x);
                    }
                    open = Some(x + HALF_PEAK * space);
                }
            }
        }
        if let Some(from) = open
            && ends.next != Some(PedalMove::Down)
        {
            row.lines.push((from, ends.end));
            if ends.ends_music {
                row.hooks.push(ends.end);
            }
        }
        self.sostenuto_row(canvas, lines, staff, events, changes, &row)?;
        Some(open.is_some())
    }

    fn sostenuto_row(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
        row: &Row,
    ) -> Option<()> {
        let space = lines.space;
        let mut above = staff;
        for &(left, right) in row.words.iter().chain(&row.lines) {
            above = above.min(lowest(events, changes, left, right));
        }
        let size = self.pedal_words(lines, SOSTENUTO)?;
        let y = above - CLEARANCE * space - size.high;
        let hook = HOOK * space;
        let thickness = THICKNESS * space;
        for &(left, right) in &row.words {
            let font = self.fonts.italic_text.as_ref();
            text(canvas, font, SOSTENUTO, left, y, space)?;
            changes.push(ChangeBox {
                left,
                right,
                low: y + size.low,
                high: y + size.high,
            });
        }
        for &(left, right) in &row.lines {
            canvas.line(left, right, y, thickness);
            changes.push(ChangeBox {
                left,
                right,
                low: y,
                high: y + hook,
            });
        }
        for &x in &row.hooks {
            canvas.rect(x - thickness, y, thickness, hook);
        }
        for &x in &row.peaks {
            let half = HALF_PEAK * space;
            canvas.slide((x - half, y), (x, y + hook), thickness);
            canvas.slide((x, y + hook), (x + half, y), thickness);
        }
        Some(())
    }
}
