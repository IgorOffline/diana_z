//! Dynamics, such as p and mf, and hairpins or words such as cresc., under their notes

use diana_music::{Dynamic, Event, Hairpin, HairpinWord};

use super::System;
use super::canvas::{Canvas, Wedge};
use super::event_box::{ChangeBox, EventBox, lowest};
use super::line::LineGroup;
use super::text::{TextBox, text};
use crate::{Engraver, smufl};

/// All in staff spaces: from the bottom line of the staff down to the line the letters stand on;
/// farther when something else is there
const FROM_STAFF: f32 = 2.8;
/// How far everything stays away from what is above it
const CLEARANCE: f32 = 0.4;
/// The middle of a hairpin is this far above the line the letters stand on
const HAIRPIN_MIDDLE: f32 = 0.5;
/// How far its lines are apart at the open end
const HAIRPIN_OPEN: f32 = 1.2;
const HAIRPIN_THICKNESS: f32 = 0.13;
/// Between a hairpin and what comes before and after it
const HAIRPIN_GAP: f32 = 0.4;
/// Between a wedge that ends at the first note after a barline and that barline
const BEFORE_BARLINE: f32 = 0.75;
/// Every hairpin has room to be at least this long
const MIN_HAIRPIN: f32 = 1.8;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// The line after a word, at the height of the middle of a hairpin: from the end of one dash to the
/// start of the next, and from the word to the first one
const DASH: f32 = 0.6;
const DASH_GAP: f32 = 1.0;
const DASH_THICKNESS: f32 = 0.11;

/// How a hairpin is drawn: as a wedge, or as a word and a dashed line
#[derive(Clone, Copy)]
pub(super) enum HairpinStyle {
    Wedge(Hairpin),
    Word(HairpinWord),
}

impl HairpinStyle {
    /// None when no hairpin starts at this event
    pub(super) fn of(event: &Event) -> Option<HairpinStyle> {
        match event.hairpin_word() {
            Some(word) => Some(HairpinStyle::Word(word)),
            None => event.hairpin().map(HairpinStyle::Wedge),
        }
    }
}

/// The letters of a dynamic
struct DynamicText {
    glyph: char,
    left: f32,
    right: f32,
    /// How far they reach under the line they stand on, so below 0
    low: f32,
}

/// Dynamics and hairpins that follow each other, all at one height
struct Row {
    /// The lowest staff that has one of their notes: they are under that one
    staff: usize,
    letters: Vec<DynamicText>,
    wedges: Vec<Wedge>,
    dashed: Vec<Dashed>,
}

/// The part of a word and its line that is in this system
struct Dashed {
    /// None when it was written in the system before
    word: Option<HairpinWord>,
    from_x: f32,
    /// Where the word ends, or where the line starts without one
    word_end: f32,
    to_x: f32,
    /// How far the word reaches under the line it stands on, so 0 or below
    low: f32,
}

/// A hairpin whose end is still to come
struct Open {
    hairpin: HairpinStyle,
    from_x: f32,
    /// Whether it comes from the system before
    is_from_before: bool,
}

/// Where a system ends
#[derive(Clone, Copy)]
pub(super) struct SystemEnd {
    pub(super) x: f32,
    /// Where its last barline starts
    pub(super) barline: f32,
    /// Whether the first event of the next system ends a hairpin
    pub(super) ends_hairpin: bool,
}

