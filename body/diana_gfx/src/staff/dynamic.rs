//! Dynamics, such as p and mf, and hairpins or words such as cresc., under their notes
//! or over them

use diana_glyph_spi::Bounds;
use diana_music::{Dynamic, Event, Hairpin, HairpinWord, Side};

use super::System;
use super::canvas::{Canvas, Wedge};
use super::event_box::{ChangeBox, EventBox, SmallSign, highest, lowest};
use super::line::LineGroup;
use super::text::{TextBox, text};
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
const HAIRPIN_GAP: f32 = 0.4;
/// Between a wedge that ends at the first note after a barline and that barline
const BEFORE_BARLINE: f32 = 0.75;
const MIN_HAIRPIN: f32 = 1.8;
const MIN_SMALL_HAIRPIN: f32 = 1.2;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// The line after a word, at the height of the middle of a hairpin: from the end of one dash to the
/// start of the next, and from the word to the first one
const DASH: f32 = 0.6;
const DASH_GAP: f32 = 1.0;
const DASH_THICKNESS: f32 = 0.11;

#[derive(Clone, Copy)]
pub(super) enum HairpinStyle {
    Wedge(Hairpin),
    Word(HairpinWord),
}

impl HairpinStyle {
    pub(super) fn of(event: &Event) -> Option<HairpinStyle> {
        match event.hairpin_word() {
            Some(word) => Some(HairpinStyle::Word(word)),
            None => event.hairpin().map(HairpinStyle::Wedge),
        }
    }
}

/// A hairpin that goes on in the next system
#[derive(Clone, Copy)]
pub(super) struct OpenHairpin {
    style: HairpinStyle,
    side: Side,
    is_hidden: bool,
}

struct DynamicText {
    dynamic: Dynamic,
    scale: f32,
    left: f32,
    right: f32,
    /// How far they reach under the line they stand on, so below 0
    low: f32,
    is_hidden: bool,
}

/// Dynamics and hairpins that follow each other, all at one height
struct Row {
    side: Side,
    /// The lowest staff that has one of their notes, as they are under that one, or the highest one
    /// when they are over it; None before the first one
    staff: Option<usize>,
    letters: Vec<DynamicText>,
    wedges: Vec<Wedge>,
    /// Those that have only their room
    hidden_wedges: Vec<Wedge>,
    dashed: Vec<Dashed>,
}

impl Row {
    fn new(side: Side) -> Row {
        Row {
            side,
            staff: None,
            letters: Vec::new(),
            wedges: Vec::new(),
            hidden_wedges: Vec::new(),
            dashed: Vec::new(),
        }
    }

