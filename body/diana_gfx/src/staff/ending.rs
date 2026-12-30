//! The brackets over the endings of a repeat, with the passes that each one is for

use std::collections::BTreeMap;

use diana_music::Ending;

use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::{Part, System, THICK_BARLINE};
use crate::{Engraver, smufl};

/// All in staff spaces: how far the hooks go down, and between them and what is under them
const HOOK: f32 = 2.0;
const CLEARANCE: f32 = 0.5;
const STAFF_CLEARANCE: f32 = 1.0;
const THICKNESS: f32 = 0.16;
/// From the hook and the line to the number
const NUMBER_LEFT: f32 = 0.7;
const NUMBER_UNDER: f32 = 0.4;
const DIGIT_GAP: f32 = 0.08;
/// The dot after a number is this much smaller than the font has it
const DOT_SCALE: f32 = 0.5;
const NUMBER_GAP: f32 = 0.6;

/// Where an ending is, in ticks
#[derive(Clone)]
pub(super) struct EndingSpan {
    pub(super) ending: Ending,
    pub(super) start: u32,
    pub(super) end: u32,
    pub(super) depth: usize,
}

/// Where something is from left to right; a barline has some width, and the start of a note none
#[derive(Clone, Copy)]
pub(super) struct Edge {
    pub(super) left: f32,
    pub(super) right: f32,
}

/// Every ending in these parts by its first tick: whichever staff one is in, it is for all of them
pub(super) fn endings(parts: &[Part]) -> BTreeMap<u32, EndingSpan> {
    let mut endings: BTreeMap<u32, EndingSpan> = BTreeMap::new();
    for part in parts {
        let mut open: Vec<EndingSpan> = Vec::new();
        for (&tick, placed) in &part.voices[0].placed.events {
            if placed.event.is_by_segno() {
                continue;
            }
            let end = tick + placed.event.ticks();
            if let Some(ending) = placed.event.ending() {
                open.push(EndingSpan {
                    ending: ending.clone(),
                    start: tick,
                    end,
                    depth: open.len(),
                });
            }
            for _ in 0..placed.event.ending_ends() {
                if let Some(mut span) = open.pop() {
                    span.end = end;
                    endings.insert(span.start, span);
                }
            }
        }
    }
    endings
}

/// The part of a bracket that is in one system
struct Bracket {
    left: f32,
    right: f32,
    /// The passes it is for; None when it began in the system before
    number: Option<Ending>,
    has_right_hook: bool,
    depth: usize,
}

impl Engraver {
    /// Draws the brackets of this system over the top staff, all at the same height but over those
    /// that are inside of them, and makes the room of its part reach them; `edges` says where each
    /// barline and column is, by its tick, and `line_end` where the last barline ends; None when
    /// the font has no digits
    pub(super) fn ending_brackets(
        &self,
        canvas: &mut Canvas,
        system: &System,
        top: &mut Part,
        edges: &BTreeMap<u32, Edge>,
        line_end: f32,
    ) -> Option<()> {
        let brackets = brackets(system, edges, line_end);
        let mut deepest = 0;
        for bracket in &brackets {
            deepest = deepest.max(bracket.depth);
        }
        for depth in (0..=deepest).rev() {
            let mut row: Vec<&Bracket> = Vec::new();
            for bracket in &brackets {
                if bracket.depth == depth {
                    row.push(bracket);
                }
            }
            self.bracket_row(canvas, system, top, &row)?;
        }
        Some(())
    }

