//! Figured bass, such as 6 over 4, in rows under all else that is at a staff, or over it

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{Accidental, Figure, FigureLine, FigureSign, Score};

use super::canvas::Canvas;
use super::chord_name::accidental_glyph;
use super::event_box::ChangeBox;
use super::line::LineGroup;
use super::part::Part;
use super::system::System;
use super::text::sized_text;
use crate::{Engraver, smufl};

/// All in staff spaces: between the figures and all that is at the staff they are under, or over
const CLEARANCE_UNDER: f32 = 0.5;
const CLEARANCE_OVER: f32 = 1.4;
/// The size of the letters that the numbers are made of, and how wide and high one of them is then
const LETTER_SIZE: f32 = 1.58;
const DIGIT_WIDTH: f32 = 0.92;
const DIGIT_HEIGHT: f32 = 1.12;
/// Words are in place of a number
const WORD_SIZE: f32 = 2.0;
/// From a row to the next one, at least, and between words and the row over or under them
const ROW: f32 = 1.5;
const ROW_GAP: f32 = 0.1;
const ACCIDENTAL_SCALE: f32 = 0.55;
/// Between a number and what is in front of it
const GAP: f32 = 0.1;
/// Between a stack and the next one
const STACK_GAP: f32 = 0.4;
const PLUS_SIZE: f32 = 0.5;
const STROKE: f32 = 0.13;
/// How far a slash reaches out of its number on each side, and where it starts and ends
const SLASH_REACH: f32 = 0.17;
const SLASH_LOW: f32 = 0.33;
const SLASH_HIGH: f32 = 0.79;
/// A bracket around a stack, or a part of it
const BRACKET_LEFT: f32 = 0.3;
const BRACKET_RIGHT: f32 = 0.4;
const BRACKET_EDGE: f32 = 0.25;
/// Around only an accidental, a bracket is this far from it, and this much higher than a number
const SMALL_BRACKET_GAP: f32 = 0.25;
const SMALL_BRACKET_EDGE: f32 = 0.15;
const SMALL_BRACKET_REACH: f32 = 0.2;
/// Between a figure and the line after it, and how far that goes on after the last figure
const LINE_GAP: f32 = 0.1;
const LINE_REACH: f32 = 0.2;
const LINE_BEFORE: f32 = 0.6;

/// The figured bass at one staff
#[derive(Clone)]
pub(super) struct FigureRows {
    is_under: bool,
    /// Those that come at each tick, as they are written; a silence has none and is left out
    stacks: BTreeMap<u32, Vec<Row>>,
}

/// One figure of a stack
#[derive(Clone)]
struct Row {
    figure: Figure,
    /// Which row it is in, from 0 for the one at the top; None until that is known
    place: Option<usize>,
    /// Whether the line of the one before it goes on to here, in place of the figure
    has_line_before: bool,
    has_line_after: bool,
}

/// Where the figures of a tick are in this system
#[derive(Clone, Copy)]
pub(super) struct FigureColumn {
    tick: u32,
    x: f32,
}

/// How far something reaches
#[derive(Clone, Copy)]
struct Reach {
    left: f32,
    right: f32,
    low: f32,
    high: f32,
}

/// Where a row is, counted from the line that the top one stands on
#[derive(Clone, Copy)]
struct RowHeight {
    base: f32,
    low: f32,
    high: f32,
}

impl Reach {
    /// That of a number of one digit
    fn digit(x: f32, base: f32, space: f32) -> Reach {
        Reach {
            left: x,
            right: x + DIGIT_WIDTH * space,
            low: base,
            high: base + DIGIT_HEIGHT * space,
        }
    }
}

