//! What players jump by, over the barlines of the top staff: segno and coda signs, and words that
//! end there, such as D.S. al Coda, or start there, such as Trio

use std::collections::BTreeMap;

use diana_music::JumpSign;

use super::canvas::Canvas;
use super::event_box::{ChangeBox, lowest};
use super::mark::{centered, free_height};
use super::part::all_events;
use super::text::text;
use super::{Part, PlaceMap, System};
use crate::{Engraver, smufl};

/// The signs are this much smaller than the font has them
const SIGN_SCALE: f32 = 0.65;
/// The number between two signs is this much larger than words are
const NUMBER_SCALE: f32 = 1.25;
/// In staff spaces: between the signs, and between them and the number
const GAP: f32 = 0.2;
/// In staff spaces: between a D.S. and the staff or what is under it
const CLEARANCE: f32 = 0.6;

/// Each of these draws at the top staff, whichever staff the music has it in, and returns how high
/// that reaches; None when a font has no such glyph
impl Engraver {
    /// Words start where their barline or note does, or end where their barline does; the first
    /// ones are nearer to the staff
    pub(super) fn barline_words(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        places: &PlaceMap,
    ) -> Option<f32> {
        let space = system.lines.space;
        let font = self.fonts.text.as_ref();
        let mut reach = system.staves[0] + system.lines.height();
        let mut all = start_words(parts, system);
        all.append(&mut end_words(parts, system));
        for BarlineText { tick, words, ends } in all {
            let at_zero = text(&mut Canvas::new(), font, &words, 0.0, 0.0, space)?;
            let left = match places.edges.get(&tick) {
                Some(edge) if ends => (edge.right - at_zero.right).max(0.0),
                Some(edge) if tick > system.start => edge.left,
                _ => 0.0,
            };
            let right = left + at_zero.right;
            let low = free_height(system, &parts[0], places, tick, left, right);
            let drawn = text(canvas, font, &words, left, low - at_zero.low, space)?;
            parts[0].changes.push(ChangeBox {
                left,
                right,
                low,
                high: drawn.high,
            });
            reach = reach.max(drawn.high);
        }
        Some(reach)
    }

    /// The D.S. and D.C. of this system under the bottom staff, in italics, each ending where its
    /// barline does; `room` is what is under that staff already, and gets them too
    pub(super) fn jump_words(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &[Part],
        places: &PlaceMap,
        room: &mut Vec<ChangeBox>,
    ) -> Option<()> {
        let space = system.lines.space;
        let font = self.fonts.italic_text.as_ref();
        let Some(&staff) = system.staves.last() else {
            return Some(());
        };
        for BarlineText { tick, words, .. } in jump_words(parts, system) {
            let at_zero = text(&mut Canvas::new(), font, &words, 0.0, 0.0, space)?;
            let left = match places.edges.get(&tick) {
                Some(edge) => (edge.right - at_zero.right).max(0.0),
                None => 0.0,
            };
            let right = left + at_zero.right;
            let gap = GAP * space;
            let mut over = staff.min(lowest_of_all(parts, room, left - gap, right + gap));
            over -= CLEARANCE * space;
            let drawn = text(canvas, font, &words, left, over - at_zero.high, space)?;
            room.push(ChangeBox {
                left,
                right,
                low: drawn.low,
                high: over,
            });
        }
        Some(())
    }

    pub(super) fn jump_signs(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        places: &PlaceMap,
    ) -> Option<f32> {
        let space = system.lines.space;
        let mut reach = system.staves[0] + system.lines.height();
        for (tick, sign) in jump_signs(parts, system) {
            let width = self.jump_sign(&mut Canvas::new(), sign, 0.0, 0.0, space)?;
            let left = centered(system, places, tick, width);
            let right = left + width;
            let low = free_height(system, &parts[0], places, tick, left, right);
            let bounds = self.outline(glyph(sign))?.bounds;
            let y = low - SIGN_SCALE * bounds.y_min;
            self.jump_sign(canvas, sign, left, y, space)?;
            let high = y + SIGN_SCALE * bounds.y_max;
            parts[0].changes.push(ChangeBox {
                left,
                right,
                low,
                high,
            });
            reach = reach.max(high);
        }
        Some(reach)
    }

