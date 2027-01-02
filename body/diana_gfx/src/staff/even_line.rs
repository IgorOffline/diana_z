//! How many bars go on each line up to the end of the music, or up to a place where it asks for a
//! new one, so that no bar is left alone in front of that

use std::collections::{BTreeMap, BTreeSet};

use diana_music::Bar;

use crate::Engraver;

use super::canvas::Canvas;
use super::part::Part;
use super::system::System;

/// A line whose guessed room left over is at least this share of its music surely fits
const SURELY_FITS: f32 = 0.05;
/// One that is this much too wide surely does not fit; in between, it is drawn to find out
const SURELY_TOO_WIDE: f32 = -0.1;
/// Notes may be this much nearer to each other than usual where that saves a line
const LEAST_PLANNED: f32 = 0.9;

/// The lines up to a \break or the end, all about as full as each other: the place among the bars
/// of the score where each of them ends, by where it starts
pub(super) type LineMap = BTreeMap<usize, usize>;

/// How wide a page is without the names and braces in front of its lines
#[derive(Clone, Copy)]
pub(super) struct LineWidths {
    pub(super) first: f32,
    pub(super) later: f32,
}

/// A bar, and about how much room it takes with the usual room after its notes
struct BarRoom {
    width: f32,
    /// The signs in front of it when a line starts with it, such as the clefs
    start: f32,
    /// The signs after it when a line ends with it, such as a new key
    end: f32,
    can_end: bool,
}

impl Engraver {
    /// The lines for the bars of `system`, after which the music ends or asks for a new one; the
    /// first of them is the one at `first_bar` of the score
    pub(super) fn even_lines(
        &self,
        system: &System,
        parts: &[Part],
        first_bar: usize,
        widths: LineWidths,
        no_breaks: &BTreeSet<u32>,
    ) -> Option<LineMap> {
        let bars = self.bar_rooms(system, parts, no_breaks)?;
        let total = bars.len();
        // For the bars from each place on: how uneven their lines are, and where the first one ends
        let mut best: Vec<(f32, usize)> = vec![(f32::INFINITY, total); total];
        best.push((0.0, total));
        for from in (0..total).rev() {
            let full = if from == 0 {
                widths.first
            } else {
                widths.later
            };
            let mut music = 0.0;
            let mut is_first = true;
            for end in from + 1..=total {
                let last = &bars[end - 1];
                music += last.width;
                if !last.can_end {
                    continue;
                }
                // By how much more than usual its notes are spread out
                let stretch = (full - bars[from].start - last.end) / music - 1.0;
                // A line has at least the bars up to the first place where it can end
                if !is_first {
                    if stretch < SURELY_TOO_WIDE {
                        break;
                    }
                    if stretch < SURELY_FITS {
                        let mut line = line_of(system, parts, from, end);
                        line.stretch = LEAST_PLANNED;
                        if self.staves_width(&line, parts)? > full {
                            // With one more bar there may be no new key at its end
                            continue;
                        }
                    }
                }
                is_first = false;
                let unevenness = stretch * stretch + best[end].0;
                if unevenness < best[from].0 {
                    best[from] = (unevenness, end);
                }
            }
        }
        let mut lines = LineMap::new();
        let mut start = 0;
        while start < total {
            let end = best[start].1;
            lines.insert(first_bar + start, first_bar + end);
            start = end;
        }
        Some(lines)
    }

    fn bar_rooms(
        &self,
        system: &System,
        parts: &[Part],
        no_breaks: &BTreeSet<u32>,
    ) -> Option<Vec<BarRoom>> {
        let mut drawn = parts.to_vec();
        let row = self.bar_row(&mut Canvas::new(), system, &mut drawn)?;
        let mut left = row.music_left;
        let mut rooms: Vec<BarRoom> = Vec::new();
        for (index, bar) in system.bars.iter().enumerate() {
            let right = row.places.edges.get(&bar.end)?.right;
            let alone = line_of(system, parts, index, index + 1);
            for part in &mut drawn {
                part.forget_drawn();
            }
            let alone = self.bar_row(&mut Canvas::new(), &alone, &mut drawn)?;
            rooms.push(BarRoom {
                width: right - left,
                start: alone.music_left,
                end: alone.lines_end - alone.end,
                can_end: index + 1 == system.bars.len() || !no_breaks.contains(&bar.end),
            });
            left = right;
        }
        Some(rooms)
    }
}

/// The line with the bars of `system` from one place up to another
fn line_of(system: &System, parts: &[Part], from: usize, end: usize) -> System {
    let mut line = system.clone();
    let bars: Vec<Bar> = system.bars[from..end].to_vec();
    if from > 0 {
        line.index += 1;
        line.start = bars[0].start;
    }
    line.is_last = system.is_last && end == system.bars.len();
    line.end = bars[bars.len() - 1].end;
    line.bars = bars;
    line.leave_out(parts);
    line
}