impl FigureRows {
    /// The figures of this line, which starts at the tick `start`
    fn of(line: &FigureLine, start: u32) -> FigureRows {
        let mut stacks: BTreeMap<u32, Vec<Row>> = BTreeMap::new();
        let mut tick = start;
        // Those right before, which a silence takes away
        let mut before: Option<u32> = None;
        for stack in &line.stacks {
            let mut rows: Vec<Row> = Vec::new();
            for figure in &stack.figures {
                rows.push(Row {
                    figure: figure.clone(),
                    place: None,
                    has_line_before: false,
                    has_line_after: false,
                });
            }
            if stack.has_lines
                && let Some(before) = before.and_then(|before| stacks.get_mut(&before))
            {
                go_on(before, &mut rows);
            }
            fill_places(&mut rows);
            before = None;
            if !rows.is_empty() {
                stacks.insert(tick, rows);
                before = Some(tick);
            }
            tick += stack.length.ticks();
        }
        FigureRows {
            is_under: line.is_under,
            stacks,
        }
    }
}

/// Those that are in the stack before too go on as a line, each in the row that it has there, also
/// when it is written in another place now
fn go_on(before: &mut [Row], rows: &mut [Row]) {
    for row in rows {
        if row.figure.is_written_again {
            continue;
        }
        // Of two that are the same, the upper one goes on first
        let old = before
            .iter_mut()
            .filter(|old| !old.has_line_after && old.figure.is_like(&row.figure))
            .min_by_key(|old| old.place);
        if let Some(old) = old {
            old.has_line_after = true;
            row.has_line_before = true;
            row.place = old.place;
        }
    }
}

/// All others take the rows that are free, from the top down
fn fill_places(rows: &mut [Row]) {
    let mut taken: BTreeSet<usize> = BTreeSet::new();
    for row in rows.iter() {
        taken.extend(row.place);
    }
    let mut free = 0;
    for row in rows {
        if row.place.is_none() {
            while taken.contains(&free) {
                free += 1;
            }
            row.place = Some(free);
            free += 1;
        }
    }
}

/// The figured bass at the staff at this place, in music that starts at the tick `start`
pub(super) fn figure_rows(score: &Score, staff: usize, start: u32) -> Vec<FigureRows> {
    let mut rows: Vec<FigureRows> = Vec::new();
    for line in &score.figure_lines {
        if line.staff == staff {
            rows.push(FigureRows::of(line, start));
        }
    }
    rows
}

impl FigureRows {
    /// What is in the row at this place then; None when nothing is
    fn row(&self, tick: u32, place: usize) -> Option<&Row> {
        self.stacks
            .get(&tick)?
            .iter()
            .find(|row| row.place == Some(place))
    }
}

impl Part {
    /// Every tick from `start` up to `end` that has figures
    pub(super) fn figure_ticks(&self, start: u32, end: u32) -> Vec<u32> {
        let mut ticks: Vec<u32> = Vec::new();
        for rows in &self.figure_rows {
            for (&tick, _) in rows.stacks.range(start..end) {
                ticks.push(tick);
            }
        }
        ticks
    }

    /// Tells it that what comes at this tick is at `x` in this system
    pub(super) fn place_figures(&mut self, tick: u32, x: f32) {
        if !self.figure_ticks(tick, tick + 1).is_empty() {
            self.figure_columns.push(FigureColumn { tick, x });
        }
    }
}

impl Engraver {
    /// How far the figures at this tick reach to the left and to the right of their column, with
    /// room for the next ones; None when the font has no such glyph
    pub(super) fn figure_room(
        &self,
        lines: LineGroup,
        part: &Part,
        tick: u32,
    ) -> Option<(f32, f32)> {
        let space = lines.space;
        let mut unseen = Canvas::new();
        let (mut left, mut right) = (0.0_f32, 0.0_f32);
        for each in &part.figure_rows {
            for row in each.stacks.get(&tick).into_iter().flatten() {
                let reach = self.figure(&mut unseen, lines, row, 0.0, 0.0)?;
                left = left.min(reach.left);
                right = right.max(reach.right + STACK_GAP * space);
                if row.figure.starts_bracket || row.figure.ends_bracket {
                    left = left.min(-BRACKET_LEFT * space);
                    right = right.max(reach.right + (BRACKET_RIGHT + STACK_GAP) * space);
                }
            }
        }
        Some((-left, right))
    }