    /// Draws one sign for the first, two for the second, and for later ones their number between
    /// two; returns where that ends
    fn jump_sign(
        &self,
        canvas: &mut Canvas,
        sign: JumpSign,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<f32> {
        let glyph = glyph(sign);
        let number = match sign {
            JumpSign::Segno(number) | JumpSign::Coda(number) => number,
        };
        let mut end = x + canvas.scaled_glyph(self, glyph, x, y, SIGN_SCALE)?;
        if number == 1 {
            return Some(end);
        }
        end += GAP * space;
        if number > 2 {
            let bold = self.fonts.bold_text.as_ref();
            let digits = number.to_string();
            end = text(canvas, bold, &digits, end, y, NUMBER_SCALE * space)?.right + GAP * space;
        }
        Some(end + canvas.scaled_glyph(self, glyph, end, y, SIGN_SCALE)?)
    }
}

fn glyph(sign: JumpSign) -> char {
    match sign {
        JumpSign::Segno(_) => smufl::SEGNO,
        JumpSign::Coda(_) => smufl::CODA,
    }
}

/// Words at a barline or a note
struct BarlineText {
    tick: u32,
    words: String,
    ends: bool,
}

fn start_words(parts: &[Part], system: &System) -> Vec<BarlineText> {
    let mut all: Vec<BarlineText> = Vec::new();
    for (tick, placed) in all_events(parts) {
        if (system.start..system.end).contains(&tick)
            && let Some(words) = placed.event.words_before()
        {
            all.push(BarlineText {
                tick,
                words: words.to_string(),
                ends: false,
            });
        }
    }
    all
}

fn end_words(parts: &[Part], system: &System) -> Vec<BarlineText> {
    let mut all: Vec<BarlineText> = Vec::new();
    for (start, placed) in all_events(parts) {
        if (system.start..system.end).contains(&start)
            && let Some(words) = placed.event.words_after()
        {
            all.push(BarlineText {
                tick: start + placed.event.ticks(),
                words: words.to_string(),
                ends: true,
            });
        }
    }
    all
}

/// The D.S., D.C. and Fine words that end in this system, once for all staves
fn jump_words(parts: &[Part], system: &System) -> Vec<BarlineText> {
    let mut all: Vec<BarlineText> = Vec::new();
    for (start, placed) in all_events(parts) {
        let tick = start + placed.event.ticks();
        if (system.start..system.end).contains(&start)
            && let Some(words) = placed.event.jump_after()
            && !all.iter().any(|other| other.tick == tick)
        {
            all.push(BarlineText {
                tick,
                words: words.to_string(),
                ends: true,
            });
        }
    }
    all
}

/// How low what is drawn already reaches between `left` and `right`, in every voice
fn lowest_of_all(parts: &[Part], room: &[ChangeBox], left: f32, right: f32) -> f32 {
    let mut low = lowest(&[], room, left, right);
    for part in parts {
        for voice in &part.voices {
            low = low.min(lowest(&voice.boxes, &[], left, right));
        }
    }
    low
}

/// The signs of all parts that are in this system, by their ticks, those at the same tick only
/// once: between two systems a coda ends the first one, and a segno starts the second one
fn jump_signs(parts: &[Part], system: &System) -> BTreeMap<u32, JumpSign> {
    let mut signs: BTreeMap<u32, JumpSign> = BTreeMap::new();
    for (start, placed) in all_events(parts) {
        let Some(sign) = placed.event.sign_after() else {
            continue;
        };
        let tick = start + placed.event.ticks();
        let is_inside = tick > system.start && tick < system.end;
        let is_here = match sign {
            JumpSign::Segno(_) => tick == system.start || system.is_last && tick == system.end,
            JumpSign::Coda(_) => tick == system.end,
        };
        if is_inside || is_here {
            signs.insert(tick, sign);
        }
    }
    signs
}