    /// Draws these brackets at the same height, over all that is under them
    fn bracket_row(
        &self,
        canvas: &mut Canvas,
        system: &System,
        top: &mut Part,
        brackets: &[&Bracket],
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let staff_top = system.top_line(system.top());
        let mut hook_end = system.barline_top(system.top()) + STAFF_CLEARANCE * space;
        for bracket in brackets {
            let under = highest(
                &top.voices[0].boxes,
                &top.changes,
                bracket.left,
                bracket.right,
            );
            hook_end = hook_end.max(under + CLEARANCE * space);
        }
        let y = hook_end + HOOK * space;
        let thickness = THICKNESS * space;
        for bracket in brackets {
            canvas.line(bracket.left, bracket.right, y, thickness);
            if let Some(ending) = &bracket.number {
                canvas.rect(bracket.left, hook_end, thickness, HOOK * space);
                let x = bracket.left + NUMBER_LEFT * space;
                let width = self.passes(&mut Canvas::new(), ending, 0.0, 0.0, space, 1.0)?;
                let room = bracket.right - x - NUMBER_UNDER * space;
                let scale = if width > room { room / width } else { 1.0 };
                self.passes(canvas, ending, x, y, space, scale)?;
            }
            if bracket.has_right_hook {
                let x = bracket.right - thickness;
                canvas.rect(x, hook_end, thickness, HOOK * space);
            }
            top.changes.push(ChangeBox {
                left: bracket.left,
                right: bracket.right,
                low: hook_end,
                high: y + thickness / 2.0,
            });
            top.over = top.over.max(y + thickness / 2.0 - staff_top);
        }
        Some(())
    }

    /// Draws 1. for one pass, 1. 2. for two, and 1.–3. for more that follow each other, or
    /// 1.–3. 5. with others after them, from `x` and under the line at `y`; returns where they end
    fn passes(
        &self,
        canvas: &mut Canvas,
        ending: &Ending,
        x: f32,
        y: f32,
        space: f32,
        scale: f32,
    ) -> Option<f32> {
        let mut end = x;
        let mut start = x;
        let gap = scale * NUMBER_GAP * space;
        for &(first, last) in ending.ranges() {
            end = self.pass(canvas, first, start, y, space, scale)?;
            start = end + gap;
            if last == first {
                continue;
            }
            if last > first + 1 {
                let bounds = self.outline(smufl::small_digits(1)[0])?.bounds;
                let height = scale * (bounds.y_max - bounds.y_min);
                let middle = y - NUMBER_UNDER * space - height / 2.0;
                let digit_gap = scale * DIGIT_GAP * space;
                let thickness = scale * THICKNESS * space;
                canvas.line(end + digit_gap, start - digit_gap, middle, thickness);
            }
            end = self.pass(canvas, last, start, y, space, scale)?;
            start = end + gap;
        }
        Some(end)
    }

    /// The number of one pass and its dot; returns where that ends
    fn pass(
        &self,
        canvas: &mut Canvas,
        pass: u32,
        x: f32,
        y: f32,
        space: f32,
        scale: f32,
    ) -> Option<f32> {
        let mut end = x;
        let mut base = y;
        for digit in smufl::small_digits(pass) {
            base = y - NUMBER_UNDER * space - scale * self.outline(digit)?.bounds.y_max;
            let width = canvas.scaled_glyph(self, digit, end, base, scale)?;
            end += width + scale * DIGIT_GAP * space;
        }
        let dot = self.outline(smufl::TEMPO_DOT)?.bounds;
        let dot_scale = scale * DOT_SCALE;
        let width = canvas.scaled_glyph(
            self,
            smufl::TEMPO_DOT,
            end,
            base - dot_scale * dot.y_min,
            dot_scale,
        )?;
        Some(end + width)
    }
}

fn brackets(system: &System, edges: &BTreeMap<u32, Edge>, line_end: f32) -> Vec<Bracket> {
    let mut brackets: Vec<Bracket> = Vec::new();
    for span in system.endings.values() {
        if span.end <= system.start || span.start >= system.end {
            continue;
        }
        let starts_here = span.start >= system.start;
        let ends_here = span.end <= system.end;
        let start = if starts_here {
            span.start
        } else {
            system.start
        };
        let left = match edges.get(&start) {
            Some(edge) => edge.right,
            None => 0.0,
        };
        let goes_back = system
            .repeat_signs
            .get(&span.end)
            .is_some_and(|sign| sign.ends);
        let right = match edges.get(&span.end) {
            // The thick line of the repeat sign is between it and the next one
            Some(edge) if ends_here && goes_back => edge.right - THICK_BARLINE * system.lines.space,
            Some(edge) if ends_here => edge.left,
            _ => line_end,
        };
        brackets.push(Bracket {
            left,
            right,
            number: if starts_here {
                Some(span.ending.clone())
            } else {
                None
            },
            has_right_hook: ends_here && goes_back,
            depth: span.depth,
        });
    }
    brackets
}