    fn include(&mut self, staff: usize) {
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
    word: Option<HairpinWord>,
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
    /// How large its word is, if it is one
    scale: f32,
    from_x: f32,
    is_from_before: bool,
    is_hidden: bool,
}

#[derive(Clone, Copy)]
pub(super) struct SystemEnd {
    pub(super) x: f32,
    /// Where its last barline starts
    pub(super) barline: f32,
    pub(super) ends_hairpin: bool,
}

/// A place where a dynamic can be or a hairpin can start or end: an event, one of the small notes
/// before or after it, or a moment while it goes on
struct Stop {
    staff: usize,
    /// How large its dynamic and a word in place of a hairpin are
    scale: f32,
    dynamic: Option<Dynamic>,
    hides_dynamic: bool,
    dynamic_side: Option<Side>,
    center: f32,
    hairpin: Option<HairpinStyle>,
    hides_hairpin: bool,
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
    /// Those of an event, from left to right
    fn all_of(event: &EventBox) -> Vec<Stop> {
        let mut stops: Vec<Stop> = Vec::new();
        for sign in &event.signs_before {
            stops.push(Stop::small(event, sign));
        }
        let has_grace = event.graces_left < event.start;
        stops.push(Stop {
            staff: event.staff,
            scale: event.scale,
            dynamic: event.dynamic,
            hides_dynamic: event.hides_dynamic,
            dynamic_side: event.dynamic_side,
            center: event.dynamic_center(),
            hairpin: event.hairpin,
            hides_hairpin: event.hides_hairpin,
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
            dynamic: sign.dynamic,
            hides_dynamic: sign.hides_dynamic,
            dynamic_side: sign.dynamic_side,
            center: sign.center,
            hairpin: sign.hairpin,
            hides_hairpin: sign.hides_hairpin,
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
            scale: 1.0,
            from_x: events[0].left - FROM_BEFORE * space,
            is_from_before: true,
            is_hidden: open.is_hidden,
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
            if let Some(side) = side_before {
                row_on(side, &mut over, &mut under).include(stop.staff);
            }
            if stop.dynamic.is_some() {
                row_on(dynamic_side, &mut over, &mut under).include(stop.staff);
            }
            if stop.hairpin.is_some() {
                row_on(hairpin_side, &mut over, &mut under).include(stop.staff);
            }
            let letters = match stop.dynamic {
                Some(dynamic) => Some(self.letters(dynamic, stop.center, stop.scale)?),
                None => None,
            };
            if stop.ends_hairpin
                && let Some(ended) = open.take()
            {
                let is_wedge = matches!(ended.hairpin, HairpinStyle::Wedge(_));
                let to_x = match &letters {
                    _ if is_wedge && let Some(barline) = stop.barline_before => {
                        barline - BEFORE_BARLINE * space
                    }
                    Some(letters) => letters.left - gap,
                    None if stop.hairpin.is_some() => stop.start - gap,
                    None if !is_wedge => stop.start - gap,
                    None => stop.wedge_end,
                };
                if !(ended.is_from_before && index == 0) {
                    let row = row_on(ended.side, &mut over, &mut under);
                    self.add_hairpin(row, lines, &ended, to_x, true)?;
                }
            }
            let mut from_x = stop.start;
            if let Some(mut letters) = letters {
                letters.is_hidden = stop.hides_dynamic;
                from_x = letters.right + gap;
                row_on(dynamic_side, &mut over, &mut under)
                    .letters
                    .push(letters);
            }
            if let Some(hairpin) = stop.hairpin {
                open = Some(Open {
                    hairpin,
                    side: hairpin_side,
                    scale: stop.scale,
                    from_x,
                    is_from_before: false,
                    // A word such as cresc. is a different sign from a wedge
                    is_hidden: stop.hides_hairpin && matches!(hairpin, HairpinStyle::Wedge(_)),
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
                HairpinStyle::Wedge(_) if end.ends_hairpin => end.barline - BEFORE_BARLINE * space,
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
            is_hidden: open.is_hidden,
        }))
    }

    /// The room that the shortest one needs; `scale` is how large its word is
    pub(super) fn hairpin_room(
        &self,
        lines: LineGroup,
        hairpin: HairpinStyle,
        scale: f32,
    ) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge(_) => MIN_HAIRPIN * lines.space,
            HairpinStyle::Word(word) => self.hairpin_word(lines, word, scale)?.right,
        };
        Some(length + 2.0 * HAIRPIN_GAP * lines.space)
    }

    /// How far the hairpin that starts at a grace note reaches from the left of its head, which is
    /// `head` wide, when a dynamic or another hairpin comes right after it at `next`
    pub(super) fn small_hairpin_end(
        &self,
        lines: LineGroup,
        event: &Event,
        head: f32,
        next: Option<&Event>,
    ) -> Option<f32> {
        let Some(hairpin) = HairpinStyle::of(event) else {
            return Some(0.0);
        };
        if next.is_some_and(|next| next.dynamic().is_none() && next.hairpin().is_none()) {
            return Some(0.0);
        }
        let mut end = self.small_hairpin_room(lines, hairpin)?;
        if let Some(dynamic) = event.dynamic() {
            end += self.letters(dynamic, head / 2.0, 1.0)?.right + HAIRPIN_GAP * lines.space;
        }
        if let Some(dynamic) = next.and_then(Event::dynamic) {
            end += (-self.letters(dynamic, head / 2.0, 1.0)?.left).max(0.0);
        }
        Some(end)
    }

