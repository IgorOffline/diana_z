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
/// The hooks stay at least this far away from the staff
const STAFF_CLEARANCE: f32 = 1.0;
const THICKNESS: f32 = 0.16;
/// From the hook and the line to the number
const NUMBER_LEFT: f32 = 0.7;
const NUMBER_UNDER: f32 = 0.4;
const DIGIT_GAP: f32 = 0.08;
/// The dot after a number is this much smaller than the font has it
const DOT_SCALE: f32 = 0.5;
/// Between two numbers, which is also how long the dash between them is
const NUMBER_GAP: f32 = 0.6;

/// Where an ending is, in ticks
#[derive(Clone, Copy)]
pub(super) struct EndingSpan {
    pub(super) ending: Ending,
    pub(super) start: u32,
    pub(super) end: u32,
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
        let mut open: Option<EndingSpan> = None;
        for (&tick, placed) in &part.placed.events {
            let end = tick + placed.event.length().ticks();
            if let Some(ending) = placed.event.ending() {
                open = Some(EndingSpan {
                    ending,
                    start: tick,
                    end,
                });
            }
            if let Some(mut span) = open
                && placed.event.ends_ending()
            {
                span.end = end;
                endings.insert(span.start, span);
                open = None;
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
}

impl Engraver {
    /// Draws the brackets of this system over the top staff, all at the same height, and makes
    /// the room of its part reach them; `edges` says where each barline and column is, by its
    /// tick, and `line_end` where the last barline ends; None when the font has no digits
    pub(super) fn ending_brackets(
        &self,
        canvas: &mut Canvas,
        system: &System,
        top: &mut Part,
        edges: &BTreeMap<u32, Edge>,
        line_end: f32,
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let brackets = brackets(system, edges, line_end);
        let staff_top = system.staves[0] + lines.height();
        let mut hook_end = staff_top + STAFF_CLEARANCE * space;
        for bracket in &brackets {
            let under = highest(&top.boxes, &top.changes, bracket.left, bracket.right);
            hook_end = hook_end.max(under + CLEARANCE * space);
        }
        let y = hook_end + HOOK * space;
        let thickness = THICKNESS * space;
        for bracket in &brackets {
            canvas.line(bracket.left, bracket.right, y, thickness);
            if let Some(ending) = bracket.number {
                canvas.rect(bracket.left, hook_end, thickness, HOOK * space);
                self.passes(canvas, ending, bracket.left + NUMBER_LEFT * space, y, space)?;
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

    /// 1. for one pass, 1. 2. for two, and 1.–3. for more, from `x` and under the line at `y`
    fn passes(
        &self,
        canvas: &mut Canvas,
        ending: Ending,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<()> {
        let end = self.pass(canvas, ending.first, x, y, space)?;
        if ending.last == ending.first {
            return Some(());
        }
        let next = end + NUMBER_GAP * space;
        if ending.last > ending.first + 1 {
            let bounds = self.outline(smufl::small_digits(1)[0])?.bounds;
            let middle = y - NUMBER_UNDER * space - (bounds.y_max - bounds.y_min) / 2.0;
            canvas.line(
                end + DIGIT_GAP * space,
                next - DIGIT_GAP * space,
                middle,
                THICKNESS * space,
            );
        }
        self.pass(canvas, ending.last, next, y, space)?;
        Some(())
    }

    /// One number and its dot; returns where they end
    fn pass(&self, canvas: &mut Canvas, pass: u32, x: f32, y: f32, space: f32) -> Option<f32> {
        let mut end = x;
        let mut base = y;
        for digit in smufl::small_digits(pass) {
            base = y - NUMBER_UNDER * space - self.outline(digit)?.bounds.y_max;
            end += canvas.glyph(self, digit, end, base)? + DIGIT_GAP * space;
        }
        let dot = self.outline(smufl::TEMPO_DOT)?.bounds;
        let width = canvas.scaled_glyph(
            self,
            smufl::TEMPO_DOT,
            end,
            base - DOT_SCALE * dot.y_min,
            DOT_SCALE,
        )?;
        Some(end + width)
    }
}

/// The brackets that this system has a part of, from left to right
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
        let goes_back = span.ending.goes_back();
        let right = match edges.get(&span.end) {
            // The thick line of the repeat sign is between it and the next one
            Some(edge) if ends_here && goes_back => edge.right - THICK_BARLINE * system.lines.space,
            Some(edge) if ends_here => edge.left,
            _ => line_end,
        };
        brackets.push(Bracket {
            left,
            right,
            number: starts_here.then_some(span.ending),
            has_right_hook: ends_here && goes_back,
        });
    }
    brackets
}
