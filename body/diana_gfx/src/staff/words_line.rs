//! Words with a dashed line up to the note that ends it, such as rit. - - -

use diana_music::{Event, LineLook, LineStyle, Side, Sign, TextPart};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::size::{hundredth_scale, scale_of};
use super::text::{TextBox, TextSpace, text};
use crate::Engraver;

/// All in staff spaces: between them and what is next to them
const CLEARANCE: f32 = 0.5;
/// How far a tall letter reaches over the line it stands on, and a p under it
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;
/// The same for a line alone, and for words centered on their line or not in plain letters
const LEAST_REACH: f32 = 0.3;
const DASH_HEIGHT: f32 = 0.05;
const WORDS_GAP: f32 = 0.6;
/// The same in front of a line without gaps
const SOLID_GAP: f32 = 0.2;
const THICKNESS: f32 = 0.11;
/// How far they reach out in front of the first note, when they come from the system before
const FROM_BEFORE: f32 = 1.2;
/// How far they stay away from the end of the system, when they go on in the next one
const BEFORE_END: f32 = 0.4;

/// The words that start at an event, and the side they are on
#[derive(Clone)]
pub(super) struct WordsLine {
    words: String,
    /// What is written in place of their letters; empty when those are used
    text: Vec<TextPart>,
    side: Side,
    style: LineStyle,
    look: LineLook,
    scale: f32,
}

impl WordsLine {
    pub(super) fn of(event: &Event) -> Option<WordsLine> {
        event.words_with_line().map(|words| WordsLine {
            words: words.to_string(),
            text: event.words_line_text().to_vec(),
            side: event.side(Sign::WordsLine).unwrap_or(Side::Above),
            style: event.words_line_style(),
            look: event.words_line_look(),
            scale: scale_of(event),
        })
    }
}

#[derive(Clone)]
pub(super) struct OpenText {
    line: WordsLine,
    staff: usize,
}

struct Part {
    open: OpenText,
    left: f32,
    right: f32,
}

impl Engraver {
    /// Draws the words with a line over these events, which are those of one voice in the system,
    /// beyond all that is in the `room` of their staff, and adds them to it; `open` are those that
    /// come from the system before, and `end` is where the system ends; returns those whose line
    /// goes on in the next system
    pub(super) fn words_lines(
        &self,
        canvas: &mut Canvas,
        system: &System,
        events: &[EventBox],
        room: &mut [Vec<ChangeBox>],
        open: Option<OpenText>,
        end: f32,
    ) -> Option<Option<OpenText>> {
        let space = system.lines.space;
        if events.is_empty() {
            return Some(open);
        }
        let mut parts: Vec<Part> = Vec::new();
        let mut open = open;
        let mut left = events[0].left - FROM_BEFORE * space;
        for event in events {
            if event.ends_words_line
                && let Some(open) = open.take()
            {
                let middle = (event.head_left + event.head_right) / 2.0;
                let right = middle - hundredths(open.line.look.end_padding) * space;
                parts.push(Part { open, left, right });
            }
            if let Some(line) = &event.words_line {
                open = Some(OpenText {
                    line: line.clone(),
                    staff: event.staff,
                });
                left = event.start + hundredths(line.look.start_padding) * space;
            }
        }
        if let Some(open) = &open {
            parts.push(Part {
                open: open.clone(),
                left,
                right: end - BEFORE_END * space,
            });
        }
        for part in parts {
            let staff = part.open.staff;
            let taken = self.words_line(canvas, system, &part, &room[staff])?;
            room[staff].push(taken);
        }
        Some(open)
    }

    fn words_line(
        &self,
        canvas: &mut Canvas,
        system: &System,
        part: &Part,
        room: &[ChangeBox],
    ) -> Option<ChangeBox> {
        let space = system.lines.space;
        let line = &part.open.line;
        let size = self.line_words(&mut Canvas::new(), line, part.left, 0.0, space)?;
        let has_words = !line.words.is_empty() || !line.text.is_empty();
        let lift = if !has_words {
            0.0
        } else if line.look.is_centered {
            -(size.low + size.high) / 2.0
        } else {
            -DASH_HEIGHT * space
        };
        let is_plain = !line.words.is_empty() && !line.look.is_centered;
        let least_up = if is_plain { ASCENT } else { LEAST_REACH };
        let least_down = if is_plain { DESCENT } else { LEAST_REACH };
        let right = part.right.max(size.right);
        let up = (size.high + lift).max(least_up * space);
        let down = (-size.low - lift).max(least_down * space);

        let bottom_line = system.staves[part.open.staff];
        let top_line = system.top_line(part.open.staff);
        let padding = line
            .look
            .staff_padding
            .map(|padding| padding as f32 / 100.0 * space);
        let middle = match line.side {
            Side::Above => {
                let edge = highest(&[], room, part.left, right).max(top_line);
                let least = padding.map_or(edge, |padding| top_line + padding);
                (edge + CLEARANCE * space + down).max(least)
            }
            Side::Below => {
                let edge = lowest(&[], room, part.left, right).min(bottom_line);
                let most = padding.map_or(edge, |padding| bottom_line - padding);
                (edge - CLEARANCE * space - up).min(most)
            }
        };
        self.line_words(canvas, line, part.left, middle + lift, space)?;
        let solid_from = part
            .left
            .max(size.right + gap_after(has_words, SOLID_GAP) * space);
        if line.style == LineStyle::Solid && part.right > solid_from {
            canvas.line(solid_from, part.right, middle, THICKNESS * space);
        }
        if line.style == LineStyle::Dashed {
            let from = part
                .left
                .max(size.right + gap_after(has_words, WORDS_GAP) * space);
            dashes(canvas, line.look, from, part.right, middle, space);
        }
        Some(ChangeBox {
            left: part.left,
            right,
            low: middle - down,
            high: middle + up,
        })
    }

    /// Draws the words of a line from `x`, standing at `base`
    fn line_words(
        &self,
        canvas: &mut Canvas,
        line: &WordsLine,
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        let letters = line.scale * hundredth_scale(line.look.size) * space;
        if line.text.is_empty() {
            let font = self.fonts.italic_text.as_ref();
            return text(canvas, font, &line.words, x, base, letters);
        }
        let measure = TextSpace {
            staff_space: space,
            ..TextSpace::new(letters)
        };
        self.parts(canvas, &line.text, x, base, measure)
    }
}

fn hundredths(number: i32) -> f32 {
    number as f32 / 100.0
}

/// A line without words has no gap in front of it
const fn gap_after(has_words: bool, gap: f32) -> f32 {
    if has_words { gap } else { 0.0 }
}

/// Draws the dashes of a line, closer together or farther apart than the look says, so that the
/// last one ends the line
fn dashes(canvas: &mut Canvas, look: LineLook, from: f32, to: f32, middle: f32, space: f32) {
    let period = hundredths(look.period) * space;
    let fraction = look.fraction as f32 / 100.0;
    let length = to - from;
    if period <= 0.0 || length <= 0.0 || length < fraction * period {
        return;
    }
    let count = (length / period - fraction).round().max(0.0);
    if count + fraction <= 0.0 {
        return;
    }
    let step = length / (count + fraction);
    // One without any length is a dot
    let dash = (fraction * step).max(THICKNESS * space);
    for index in 0..=count as usize {
        let x = from + index as f32 * step;
        canvas.line(x, x + dash, middle, THICKNESS * space);
    }
}
