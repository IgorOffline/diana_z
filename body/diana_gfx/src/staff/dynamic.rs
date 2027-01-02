//! Dynamics, such as p and mf, and hairpins or words such as cresc., under or over their notes

use super::ink::Ink;
use diana_glyph_spi::Bounds;
use diana_music::{Dynamic, Hairpin, LineStyle, Side};

use super::System;
use super::canvas::{Canvas, Wedge};
use super::event_box::{ChangeBox, EventBox, SmallSign, highest, lowest};
use super::hairpin_room::{HAIRPIN_GAP, gap_to_letters};
use super::hairpin_style::{HairpinStyle, WrittenWord};
use super::line::LineGroup;
use super::loudness_sign::LoudnessSign;
use crate::{Engraver, smufl};

/// All in staff spaces: from the bottom line of the staff down to the line the letters stand on;
/// farther when something else is there
const FROM_STAFF: f32 = 2.8;
/// The same up from the top line, when they are over the staff
const OVER_STAFF: f32 = 1.2;
const CLEARANCE: f32 = 0.4;
/// The middle of a hairpin is this far above the line the letters stand on
const HAIRPIN_MIDDLE: f32 = 0.5;
const HAIRPIN_OPEN: f32 = 1.2;
const HAIRPIN_THICKNESS: f32 = 0.13;
/// Between a wedge that ends at the first note after a barline and that barline
const BEFORE_BARLINE: f32 = 0.75;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// The line after a word, at the height of the middle of a hairpin: from the end of one dash to the
/// start of the next, and from the word to the first one
const DASH: f32 = 0.6;
const DASH_GAP: f32 = 1.0;
const DASH_THICKNESS: f32 = 0.11;

/// A hairpin that goes on in the next system
#[derive(Clone)]
pub(super) struct OpenHairpin {
    style: HairpinStyle,
    side: Side,
    padding: Option<u32>,
    ink: Ink,
}

pub(super) struct DynamicText {
    sign: LoudnessSign,
    scale: f32,
    pub(super) left: f32,
    pub(super) right: f32,
    /// How far they reach under the line they stand on, so below 0
    low: f32,
    high: f32,
    ink: Ink,
}

impl DynamicText {
    fn start_at(&mut self, left: f32) {
        self.right += left - self.left;
        self.left = left;
    }
}

/// Dynamics and hairpins that follow each other, all at one height
struct Row {
    side: Side,
    /// The lowest staff that has one of their notes, as they are under that one, or the highest one
    /// when they are over it; None before the first one
    staff: Option<usize>,
    /// How far it is from the staff and from what is there, as its first sign says; None as usual
    padding: Option<u32>,
    letters: Vec<DynamicText>,
    wedges: Vec<(Wedge, Ink)>,
    dashed: Vec<Dashed>,
}

impl Row {
    fn new(side: Side) -> Row {
        Row {
            side,
            staff: None,
            padding: None,
            letters: Vec::new(),
            wedges: Vec::new(),
            dashed: Vec::new(),
        }
    }

    fn include(&mut self, staff: usize, padding: Option<u32>) {
        if self.staff.is_none() {
            self.padding = padding;
        }
        self.staff = Some(match (self.staff, self.side) {
            (None, _) => staff,
            (Some(own), Side::Above) => own.min(staff),
            (Some(own), Side::Below) => own.max(staff),
        });
    }
}

/// The part of a word and its line that is in this system
struct Dashed {
    /// None when it was written in the system before
    word: Option<WrittenWord>,
    line: LineStyle,
    scale: f32,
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
    side: Side,
    padding: Option<u32>,
    /// How large its word is, if it is one
    scale: f32,
    from_x: f32,
    is_from_before: bool,
    is_after_letters: bool,
    ink: Ink,
}

/// The room that one of them takes, from the line that its row stands on
struct Thing {
    left: f32,
    right: f32,
    low: f32,
    high: f32,
}