    /// The same without what is around it, but for a gap at its end
    fn small_hairpin_room(&self, lines: LineGroup, hairpin: HairpinStyle) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge(_) => MIN_SMALL_HAIRPIN * lines.space,
            HairpinStyle::Word(word) => self.hairpin_word(lines, word, 1.0)?.right,
        };
        Some(length + HAIRPIN_GAP * lines.space)
    }

    /// How far the words in place of hairpins at these grace notes reach to the right; None without
    /// any
    pub(super) fn small_word_end(
        &self,
        lines: LineGroup,
        signs: &[SmallSign],
    ) -> Option<Option<f32>> {
        let mut end: Option<f32> = None;
        for sign in signs {
            if let Some(hairpin @ HairpinStyle::Word(_)) = sign.hairpin {
                let from = match sign.dynamic {
                    Some(dynamic) => {
                        self.letters(dynamic, sign.center, 1.0)?.right + HAIRPIN_GAP * lines.space
                    }
                    None => sign.left,
                };
                end = Some(from + self.small_hairpin_room(lines, hairpin)?);
            }
        }
        Some(end)
    }

    fn hairpin_word(&self, lines: LineGroup, word: HairpinWord, scale: f32) -> Option<TextBox> {
        let font = self.fonts.italic_text.as_ref();
        let space = scale * lines.space;
        text(&mut Canvas::new(), font, word.text(), 0.0, 0.0, space)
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
                let wedge = wedge(open, hairpin, to_x, ends_here, lines.space);
                if open.is_hidden {
                    row.hidden_wedges.push(wedge);
                } else {
                    row.wedges.push(wedge);
                }
            }
            HairpinStyle::Word(_) if open.is_from_before => row.dashed.push(Dashed {
                word: None,
                scale: open.scale,
                from_x: open.from_x,
                word_end: open.from_x,
                to_x,
                low: 0.0,
            }),
            HairpinStyle::Word(word) => {
                let size = self.hairpin_word(lines, word, open.scale)?;
                row.dashed.push(Dashed {
                    word: Some(word),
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

    fn letters(&self, dynamic: Dynamic, center: f32, scale: f32) -> Option<DynamicText> {
        let bounds = self.dynamic_bounds(dynamic)?;
        let half_width = scale * (bounds.x_max - bounds.x_min) / 2.0;
        Some(DynamicText {
            dynamic,
            scale,
            left: center - half_width,
            right: center + half_width,
            low: scale * bounds.y_min,
            is_hidden: false,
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
        if row.letters.is_empty()
            && row.wedges.is_empty()
            && row.hidden_wedges.is_empty()
            && row.dashed.is_empty()
        {
            return Some(());
        }
        // The f is the tallest letter: with room for it everywhere, all of them stand equally low
        // under equal notes
        let tallest = self.dynamic_bounds(Dynamic::F)?;
        let letter_height = tallest.y_max;
        let wedge_low = (HAIRPIN_MIDDLE - HAIRPIN_OPEN / 2.0) * space;
        let mut things: Vec<(f32, f32, f32)> = Vec::new();
        for letters in &row.letters {
            things.push((letters.left, letters.right, letters.low));
        }
        for wedge in row.wedges.iter().chain(&row.hidden_wedges) {
            things.push((wedge.from_x, wedge.to_x, wedge_low));
        }
        for dashed in &row.dashed {
            things.push((dashed.from_x, dashed.to_x.max(dashed.word_end), dashed.low));
        }

        let bottom_line = system.staves[staff];
        let mut y = match row.side {
            Side::Above => system.top_line(staff) + OVER_STAFF * space,
            Side::Below => bottom_line - FROM_STAFF * space,
        };
        let is_row = system.lines_of(staff).is_row();
        if is_row {
            // There all of them are at one height, whatever else is there
            y = bottom_line - HAIRPIN_MIDDLE * space;
        }
        for &(left, right, _) in &things {
            if is_row {
                break;
            }
            y = match row.side {
                Side::Above => {
                    let high = highest(&[], &room[staff], left, right);
                    y.max(high + CLEARANCE * space - tallest.y_min)
                }
                Side::Below => {
                    let low = lowest(&[], &room[staff], left, right);
                    y.min(low - CLEARANCE * space - letter_height)
                }
            };
        }
        for letters in &row.letters {
            let bounds = self.dynamic_bounds(letters.dynamic)?;
            let scale = letters.scale;
            let mut x = letters.left - scale * bounds.x_min;
            canvas.hide(letters.is_hidden);
            for glyph in smufl::dynamic(letters.dynamic).chars() {
                canvas.scaled_glyph(self, glyph, x, y, scale)?;
                x += scale * self.advance(glyph)?;
            }
            canvas.hide(false);
        }
        for wedge in &row.wedges {
            let middle = y + HAIRPIN_MIDDLE * space;
            canvas.hairpin(wedge, middle, HAIRPIN_THICKNESS * space);
        }
        for dashed in &row.dashed {
            let mut x = dashed.from_x;
            if let Some(word) = dashed.word {
                let font = self.fonts.italic_text.as_ref();
                text(canvas, font, word.text(), x, y, dashed.scale * space)?;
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
                if event.staff == staff && event.left < right && event.right > left {
                    event.include(match row.side {
                        Side::Above => y + letter_height,
                        Side::Below => y + low,
                    });
                }
            }
        }
        for (left, right, low) in things {
            room[staff].push(ChangeBox {
                left,
                right,
                low: y + low,
                high: y + letter_height,
            });
        }
        Some(())
    }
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
