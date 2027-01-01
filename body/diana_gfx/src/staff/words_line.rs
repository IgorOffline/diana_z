//! Words with a dashed line up to the note that ends it, such as rit. - - -

use diana_music::{Event, LineStyle, Side, Sign};

use super::System;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::size::scale_of;
use super::text::text;
use crate::Engraver;

/// All in staff spaces: between them and what is next to them
const CLEARANCE: f32 = 0.5;
/// How far a tall letter reaches over the line it stands on, and a p under it
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;
const DASH_HEIGHT: f32 = 0.05;
const DASH: f32 = 0.6;
/// From one dash to the next, at most: they are spread out so that the last one ends the line
const DASH_GAP: f32 = 2.4;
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
    side: Side,
    style: LineStyle,
    scale: f32,
}

impl WordsLine {
    pub(super) fn of(event: &Event) -> Option<WordsLine> {
        event.words_with_line().map(|words| WordsLine {
            words: words.to_string(),
            side: event.side(Sign::WordsLine).unwrap_or(Side::Above),
            style: event.words_line_style(),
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
                parts.push(Part {
                    open,
                    left,
                    right: event.right,
                });
            }
            if let Some(line) = &event.words_line {
                open = Some(OpenText {
                    line: line.clone(),
                    staff: event.staff,
                });
                left = event.start;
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
        let font = self.fonts.italic_text.as_ref();
        let line = &part.open.line;
        let letters = line.scale * space;
        let size = text(
            &mut Canvas::new(),
            font,
            &line.words,
            part.left,
            0.0,
            letters,
        )?;
        let right = part.right.max(size.right);
        let ascent = size.high.max(ASCENT * space);
        let descent = (-size.low).max(DESCENT * space);

        let bottom_line = system.staves[part.open.staff];
        let base = match line.side {
            Side::Above => {
                let top_line = system.top_line(part.open.staff);
                let edge = highest(&[], room, part.left, right).max(top_line);
                edge + CLEARANCE * space + descent
            }
            Side::Below => {
                let edge = lowest(&[], room, part.left, right).min(bottom_line);
                edge - CLEARANCE * space - ascent
            }
        };
        text(canvas, font, &line.words, part.left, base, letters)?;
        let middle = base + DASH_HEIGHT * space;
        let solid_from = size.right + SOLID_GAP * space;
        if line.style == LineStyle::Solid && part.right > solid_from {
            canvas.line(solid_from, part.right, middle, THICKNESS * space);
        }
        let from = size.right + WORDS_GAP * space;
        let dash = DASH * space;
        if line.style == LineStyle::Dashed && part.right >= from + dash {
            let run = part.right - from - dash;
            let gaps = (run / ((DASH + DASH_GAP) * space)).ceil();
            let step = if gaps > 0.0 { run / gaps } else { 0.0 };
            for index in 0..=gaps as usize {
                let x = from + index as f32 * step;
                canvas.line(x, x + dash, middle, THICKNESS * space);
            }
        }
        Some(ChangeBox {
            left: part.left,
            right,
            low: base - descent,
            high: base + ascent,
        })
    }
}