    /// Draws the figured bass of the staff at this place, under or over all that is there in this
    /// system, from `music_left`, where its notes start, up to `end`, and adds its room to `room`
    pub(super) fn figures(
        &self,
        canvas: &mut Canvas,
        system: &System,
        (staff, part): (usize, &Part),
        room: &mut Vec<ChangeBox>,
        (music_left, end): (f32, f32),
    ) -> Option<()> {
        let lines = system.lines_of(staff);
        let space = lines.space;
        // The last of those over the staff is nearest to it, and so is the first under it
        let over = part.figure_rows.iter().rev().filter(|rows| !rows.is_under);
        let under = part.figure_rows.iter().filter(|rows| rows.is_under);
        for rows in over.chain(under) {
            let heights = self.row_heights(lines, rows, &part.figure_columns)?;
            let (Some(first), Some(last)) = (heights.first(), heights.last()) else {
                continue;
            };
            let (low, high) = part.reach(lines, system.staves[staff], room, end);
            // The line that the row at the top stands on
            let top = if rows.is_under {
                low - CLEARANCE_UNDER * space - first.high
            } else {
                high + CLEARANCE_OVER * space - last.low
            };
            for &FigureColumn { tick, x } in &part.figure_columns {
                if let Some(stack) = rows.stacks.get(&tick) {
                    self.stack(canvas, lines, stack, x, (top, &heights))?;
                }
            }
            for (index, height) in heights.iter().enumerate() {
                let y = top + height.base + DIGIT_HEIGHT / 2.0 * space;
                self.lines_of_row(canvas, lines, part, (rows, index), y, (music_left, end))?;
            }
            room.push(ChangeBox {
                left: 0.0,
                right: end,
                low: top + last.low,
                high: top + first.high,
            });
        }
        Some(())
    }

    /// Where each row of the figures in these columns is, from the top down
    fn row_heights(
        &self,
        lines: LineGroup,
        rows: &FigureRows,
        columns: &[FigureColumn],
    ) -> Option<Vec<RowHeight>> {
        let space = lines.space;
        let mut unseen = Canvas::new();
        // How far each reaches under and over the line it stands on
        let mut reaches: Vec<(f32, f32)> = Vec::new();
        for column in columns {
            let Some(stack) = rows.stacks.get(&column.tick) else {
                continue;
            };
            for row in stack {
                let Some(index) = row.place else {
                    continue;
                };
                if index >= reaches.len() {
                    reaches.resize(index + 1, (0.0, DIGIT_HEIGHT * space));
                }
                // Only words need more room than numbers
                if !row.figure.words.is_empty() {
                    let reach = self.figure(&mut unseen, lines, row, 0.0, 0.0)?;
                    reaches[index].0 = reaches[index].0.min(reach.low);
                    reaches[index].1 = reaches[index].1.max(reach.high);
                }
            }
        }
        let mut heights: Vec<RowHeight> = Vec::new();
        for (low, high) in reaches {
            let base = match heights.last() {
                Some(over) => (over.base - ROW * space).min(over.low - ROW_GAP * space - high),
                None => 0.0,
            };
            heights.push(RowHeight {
                base,
                low: base + low,
                high: base + high,
            });
        }
        Some(heights)
    }

    /// Draws the figures of one column with their brackets
    fn stack(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        stack: &[Row],
        x: f32,
        (top, heights): (f32, &[RowHeight]),
    ) -> Option<()> {
        let space = lines.space;
        let mut bracket: Option<Reach> = None;
        for row in stack {
            let height = heights.get(row.place?)?;
            let reach = self.figure(canvas, lines, row, x, top + height.base)?;
            if row.figure.starts_bracket {
                bracket = Some(reach);
            }
            if let Some(open) = &mut bracket {
                open.left = open.left.min(reach.left);
                open.right = open.right.max(reach.right);
                open.low = open.low.min(reach.low);
                open.high = open.high.max(reach.high);
            }
            if row.figure.ends_bracket
                && let Some(reach) = bracket.take()
            {
                let around = Reach {
                    left: reach.left - BRACKET_LEFT * space,
                    right: reach.right + BRACKET_RIGHT * space,
                    ..reach
                };
                brackets(canvas, around, BRACKET_EDGE * space, lines.thickness);
            }
        }
        Some(())
    }