#[derive(Clone, Copy)]
pub(super) struct SystemEnd {
    pub(super) x: f32,
    pub(super) barline: f32,
    pub(super) ends_hairpin: bool,
}

/// A place where a dynamic can be or a hairpin can start or end: an event, one of the small notes
/// before or after it, or a moment while it goes on
struct Stop {
    staff: usize,
    /// How large its dynamic and a word in place of a hairpin are
    scale: f32,
    dynamic: Option<LoudnessSign>,
    dynamic_ink: Ink,
    dynamic_side: Option<Side>,
    /// Where its letters are from `start`, in hundredths of a staff space, when the music says so;
    /// otherwise `center` says it
    dynamic_start: Option<i32>,
    /// Which point of them is at `center`, from -100 to 100
    dynamic_alignment: i32,
    padding: Option<u32>,
    center: f32,
    hairpin: Option<HairpinStyle>,
    hairpin_ink: Ink,
    hairpin_side: Option<Side>,
    /// Where a hairpin starts that has no dynamic before it
    start: f32,
    ends_hairpin: bool,
    /// Where a wedge ends that has no dynamic after it, and starts no other one there
    wedge_end: f32,
    /// The barline that a wedge ends at instead of here
    barline_before: Option<f32>,
}

impl Stop {
    fn all_of(event: &EventBox) -> Vec<Stop> {
        let mut stops: Vec<Stop> = Vec::new();
        for sign in &event.signs_before {
            stops.push(Stop::small(event, sign));
        }
        let has_grace = event.graces_left < event.start;
        stops.push(Stop {
            staff: event.staff,
            scale: event.scale,
            dynamic: event.dynamic.clone(),
            dynamic_ink: event.dynamic_ink,
            dynamic_side: event.dynamic_side,
            dynamic_start: event.dynamic_start,
            dynamic_alignment: event.dynamic_alignment,
            padding: event.dynamic_padding,
            center: event.dynamic_center(),
            hairpin: event.hairpin.clone(),
            hairpin_ink: event.hairpin_ink,
            hairpin_side: event.hairpin_side,
            start: event.start,
            ends_hairpin: event.ends_hairpin,
            wedge_end: if event.is_rest() {
                event.start
            } else {
                event.right
            },
            barline_before: event.barline_before.filter(|_| !has_grace),
        });
        for sign in &event.signs_later {
            stops.push(Stop::small(event, sign));
        }
        for sign in &event.signs_after {
            stops.push(Stop::small(event, sign));
        }
        stops
    }

    fn small(event: &EventBox, sign: &SmallSign) -> Stop {
        Stop {
            staff: event.staff,
            scale: sign.scale,
            dynamic: sign.dynamic.clone(),
            dynamic_ink: sign.dynamic_ink,
            dynamic_side: sign.dynamic_side,
            dynamic_start: sign.dynamic_start,
            dynamic_alignment: sign.dynamic_alignment,
            padding: sign.dynamic_padding,
            center: sign.center,
            hairpin: sign.hairpin.clone(),
            hairpin_ink: sign.hairpin_ink,
            hairpin_side: sign.hairpin_side,
            start: sign.left,
            ends_hairpin: sign.ends_hairpin,
            wedge_end: sign.right,
            barline_before: None,
        }
    }
}

