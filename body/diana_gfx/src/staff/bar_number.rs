//! The numbers of bars, over the start of each system and wherever else the music asks for them

use std::collections::BTreeMap;

use diana_music::{Bar, Barline, Meter, StaffSign};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::heading::size_of;
use super::sign_look::Look;
use super::text::text;
use super::{PlaceMap, System, THICK_BARLINE};
use crate::Engraver;

const SCALE: f32 = 0.8;
const OVER_TOP_LINE: f32 = 1.0;
/// The same with the end of a bracket there
const OVER_BRACKET: f32 = 1.6;
/// In staff spaces: between a number and a note or sign that it is over, and next to it, with its
/// ledger lines
const CLEARANCE: f32 = 0.45;
const GAP: f32 = 0.4;

/// How many of these bars of this meter have a number
pub(super) fn count_bars(bars: &[Bar], meter: &Meter) -> usize {
    let mut count = 0;
    for bar in bars {
        if meter.is_numbered(bar) {
            count += 1;
        }
    }
    count
}

/// By the tick where each bar ends, the number of the one that starts there
pub(super) fn numbers_after(bars: &[Bar], meter: &Meter) -> BTreeMap<u32, usize> {
    let mut numbers: BTreeMap<u32, usize> = BTreeMap::new();
    let mut number = 1;
    for bar in bars {
        if meter.is_numbered(bar) {
            number += 1;
        }
        numbers.insert(bar.end, number);
    }
    numbers
}

impl Engraver {
    /// Draws the number of the first bar of this system over the start of its top staff; the 1 is
    /// left out, and so is one that started in the system before
    pub(super) fn bar_number(&self, canvas: &mut Canvas, system: &System) -> Option<()> {
        let look = system
            .looks
            .of_number_at(StaffSign::LineStartNumber, system.start);
        let is_first = system.bar_number <= 1;
        if is_first || look != Look::Shown || system.bars_go_on.contains(&system.start) {
            return Some(());
        }
        let font = self.fonts.text.as_ref();
        let digits = system.bar_number.to_string();
        let letters = SCALE * system.lines.space;
        let size = size_of(font, &digits, letters)?;
        let top_line = system.top_line(system.top());
        let over = if system
            .groups
            .at_start(system)
            .starts_with_bracket(system.top())
        {
            OVER_BRACKET
        } else {
            OVER_TOP_LINE
        };
        let base = top_line + over * system.lines.space - size.low;
        text(canvas, font, &digits, -size.right, base, letters)?;
        Some(())
    }

    /// Draws the numbers over the barlines inside this system and at its end, where the music asks
    /// for them; each starts at its barline, and is over what is in `room`, which gets it too
    pub(super) fn inner_bar_numbers(
        &self,
        canvas: &mut Canvas,
        system: &System,
        places: &PlaceMap,
        room: &mut Vec<ChangeBox>,
    ) -> Option<()> {
        let font = self.fonts.text.as_ref();
        let space = system.lines.space;
        let letters = SCALE * space;
        let top_line = system.top_line(system.top());
        for bar in &system.bars {
            let tick = bar.end;
            let sign = if tick == system.end {
                StaffSign::LineEndNumber
            } else {
                StaffSign::InnerNumber
            };
            let goes_on = system.bars_go_on.contains(&tick) || tick > system.music_end;
            if goes_on || system.looks.of_number_at(sign, tick) != Look::Shown {
                continue;
            }
            let (Some(number), Some(edge)) =
                (system.bar_numbers.get(&tick), places.edges.get(&tick))
            else {
                continue;
            };
            if *number <= 1 {
                continue;
            }
            let digits = number.to_string();
            let size = size_of(font, &digits, letters)?;
            // At a repeat sign or the end of the music, next to the thick line
            let left = match system.repeat_signs.get(&tick) {
                Some(sign) if sign.ends && sign.starts => (edge.left + edge.right) / 2.0,
                Some(sign) if sign.starts && tick < system.end => edge.left + THICK_BARLINE * space,
                Some(sign) if sign.ends => edge.right - THICK_BARLINE * space,
                None if system.barlines.get(&tick) == Some(&Barline::Final) => {
                    edge.right - THICK_BARLINE * space
                }
                _ => edge.left,
            };
            let right = left + size.right;
            let under = highest(&[], room, left - GAP * space, right + GAP * space);
            let low = (top_line + OVER_TOP_LINE * space).max(under + CLEARANCE * space);
            text(canvas, font, &digits, left, low - size.low, letters)?;
            room.push(ChangeBox {
                left,
                right,
                low,
                high: low - size.low + size.high,
            });
        }
        Some(())
    }
}
