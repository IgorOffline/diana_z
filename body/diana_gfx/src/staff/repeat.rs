//! Repeat signs, which are drawn in place of a barline

use std::collections::BTreeMap;

use diana_music::Ending;

use super::canvas::Canvas;
use super::sign_look::Look;
use super::{Part, System, THICK_BARLINE, THIN_BARLINE, THIN_THICK_SEPARATION};
use crate::Engraver;
use crate::smufl::REPEAT_DOT;

const DOT_GAP: f32 = 0.35;

/// What is repeated from here on, or up to here, or both; with neither of them it has no dots
#[derive(Clone, Copy)]
pub(super) struct RepeatSign {
    pub(super) ends: bool,
    pub(super) starts: bool,
}

impl RepeatSign {
    /// What is left of it at the start of a line, where the one before had what ends
    pub(super) fn at_line_start(self) -> Option<RepeatSign> {
        let start = RepeatSign {
            ends: false,
            starts: self.starts,
        };
        if self.ends && !self.starts {
            None
        } else {
            Some(start)
        }
    }

    /// What is left of it at the end of a line: a plain barline is there without what ends
    pub(super) fn at_line_end(self) -> Option<RepeatSign> {
        if self.ends {
            Some(RepeatSign {
                ends: true,
                starts: false,
            })
        } else {
            None
        }
    }
}

/// Every repeat sign in these parts by its tick: whichever staff one is in, it is for all of them
///
/// A repeat from the very start of the music, at `start`, has no sign there
pub(super) fn repeat_signs(parts: &[Part], start: u32) -> BTreeMap<u32, RepeatSign> {
    let none = RepeatSign {
        ends: false,
        starts: false,
    };
    let mut signs: BTreeMap<u32, RepeatSign> = BTreeMap::new();
    for part in parts {
        let mut endings: Vec<&Ending> = Vec::new();
        for (&tick, placed) in &part.voices[0].placed.events {
            let event = &placed.event;
            if event.is_by_segno() {
                continue;
            }
            if event.repeat_starts() > 0 && tick != start {
                signs.entry(tick).or_insert(none).starts = true;
            }
            if let Some(ending) = event.ending() {
                endings.push(ending);
            }
            let mut ends = !event.repeat_passes().is_empty();
            for _ in 0..event.ending_ends() {
                if endings.pop().is_some_and(Ending::goes_back) {
                    ends = true;
                }
            }
            if ends {
                let end = tick + event.ticks();
                signs.entry(end).or_insert(none).ends = true;
            }
        }
    }
    signs
}

impl Engraver {
    /// Draws the sign from `x`, across all staves that `looks` say it can be seen on, with its dots
    /// on the side of what is repeated; returns where it ends, and None when the font has no such
    /// dot
    pub(super) fn repeat_sign(
        &self,
        canvas: &mut Canvas,
        system: &System,
        sign: RepeatSign,
        looks: &[Look],
        x: f32,
    ) -> Option<f32> {
        let lines = system.lines;
        let gap = DOT_GAP * lines.space;
        let (first, second) = match (sign.ends, sign.starts) {
            (true, true) => (THICK_BARLINE, THICK_BARLINE),
            (true, false) => (THIN_BARLINE, THICK_BARLINE),
            (false, _) => (THICK_BARLINE, THIN_BARLINE),
        };
        let mut x = x;
        if sign.ends {
            x = self.repeat_dots(canvas, system, looks, x)? + gap;
        }
        x = system.barline(canvas, looks, x, first) + THIN_THICK_SEPARATION * lines.space;
        x = system.barline(canvas, looks, x, second);
        if sign.starts {
            x = self.repeat_dots(canvas, system, looks, x + gap)?;
        }
        Some(x)
    }

    /// Two dots on every staff, in the spaces nearest to its middle; returns where they end
    fn repeat_dots(
        &self,
        canvas: &mut Canvas,
        system: &System,
        looks: &[Look],
        x: f32,
    ) -> Option<f32> {
        let bounds = self.outline(REPEAT_DOT)?.bounds;
        for (index, &staff) in system.staves.iter().enumerate() {
            if looks[index] != Look::Shown {
                continue;
            }
            let middle = system.lines_of(index).middle_position();
            let away = if middle % 2 == 0 { 1 } else { 2 };
            for position in [middle - away, middle + away] {
                let lines = system.lines_of(index);
                let scale = lines.scale;
                let y = lines.y(staff, position) - scale * (bounds.y_min + bounds.y_max) / 2.0;
                // In the middle of the room of a usual one
                let aside = (1.0 - scale) * (bounds.x_max - bounds.x_min) / 2.0;
                let left = x - scale * bounds.x_min + aside;
                canvas.scaled_glyph(self, REPEAT_DOT, left, y, scale)?;
            }
        }
        Some(x + bounds.x_max - bounds.x_min)
    }
}