impl Engraver {
    /// Draws the dynamics and hairpins of these events, which are those of one voice in the system,
    /// under or over all that is in the `room` of their staff, and adds what they take to it and to
    /// their boxes; `open` is the hairpin that comes from the system before; returns the one that
    /// goes on in the next system
    pub(super) fn dynamics(
        &self,
        canvas: &mut Canvas,
        system: &System,
        room: &mut [Vec<ChangeBox>],
        events: &mut [EventBox],
        open: Option<OpenHairpin>,
        end: SystemEnd,
    ) -> Option<Option<OpenHairpin>> {
        if events.is_empty() {
            return Some(open);
        }
        let lines = system.lines;
        let space = lines.space;
        let gap = HAIRPIN_GAP * space;
        let mut open: Option<Open> = open.map(|open| Open {
            hairpin: open.style,
            side: open.side,
            padding: open.padding,
            scale: 1.0,
            from_x: events[0].left - FROM_BEFORE * space,
            is_from_before: true,
            is_after_letters: false,
            ink: open.ink,
        });
        let mut over = Row::new(Side::Above);
        let mut under = Row::new(Side::Below);
        let mut stops: Vec<Stop> = Vec::new();
        for event in events.iter() {
            stops.extend(Stop::all_of(event));
        }
        for (index, stop) in stops.iter().enumerate() {
            // What says nothing about its side goes on where the hairpin before it was
            let side_before = open.as_ref().map(|open| open.side);
            let dynamic_side = stop.dynamic_side.or(side_before).unwrap_or(Side::Below);
            let hairpin_side = match stop.hairpin_side {
                Some(side) => side,
                None => dynamic_side,
            };
            if let Some(open) = &open {
                row_on(open.side, &mut over, &mut under).include(stop.staff, open.padding);
            }
            if stop.dynamic.is_some() {
                row_on(dynamic_side, &mut over, &mut under).include(stop.staff, stop.padding);
            }
            if stop.hairpin.is_some() {
                row_on(hairpin_side, &mut over, &mut under).include(stop.staff, stop.padding);
            }
            let letters = match &stop.dynamic {
                Some(sign) => {
                    let mut letters = self.letters(space, sign, stop.center, stop.scale)?;
                    if let Some(from) = stop.dynamic_start {
                        letters.start_at(stop.start + from as f32 / 100.0 * space);
                    } else if stop.dynamic_alignment != 0 {
                        let width = letters.right - letters.left;
                        letters
                            .start_at(stop.center - before_middle(width, stop.dynamic_alignment));
                    }
                    Some(letters)
                }
                None => None,
            };
            if stop.ends_hairpin
                && let Some(mut ended) = open.take()
            {
                let is_wedge = matches!(ended.hairpin, HairpinStyle::Wedge { .. });
                let stops_at_barline = matches!(
                    ended.hairpin,
                    HairpinStyle::Wedge {
                        goes_over_barline: false,
                        ..
                    }
                );
                let mut is_before_letters = false;
                let mut to_x = match &letters {
                    _ if stops_at_barline && let Some(barline) = stop.barline_before => {
                        barline - BEFORE_BARLINE * space
                    }
                    Some(letters) => {
                        is_before_letters = is_wedge;
                        letters.left - gap
                    }
                    None if stop.hairpin.is_some() => stop.start - gap,
                    None if !is_wedge => stop.start - gap,
                    None => stop.wedge_end,
                };
                if is_wedge {
                    let ends = u32::from(ended.is_after_letters) + u32::from(is_before_letters);
                    let more = gap_to_letters(to_x - ended.from_x, ends, space);
                    if ended.is_after_letters {
                        ended.from_x += more;
                    }
                    if is_before_letters {
                        to_x -= more;
                    }
                }
                if !(ended.is_from_before && index == 0) {
                    let row = row_on(ended.side, &mut over, &mut under);
                    self.add_hairpin(row, lines, &ended, to_x, true)?;
                }
            }
            let mut from_x = stop.start;
            let is_after_letters = letters.is_some();
            if let Some(mut letters) = letters {
                letters.ink = stop.dynamic_ink;
                from_x = letters.right + gap;
                row_on(dynamic_side, &mut over, &mut under)
                    .letters
                    .push(letters);
            }
            if let Some(hairpin) = &stop.hairpin {
                open = Some(Open {
                    hairpin: hairpin.clone(),
                    side: hairpin_side,
                    padding: stop.padding,
                    scale: stop.scale,
                    from_x,
                    is_from_before: false,
                    is_after_letters,
                    // A word such as cresc. is a different sign from a wedge
                    ink: match hairpin {
                        HairpinStyle::Wedge { .. } => stop.hairpin_ink,
                        HairpinStyle::Word { .. } => Ink::PLAIN,
                    },
                });
            }
            if open.is_none() {
                self.row(canvas, system, room, events, &over)?;
                self.row(canvas, system, room, events, &under)?;
                over = Row::new(Side::Above);
                under = Row::new(Side::Below);
            }
        }
        if let Some(open) = &open {
            let to_x = match open.hairpin {
                HairpinStyle::Wedge { .. } if end.ends_hairpin => {
                    end.barline - BEFORE_BARLINE * space
                }
                _ => end.x - gap,
            };
            let row = row_on(open.side, &mut over, &mut under);
            self.add_hairpin(row, lines, open, to_x, end.ends_hairpin)?;
            self.row(canvas, system, room, events, &over)?;
            self.row(canvas, system, room, events, &under)?;
        }
        Some(open.map(|open| OpenHairpin {
            style: open.hairpin,
            side: open.side,
            padding: open.padding,
            ink: open.ink,
        }))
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
        match &open.hairpin {
            HairpinStyle::Wedge { hairpin, .. } => {
                let wedge = wedge(open, *hairpin, to_x, ends_here, lines.scale * lines.space);
                row.wedges.push((wedge, open.ink));
            }
            HairpinStyle::Word { line, .. } if open.is_from_before => row.dashed.push(Dashed {
                word: None,
                line: *line,
                scale: open.scale,
                from_x: open.from_x,
                word_end: open.from_x,
                to_x,
                low: 0.0,
            }),
            HairpinStyle::Word { word, line } => {
                let size = self.hairpin_word(lines, word, open.scale)?;
                row.dashed.push(Dashed {
                    word: Some(word.clone()),
                    line: *line,
                    scale: open.scale,
                    from_x: open.from_x,
                    word_end: open.from_x + size.right,
                    to_x,
                    low: size.low,
                });
            }
        }
        Some(())
    }