impl Engraver {
    /// Draws the dynamics and hairpins of these events, which are those of one voice in the system,
    /// under all that is in the `room` of their staff, and adds what they take to it and to their
    /// boxes; `open` is the hairpin that comes from the system before;
    /// returns the one that goes on in the next system
    ///
    /// The outer None is for a font without such glyphs
    pub(super) fn dynamics(
        &self,
        canvas: &mut Canvas,
        system: &System,
        room: &mut [Vec<ChangeBox>],
        events: &mut [EventBox],
        open: Option<HairpinStyle>,
        end: SystemEnd,
    ) -> Option<Option<HairpinStyle>> {
        if events.is_empty() {
            return Some(open);
        }
        let lines = system.lines;
        let space = lines.space;
        let gap = HAIRPIN_GAP * space;
        let mut open: Option<Open> = open.map(|hairpin| Open {
            hairpin,
            from_x: events[0].left - FROM_BEFORE * space,
            is_from_before: true,
        });
        let mut row = Row {
            staff: 0,
            letters: Vec::new(),
            wedges: Vec::new(),
            dashed: Vec::new(),
        };
        for index in 0..events.len() {
            let event = &events[index];
            if open.is_some() || event.dynamic.is_some() || event.hairpin.is_some() {
                row.staff = row.staff.max(event.staff);
            }
            let letters = match event.dynamic {
                Some(dynamic) => Some(self.letters(dynamic, event.dynamic_center())?),
                None => None,
            };
            if event.ends_hairpin
                && let Some(ended) = open.take()
            {
                let is_wedge = matches!(ended.hairpin, HairpinStyle::Wedge(_));
                let has_grace = event.graces_left < event.start;
                let to_x = match &letters {
                    // Whatever is there: it ends together with the bar
                    _ if is_wedge
                        && !has_grace
                        && let Some(barline) = event.barline_before =>
                    {
                        barline - BEFORE_BARLINE * space
                    }
                    Some(letters) => letters.left - gap,
                    None if event.hairpin.is_some() => event.start - gap,
                    None if !is_wedge => event.start - gap,
                    // The silence is no part of it
                    None if event.is_rest() => event.start,
                    None => event.right,
                };
                // One that ends at the first note of a line was already drawn to its end
                if !(ended.is_from_before && index == 0) {
                    self.add_hairpin(&mut row, lines, &ended, to_x, true)?;
                }
            }
            let mut from_x = event.start;
            if let Some(letters) = letters {
                from_x = letters.right + gap;
                row.letters.push(letters);
            }
            if let Some(hairpin) = event.hairpin {
                open = Some(Open {
                    hairpin,
                    from_x,
                    is_from_before: false,
                });
            }
            if open.is_none() {
                self.row(canvas, system, room, events, &row)?;
                row.staff = 0;
                row.letters.clear();
                row.wedges.clear();
                row.dashed.clear();
            }
        }
        if let Some(open) = &open {
            let to_x = match open.hairpin {
                HairpinStyle::Wedge(_) if end.ends_hairpin => end.barline - BEFORE_BARLINE * space,
                _ => end.x - gap,
            };
            self.add_hairpin(&mut row, lines, open, to_x, end.ends_hairpin)?;
            self.row(canvas, system, room, events, &row)?;
        }
        Some(open.map(|open| open.hairpin))
    }