    /// Draws a figure from `x` on, or only the room of one that is a line there
    fn figure(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        row: &Row,
        x: f32,
        base: f32,
    ) -> Option<Reach> {
        let space = lines.space;
        let figure = &row.figure;
        let mut reach = Reach::digit(x, base, space);
        if row.has_line_before {
            return Some(reach);
        }
        let font = self.fonts.bold_text.as_ref();
        if !figure.words.is_empty() {
            let font = self.fonts.text.as_ref();
            let words = sized_text(canvas, font, &figure.words, x, base, space, WORD_SIZE)?;
            reach.right = words.right;
            reach.low = reach.low.min(words.low);
            reach.high = reach.high.max(words.high);
            return Some(reach);
        }
        let middle = x + DIGIT_WIDTH / 2.0 * space;
        if let Some(number) = figure.number {
            let digits = number.to_string();
            let width = digits.len() as f32 * DIGIT_WIDTH * space;
            // One with several digits has its middle where that of the others is
            reach.left = middle - width / 2.0;
            reach.right = middle + width / 2.0;
            sized_text(canvas, font, &digits, reach.left, base, space, LETTER_SIZE)?;
        }
        if let Some(accidental) = figure.accidental {
            let width = self.figure_accidental_width(lines, figure, accidental)?;
            let left = if figure.number.is_some() {
                reach.left - GAP * space - width
            } else {
                middle - width / 2.0
            };
            self.figure_accidental(canvas, lines, figure, accidental, (left, base))?;
            reach.left = reach.left.min(left);
            reach.right = reach.right.max(left + width);
        }
        match figure.sign {
            None => {}
            Some(FigureSign::Plus) => {
                let size = PLUS_SIZE * space;
                let center = reach.left - size / 2.0;
                plus(
                    canvas,
                    center,
                    base + DIGIT_HEIGHT / 2.0 * space,
                    size,
                    space,
                );
                reach.left -= size;
            }
            Some(sign) => {
                let digits = figure.number.unwrap_or_default().to_string();
                let right = middle + digits.len() as f32 * DIGIT_WIDTH / 2.0 * space;
                let left = 2.0 * middle - right;
                let (from, to) = stroke(sign, figure.number, (right - left) / space);
                canvas.slide(
                    (left + from.0 * space, base + from.1 * space),
                    (left + to.0 * space, base + to.1 * space),
                    STROKE * space,
                );
                reach.left = reach.left.min(left + from.0 * space);
                reach.right = reach.right.max(left + to.0 * space);
            }
        }
        Some(reach)
    }

    /// How wide the accidental of a figure is, with the brackets that are only around it
    fn figure_accidental_width(
        &self,
        lines: LineGroup,
        figure: &Figure,
        accidental: Accidental,
    ) -> Option<f32> {
        let width = ACCIDENTAL_SCALE * self.width(figure_accidental(accidental))?;
        Some(if figure.has_bracketed_accidental {
            width + 2.0 * SMALL_BRACKET_GAP * lines.space
        } else {
            width
        })
    }