    /// Around all glyphs of a dynamic, when the first one is drawn at 0
    pub(super) fn dynamic_bounds(&self, dynamic: Dynamic) -> Option<Bounds> {
        let mut all: Option<Bounds> = None;
        let mut x = 0.0;
        for glyph in smufl::dynamic(dynamic).chars() {
            let own = self.outline(glyph)?.bounds;
            all = Some(match all {
                None => own,
                Some(before) => Bounds {
                    x_min: before.x_min.min(x + own.x_min),
                    y_min: before.y_min.min(own.y_min),
                    x_max: before.x_max.max(x + own.x_max),
                    y_max: before.y_max.max(own.y_max),
                },
            });
            x += self.advance(glyph)?;
        }
        all
    }

    pub(super) fn letters(
        &self,
        staff_space: f32,
        sign: &LoudnessSign,
        center: f32,
        scale: f32,
    ) -> Option<DynamicText> {
        let size = self.loudness_box(staff_space, sign, scale)?;
        let half_width = (size.right - size.left) / 2.0;
        Some(DynamicText {
            sign: sign.clone(),
            scale,
            left: center - half_width,
            right: center + half_width,
            low: size.low,
            high: size.high,
            ink: Ink::PLAIN,
        })
    }

    /// Draws a row as near as it can be to what is on its staff, and adds the room it takes
    fn row(
        &self,
        canvas: &mut Canvas,
        system: &System,
        room: &mut [Vec<ChangeBox>],
        events: &mut [EventBox],
        row: &Row,
    ) -> Option<()> {
        let space = system.lines.space;
        let Some(staff) = row.staff else {
            return Some(());
        };
        if row.letters.is_empty() && row.wedges.is_empty() && row.dashed.is_empty() {
            return Some(());
        }
        // The f is the tallest letter: with room for it, all stand equally low under equal notes
        let tallest = self.dynamic_bounds(Dynamic::F)?;
        let letter_height = tallest.y_max;
        let wedge_low = (HAIRPIN_MIDDLE - HAIRPIN_OPEN / 2.0) * space;
        let mut things: Vec<Thing> = Vec::new();
        for letters in &row.letters {
            things.push(Thing {
                left: letters.left,
                right: letters.right,
                low: letters.low,
                high: letters.high.max(letter_height),
            });
        }
        for (wedge, _) in &row.wedges {
            things.push(Thing {
                left: wedge.from_x,
                right: wedge.to_x,
                low: wedge_low,
                high: letter_height,
            });
        }
        for dashed in &row.dashed {
            things.push(Thing {
                left: dashed.from_x,
                right: dashed.to_x.max(dashed.word_end),
                low: dashed.low,
                high: letter_height,
            });
        }

        let bottom_line = system.staves[staff];
        let padding = row.padding.map(|padding| padding as f32 / 100.0);
        let clearance = padding.unwrap_or(CLEARANCE) * space;
        let mut y = match (row.side, padding) {
            (Side::Above, None) => system.top_line(staff) + OVER_STAFF * space,
            (Side::Below, None) => bottom_line - FROM_STAFF * space,
            (Side::Above, Some(_)) => system.top_line(staff) + clearance - tallest.y_min,
            (Side::Below, Some(_)) => bottom_line - clearance - letter_height,
        };
        let is_row = system.lines_of(staff).is_row();
        let has_words = row.letters.iter().any(|letters| !letters.sign.has_room());
        if is_row {
            // There all of them are at one height, whatever else is there, except for words
            y = bottom_line - HAIRPIN_MIDDLE * space;
        }
        for thing in &things {
            if is_row && !has_words {
                break;
            }
            y = match row.side {
                Side::Above => {
                    let high = highest(&[], &room[staff], thing.left, thing.right);
                    y.max(high + clearance - thing.low.min(tallest.y_min))
                }
                Side::Below => {
                    let low = lowest(&[], &room[staff], thing.left, thing.right);
                    y.min(low - clearance - thing.high)
                }
            };
        }
        for letters in &row.letters {
            canvas.dip(letters.ink);
            self.draw_loudness(
                canvas,
                space,
                &letters.sign,
                (letters.left, y),
                letters.scale,
            )?;
            canvas.hide(false);
        }
        for (wedge, ink) in &row.wedges {
            let middle = y + HAIRPIN_MIDDLE * space;
            canvas.dip(*ink);
            canvas.hairpin(wedge, middle, HAIRPIN_THICKNESS * space);
            canvas.hide(false);
        }
        for dashed in &row.dashed {
            let mut x = dashed.from_x;
            if let Some(word) = &dashed.word {
                self.draw_hairpin_word(canvas, space, word, (x, y), dashed.scale)?;
                x = dashed.word_end + DASH_GAP * space;
            }
            let middle = y + HAIRPIN_MIDDLE * space;
            if dashed.line == LineStyle::Solid && x < dashed.to_x {
                canvas.line(x, dashed.to_x, middle, DASH_THICKNESS * space);
            }
            while dashed.line == LineStyle::Dashed && x + DASH * space <= dashed.to_x {
                canvas.line(x, x + DASH * space, middle, DASH_THICKNESS * space);
                x += (DASH + DASH_GAP) * space;
            }
        }
        for event in events.iter_mut() {
            for thing in &things {
                if event.staff == staff && event.left < thing.right && event.right > thing.left {
                    event.include(match row.side {
                        Side::Above => y + thing.high,
                        Side::Below => y + thing.low,
                    });
                }
            }
        }
        for thing in things {
            room[staff].push(ChangeBox {
                left: thing.left,
                right: thing.right,
                low: y + thing.low,
                high: y + thing.high,
            });
        }
        Some(())
    }
}

/// How much of letters that are so wide is to the left of the middle of their note, when this point
/// of them is there: -100 is their start, 0 their middle and 100 their end
pub(super) fn before_middle(width: f32, alignment: i32) -> f32 {
    width * (1.0 + alignment as f32 / 100.0) / 2.0
}

fn row_on<'a>(side: Side, over: &'a mut Row, under: &'a mut Row) -> &'a mut Row {
    match side {
        Side::Above => over,
        Side::Below => under,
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