    /// How much room a hairpin needs after the note it starts at
    pub(super) fn hairpin_room(&self, lines: LineGroup, hairpin: HairpinStyle) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge(_) => MIN_HAIRPIN * lines.space,
            HairpinStyle::Word(word) => self.hairpin_word(lines, word)?.right,
        };
        Some(length + 2.0 * HAIRPIN_GAP * lines.space)
    }

    /// The size of the word, as if it started at 0
    fn hairpin_word(&self, lines: LineGroup, word: HairpinWord) -> Option<TextBox> {
        let font = self.fonts.italic_text.as_ref();
        text(&mut Canvas::new(), font, word.text(), 0.0, 0.0, lines.space)
    }

    /// Adds the part of the hairpin that is in this system, up to `to_x`
    fn add_hairpin(
        &self,
        row: &mut Row,
        lines: LineGroup,
        open: &Open,
        to_x: f32,
        ends_here: bool,
    ) -> Option<()> {
        match open.hairpin {
            HairpinStyle::Wedge(hairpin) => {
                row.wedges
                    .push(wedge(open, hairpin, to_x, ends_here, lines.space));
            }
            HairpinStyle::Word(_) if open.is_from_before => row.dashed.push(Dashed {
                word: None,
                from_x: open.from_x,
                word_end: open.from_x,
                to_x,
                low: 0.0,
            }),
            HairpinStyle::Word(word) => {
                let size = self.hairpin_word(lines, word)?;
                row.dashed.push(Dashed {
                    word: Some(word),
                    from_x: open.from_x,
                    word_end: open.from_x + size.right,
                    to_x,
                    low: size.low,
                });
            }
        }
        Some(())
    }

    /// The letters of a dynamic, with their middle at `center`
    fn letters(&self, dynamic: Dynamic, center: f32) -> Option<DynamicText> {
        let glyph = smufl::dynamic(dynamic);
        let bounds = self.outline(glyph)?.bounds;
        let half_width = (bounds.x_max - bounds.x_min) / 2.0;
        Some(DynamicText {
            glyph,
            left: center - half_width,
            right: center + half_width,
            low: bounds.y_min,
        })
    }

    /// Draws a row as high as it can be under what is on its staff, and adds the room it takes
    fn row(
        &self,
        canvas: &mut Canvas,
        system: &System,
        room: &mut [Vec<ChangeBox>],
        events: &mut [EventBox],
        row: &Row,
    ) -> Option<()> {
        let space = system.lines.space;
        if row.letters.is_empty() && row.wedges.is_empty() && row.dashed.is_empty() {
            return Some(());
        }
        // The f is the tallest letter: with room for it everywhere, all of them stand equally low
        // under equal notes
        let letter_height = self.outline(smufl::dynamic(Dynamic::F))?.bounds.y_max;
        let wedge_low = (HAIRPIN_MIDDLE - HAIRPIN_OPEN / 2.0) * space;
        // From where to where each thing is, and how far it reaches under the line
        let mut things: Vec<(f32, f32, f32)> = Vec::new();
        for letters in &row.letters {
            things.push((letters.left, letters.right, letters.low));
        }
        for wedge in &row.wedges {
            things.push((wedge.from_x, wedge.to_x, wedge_low));
        }
        for dashed in &row.dashed {
            things.push((dashed.from_x, dashed.to_x.max(dashed.word_end), dashed.low));
        }

        let mut y = system.staves[row.staff] - FROM_STAFF * space;
        for &(left, right, _) in &things {
            let low = lowest(&[], &room[row.staff], left, right);
            y = y.min(low - CLEARANCE * space - letter_height);
        }
        for letters in &row.letters {
            let bounds = self.outline(letters.glyph)?.bounds;
            canvas.glyph(self, letters.glyph, letters.left - bounds.x_min, y)?;
        }
        for wedge in &row.wedges {
            let middle = y + HAIRPIN_MIDDLE * space;
            canvas.hairpin(wedge, middle, HAIRPIN_THICKNESS * space);
        }
        for dashed in &row.dashed {
            let mut x = dashed.from_x;
            if let Some(word) = dashed.word {
                let font = self.fonts.italic_text.as_ref();
                text(canvas, font, word.text(), x, y, space)?;
                x = dashed.word_end + DASH_GAP * space;
            }
            while x + DASH * space <= dashed.to_x {
                let middle = y + HAIRPIN_MIDDLE * space;
                canvas.line(x, x + DASH * space, middle, DASH_THICKNESS * space);
                x += (DASH + DASH_GAP) * space;
            }
        }
        for event in events.iter_mut() {
            for &(left, right, low) in &things {
                if event.staff == row.staff && event.left < right && event.right > left {
                    event.include(y + low);
                }
            }
        }
        for (left, right, low) in things {
            room[row.staff].push(ChangeBox {
                left,
                right,
                low: y + low,
                high: y + letter_height,
            });
        }
        Some(())
    }
}

/// The part of a hairpin that is in this system: a line break leaves it open there,
/// a third or two thirds as far as at its open end
fn wedge(open: &Open, hairpin: Hairpin, to_x: f32, ends_here: bool, space: f32) -> Wedge {
    let from = if open.is_from_before { 1.0 / 3.0 } else { 0.0 };
    let to = if ends_here { 1.0 } else { 2.0 / 3.0 };
    let (from, to) = match hairpin {
        Hairpin::Crescendo => (from, to),
        Hairpin::Decrescendo => (1.0 - from, 1.0 - to),
    };
    Wedge {
        from_x: open.from_x,
        to_x,
        from_open: from * HAIRPIN_OPEN * space,
        to_open: to * HAIRPIN_OPEN * space,
    }
}