    /// Draws that accidental from `left` on
    fn figure_accidental(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        figure: &Figure,
        accidental: Accidental,
        (left, base): (f32, f32),
    ) -> Option<()> {
        let space = lines.space;
        let glyph = figure_accidental(accidental);
        let bounds = self.outline(glyph)?.bounds;
        // Its middle is as high as that of a number
        let middle = ACCIDENTAL_SCALE * (bounds.y_min + bounds.y_max) / 2.0;
        let y = base + DIGIT_HEIGHT / 2.0 * space - middle;
        let mut x = left;
        if figure.has_bracketed_accidental {
            x += SMALL_BRACKET_GAP * space;
        }
        let width = canvas.scaled_glyph(self, glyph, x, y, ACCIDENTAL_SCALE)?;
        if figure.has_bracketed_accidental {
            let around = Reach {
                left,
                right: x + width + SMALL_BRACKET_GAP * space,
                low: base - SMALL_BRACKET_REACH * space,
                high: base + (DIGIT_HEIGHT + SMALL_BRACKET_REACH) * space,
            };
            let edge = SMALL_BRACKET_EDGE * space;
            brackets(canvas, around, edge, lines.thickness);
        }
        Some(())
    }

    /// Draws the lines of the row at this place, at the height `y`: each goes from a figure to the
    /// last one that is the same, also from the system before or into the next one
    fn lines_of_row(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        part: &Part,
        (rows, index): (&FigureRows, usize),
        y: f32,
        (music_left, end): (f32, f32),
    ) -> Option<()> {
        let space = lines.space;
        // One that goes on from the system before starts a little to the left of the notes
        let from_before = music_left - LINE_BEFORE * space;
        let mut open: Option<f32> = None;
        for &FigureColumn { tick, x } in &part.figure_columns {
            let Some(row) = rows.row(tick, index) else {
                continue;
            };
            if row.has_line_before && !row.has_line_after {
                let right = x + (DIGIT_WIDTH + LINE_REACH) * space;
                canvas.line(
                    open.take().unwrap_or(from_before),
                    right,
                    y,
                    lines.thickness,
                );
            } else if row.has_line_before {
                open = Some(open.unwrap_or(from_before));
            } else if row.has_line_after {
                let reach = self.figure(&mut Canvas::new(), lines, row, x, 0.0)?;
                open = Some(reach.right + LINE_GAP * space);
            }
        }
        if let Some(from) = open {
            canvas.line(from, end - LINE_GAP * space, y, lines.thickness);
        }
        Some(())
    }
}

/// Where a line through a number of this width starts and ends, from its left bottom corner, in
/// staff spaces
fn stroke(sign: FigureSign, number: Option<u32>, width: f32) -> ((f32, f32), (f32, f32)) {
    let (left, right) = (-SLASH_REACH, width + SLASH_REACH);
    match (sign, number) {
        (FigureSign::Backslash, Some(6)) => ((0.34, 1.4), (0.98, 0.72)),
        (FigureSign::Backslash, Some(7)) => ((0.16, 0.3), (0.62, 1.55)),
        (FigureSign::Backslash, Some(9)) => ((-0.06, 0.42), (0.58, -0.26)),
        (FigureSign::Backslash, _) => ((left, SLASH_HIGH), (right, SLASH_LOW)),
        (FigureSign::Slash | FigureSign::Plus, _) => ((left, SLASH_LOW), (right, SLASH_HIGH)),
    }
}

/// A plus around this center
fn plus(canvas: &mut Canvas, x: f32, y: f32, size: f32, space: f32) {
    let half = size / 2.0 - GAP / 2.0 * space;
    let thickness = STROKE * space;
    canvas.rect(x - half, y - thickness / 2.0, 2.0 * half, thickness);
    canvas.rect(x - thickness / 2.0, y - half, thickness, 2.0 * half);
}

/// A bracket on each side of this
fn brackets(canvas: &mut Canvas, around: Reach, edge: f32, thickness: f32) {
    for (x, inner) in [(around.left, edge), (around.right, -edge)] {
        canvas.rect(
            x - thickness / 2.0,
            around.low,
            thickness,
            around.high - around.low,
        );
        for y in [around.low, around.high] {
            canvas.line(x.min(x + inner), x.max(x + inner), y, thickness);
        }
    }
}

/// Unlike in a chord name, a natural is drawn too
fn figure_accidental(accidental: Accidental) -> char {
    accidental_glyph(accidental).unwrap_or(smufl::NATURAL)
}
