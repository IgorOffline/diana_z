//! Notes, chords and rests: their glyphs, stems, ledger lines, dots, ties and slides

use diana_music::{Duration, Event, Length, Pitch, Side};

use super::arpeggio::arpeggio;
use super::beam::{
    BeamedNote, STEM_FROM_HEAD, STEM_THICKNESS, TREMOLO_FROM_HEAD, beam_group, extra_stem,
    own_stem_length, tremolo_from_end,
};
use super::canvas::Canvas;
use super::event_box::{EventBox, is_across};
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::placed::PlacedEvent;
use super::slide::{SlideEnd, slides};
use super::{System, Voice};
use crate::smufl::AUGMENTATION_DOT;
use crate::{Engraver, smufl};

/// From the middle line to a rest in one of several voices, in staff positions
const VOICE_REST: i32 = 4;

/// Between a head or rest and its first dot, in staff spaces
pub(super) const DOT_GAP: f32 = 0.3;
/// From one dot to the next
pub(super) const DOT_ADVANCE: f32 = 0.5;
/// How far a ledger line reaches out on both sides of its head, in staff spaces
const LEDGER_BEYOND_HEAD: f32 = 0.4;
/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;
/// The same in a chord, where the ties go between the heads and not over them
const CHORD_TIE_FROM_HEAD: f32 = 0.2;
/// Between a chord and its ties, in staff spaces
const CHORD_TIE_GAP: f32 = 0.15;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;
/// The second half in front of a chord, short enough to stay clear of the key signature
const CHORD_HALF_TIE: f32 = 1.2;

/// A tie to nothing or from nothing
const OPEN_TIE: f32 = 1.2;
/// The room that one takes beside a note and its dots or accidentals
pub(super) const OPEN_TIE_ROOM: f32 = OPEN_TIE + 2.0 * CHORD_TIE_GAP;

/// Where a tie begins, waiting for the note that it holds on to
#[derive(Clone, Copy)]
pub(super) struct TieStart {
    pitch: Pitch,
    /// The staff position of its head
    position: i32,
    /// Over the head, or after the dots
    over_x: f32,
    /// To the right of everything, for a tie from or to a chord
    beside_x: f32,
    y: f32,
    stem_up: bool,
    /// Which way it curves; None when its note is not in a chord, so the stems decide
    above: Option<bool>,
    /// That of one of several voices, which decides before all else
    side: Option<Side>,
    system: usize,
}

/// Where a note or rest goes
#[derive(Clone, Copy)]
pub(super) struct Spot {
    pub(super) x: f32,
    pub(super) staff: f32,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// Draws one note, chord or rest with its dots, and the ties and slides that end or
    /// start at it;
    /// returns how far it reaches to the right of `at.x`
    pub(super) fn event(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        voice: &mut Voice,
    ) -> Option<f32> {
        if layout.heads.is_empty() {
            let event = &layout.placed.event;
            let width = self.rest(canvas, system.lines, layout, at)?;
            let rest = self.outline(rest_glyph(event))?;
            let mut event_box = EventBox::new(system.lines, layout, at, rest.bounds.x_max);
            let y = rest_y(system.lines, layout, at);
            if !event.is_skip() {
                event_box.include(y + rest.bounds.y_min);
                event_box.include(y + rest.bounds.y_max);
            }
            voice.boxes.push(event_box);
            if let Some(role) = layout.placed.beam {
                let near = if event.is_skip() {
                    // There is nothing that the beam must stay away from
                    0.0
                } else if role.stem_up {
                    rest.bounds.y_max
                } else {
                    rest.bounds.y_min
                };
                voice.beam.push(BeamedNote {
                    stem_x: at.x + rest.bounds.x_max / 2.0,
                    stem_up: role.stem_up,
                    is_rest: true,
                    from_y: y + near,
                    stem_y: y + near,
                    beams: event.length().duration.beams(),
                    tremolo_lines: 0,
                    points_back: false,
                    event_box: voice.boxes.len() - 1,
                });
            }
            return Some(width);
        }
        self.note(canvas, system, layout, at, voice)
    }

    /// A note, or a chord on one stem
    fn note(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        voice: &mut Voice,
    ) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        let length = layout.placed.event.length();
        let mut signs_left = at.x;
        let mut signs_high = f32::NEG_INFINITY;
        for sign in &layout.signs {
            let y = lines.y(at.staff, sign.position);
            self.draw_sign(canvas, lines, sign, at, 1.0)?;
            signs_left = signs_left.min(at.x + sign.x);
            signs_high = signs_high.max(y + self.outline(sign.glyph)?.bounds.y_max);
        }

        let head = self.width(smufl::notehead(length.duration))?;
        let mut left = 0.0_f32;
        let mut right = 0.0_f32;
        for each in &layout.heads {
            left = left.min(each.x);
            right = right.max(each.x + head);
            ledger_lines(
                canvas,
                lines,
                at.x + each.x,
                at.staff,
                each.position,
                head,
                1.0,
            );
        }
        signs_left = signs_left.min(at.x + left);
        // Two voices have these in front of the heads and accidentals of both
        let mut front = at.x - layout.x - layout.reach - layout.front_gap;
        if layout.placed.event.has_arpeggio() {
            let (left, top) = arpeggio(canvas, lines, layout, at, front);
            signs_left = left;
            front = left;
            signs_high = signs_high.max(top);
        }
        if layout.placed.event.has_open_tie_before() {
            let from_x = front - (OPEN_TIE + CHORD_TIE_GAP) * space;
            signs_high = signs_high.max(open_ties(canvas, lines, layout, at, from_x));
            signs_left = from_x;
        }
        let mut event_box = EventBox::new(lines, layout, at, head);
        event_box.signs_left = signs_left;
        event_box.signs_high = signs_high;
        for side in [Side::Above, Side::Below] {
            // Those at the stem are beyond its end, with the outer marks
            if has_stem_on(&layout.placed.event, layout.stem_up, side) {
                continue;
            }
            if let Some(reach) = self.articulations(canvas, lines, layout, at, head, side)? {
                event_box.include(reach);
            }
        }
        voice.boxes.push(event_box);
        let mut width = right.max(self.heads_and_stem(canvas, system, layout, at, voice)?);

        // The next ties start after the dots, or at the heads when there are none
        let mut over_x = at.x + 0.75 * head;
        let mut beside_x = at.x + right + CHORD_TIE_GAP * space;
        if length.dots > 0 {
            let dot_x = at.x + layout.dots_left + DOT_GAP * space;
            let mut end = dot_x;
            for &position in &layout.dots {
                let y = lines.y(at.staff, position);
                end = self.dots(canvas, length, dot_x, y, space)?;
            }
            width = width.max(end - at.x);
            over_x = end;
            beside_x = end;
        }

        if layout.placed.event.has_open_tie_after() {
            let after_heads = at.x + layout.dots_left + CHORD_TIE_GAP * space;
            open_ties(canvas, lines, layout, at, beside_x.max(after_heads));
        }

        let mut heads: Vec<f32> = Vec::new();
        for pitch in layout.placed.event.pitches() {
            for each in &layout.heads {
                if each.pitch == *pitch {
                    heads.push(lines.y(0.0, each.position));
                }
            }
        }
        let slide_end = SlideEnd {
            // A note that stands aside has the head of another voice in front of it
            x: signs_left.min(at.x - layout.x),
            heads,
            staff: at.staff,
            system: system.index,
        };
        if let Some(start) = voice.slide.take() {
            slides(canvas, system, &start, &slide_end);
        }
        if layout.placed.event.slides() {
            voice.slide = Some(SlideEnd {
                x: (at.x + layout.dots_left).max(if length.dots > 0 { over_x } else { at.x }),
                ..slide_end
            });
        }

        let before_signs_x = if layout.signs.is_empty() {
            None
        } else {
            Some(signs_left - CHORD_TIE_GAP * space)
        };
        for (index, each) in layout.heads.iter().enumerate() {
            let above = chord_tie_above(layout, index);
            let end = TieEnd {
                position: each.position,
                over_x: at.x + 0.25 * head,
                beside_x: at.x + left - CHORD_TIE_GAP * space,
                before_signs_x,
                y: lines.y(at.staff, each.position),
                stem_up: layout.stem_up,
                above,
            };
            for start in &voice.ties {
                if start.pitch == each.pitch {
                    draw_tie(canvas, system, *start, end);
                }
            }
        }
        voice.ties.clear();
        if layout.placed.event.is_tied() {
            for (index, each) in layout.heads.iter().enumerate() {
                voice.ties.push(TieStart {
                    pitch: each.pitch,
                    position: each.position,
                    over_x,
                    beside_x,
                    y: lines.y(at.staff, each.position),
                    stem_up: layout.stem_up,
                    above: chord_tie_above(layout, index),
                    side: layout.placed.event.side(diana_music::Sign::Tie),
                    system: system.index,
                });
            }
        }
        Some(width)
    }

    /// Returns how far they reach to the right of `at.x`
    ///
    /// A beamed note waits in the part until the last of its group draws the stems and beams
    fn heads_and_stem(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        voice: &mut Voice,
    ) -> Option<f32> {
        let lines = system.lines;
        let duration = layout.placed.event.length().duration;
        let tremolo_lines = layout.placed.event.tremolo_lines();
        if layout.heads.len() == 1 && layout.placed.beam.is_none() && tremolo_lines == 0 {
            // A single glyph has the head, the stem and the flag; a tremolo may need a longer stem
            let note = smufl::staff_note(duration, layout.stem_up);
            let y = lines.y(at.staff, layout.heads[0].position);
            return canvas.glyph(self, note, at.x, y);
        }

        let notehead = smufl::notehead(duration);
        for each in &layout.heads {
            let y = lines.y(at.staff, each.position);
            canvas.glyph(self, notehead, at.x + each.x, y)?;
        }
        if !duration.has_stem() {
            return self.tremolo_without_stem(canvas, lines, layout, at, voice);
        }
        let stem = stem(
            lines,
            layout,
            at,
            self.width(notehead)?,
            voice.boxes.len() - 1,
        );
        let role = match layout.placed.beam {
            Some(role) => role,
            None => return self.chord_stem(canvas, lines, layout, at, stem),
        };
        voice.beam.push(stem);
        if role.last {
            let is_across = is_across(&voice.boxes[voice.beam[0].event_box..]);
            let middle = if !is_across {
                at.staff + lines.height() / 2.0
            } else if role.stem_up {
                // No staff has a middle line that all of them could reach
                f32::NEG_INFINITY
            } else {
                f32::INFINITY
            };
            let ends = beam_group(canvas, lines.space, middle, &voice.beam);
            for (note, end) in voice.beam.iter().zip(ends) {
                // How far the staves are apart does not depend on what goes from one to another
                if !(is_across && system.is_trial) {
                    voice.boxes[note.event_box].include(end);
                }
                self.tremolo_on_stem(canvas, lines.space, note, end, true)?;
            }
            voice.beam.clear();
        }
        Some(0.0)
    }

    /// The stem of a chord or a note with a tremolo, without a beam, and its flag; returns how far
    /// they reach
    fn chord_stem(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        stem: BeamedNote,
    ) -> Option<f32> {
        // Like a beamed one, it reaches the middle line at least
        let middle = at.staff + lines.height() / 2.0;
        let length = own_stem_length(stem.beams, stem.tremolo_lines) * lines.space;
        let end = if layout.stem_up {
            (stem.stem_y + length).max(middle)
        } else {
            (stem.stem_y - length).min(middle)
        };
        let thickness = STEM_THICKNESS * lines.space;
        canvas.rect(
            stem.stem_x,
            stem.from_y.min(end),
            thickness,
            (end - stem.from_y).abs(),
        );
        let mut reach = thickness;
        let duration = layout.placed.event.length().duration;
        if let Some(flag) = smufl::flag(duration, layout.stem_up) {
            // The font has the flags where a sixteenth's stem ends, and the third and fourth beyond
            let extra = extra_stem(stem.beams) * lines.space;
            let flag_y = if layout.stem_up {
                end - extra
            } else {
                end + extra
            };
            reach = canvas.glyph(self, flag, stem.stem_x, flag_y)?;
        }
        let tremolo = self.tremolo_on_stem(canvas, lines.space, &stem, end, false)?;
        Some(stem.stem_x + reach.max(tremolo) - at.x)
    }

    /// The lines of a tremolo through a stem that ends at `end`, in the middle between the head and
    /// the beams, or next to the head when flags hang down beside the stem; returns how far
    /// they reach to the right of the stem, 0 without any
    fn tremolo_on_stem(
        &self,
        canvas: &mut Canvas,
        space: f32,
        stem: &BeamedNote,
        end: f32,
        has_beam: bool,
    ) -> Option<f32> {
        let Some(glyph) = smufl::tremolo(stem.tremolo_lines) else {
            return Some(0.0);
        };
        let toward = (end - stem.stem_y).signum() * space;
        let near = stem.stem_y + toward * TREMOLO_FROM_HEAD;
        let far = end - toward * tremolo_from_end(stem.beams);
        let bounds = self.outline(glyph)?.bounds;
        let y = if stem.beams > 0 && !has_beam {
            near + toward.signum() * (bounds.y_max - bounds.y_min) / 2.0
        } else {
            (near + far) / 2.0
        };
        self.tremolo(canvas, glyph, stem.stem_x + STEM_THICKNESS * space / 2.0, y)?;
        Some((bounds.x_max - bounds.x_min) / 2.0)
    }

    /// The lines of a whole note's tremolo, over or under its heads where a stem would be; returns
    /// 0, as they do not reach beyond the heads
    fn tremolo_without_stem(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        voice: &mut Voice,
    ) -> Option<f32> {
        let Some(glyph) = smufl::tremolo(layout.placed.event.tremolo_lines()) else {
            return Some(0.0);
        };
        let bounds = self.outline(glyph)?.bounds;
        let height = bounds.y_max - bounds.y_min;
        let away = TREMOLO_FROM_HEAD * lines.space + height / 2.0;
        let y = if layout.stem_up {
            lines.y(at.staff, layout.heads[layout.heads.len() - 1].position) + away
        } else {
            lines.y(at.staff, layout.heads[0].position) - away
        };
        let head = self.width(smufl::notehead(layout.placed.event.length().duration))?;
        self.tremolo(canvas, glyph, at.x + head / 2.0, y)?;
        let event_box = voice.boxes.last_mut()?;
        event_box.include(y - height / 2.0);
        event_box.include(y + height / 2.0);
        Some(0.0)
    }

    /// Draws them with their middle at x and y
    fn tremolo(&self, canvas: &mut Canvas, glyph: char, x: f32, y: f32) -> Option<()> {
        let bounds = self.outline(glyph)?.bounds;
        canvas.glyph(
            self,
            glyph,
            x - (bounds.x_min + bounds.x_max) / 2.0,
            y - (bounds.y_min + bounds.y_max) / 2.0,
        )?;
        Some(())
    }

    /// A rest for a whole bar, in the middle between `left` and `right`; `start` is where a note at
    /// the start of its bar would be
    pub(super) fn bar_rest(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        start: Spot,
        (left, right): (f32, f32),
        voice: &mut Voice,
    ) -> Option<()> {
        let width = self.width(rest_glyph(&layout.placed.event))?;
        let at = Spot {
            x: (left + right - width) / 2.0,
            staff: start.staff,
        };
        self.event(canvas, system, layout, at, voice)?;
        voice.boxes.last_mut()?.start = start.x;
        Some(())
    }

    /// One that is not drawn takes as much room as another one
    fn rest(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
    ) -> Option<f32> {
        let event = &layout.placed.event;
        let space = lines.space;
        let length = event.length();
        let glyph = rest_glyph(event);
        if event.is_skip() {
            return self.width(glyph);
        }
        let y = rest_y(lines, layout, at);
        let width = canvas.glyph(self, glyph, at.x, y)?;
        let needs_line = glyph == smufl::staff_rest(Duration::Whole)
            || glyph == smufl::staff_rest(Duration::Half);
        if needs_line && layout.rest_position.abs() > lines.middle_position() {
            let beyond = LEDGER_BEYOND_HEAD * space;
            canvas.line(at.x - beyond, at.x + width + beyond, y, lines.thickness);
        }
        if length.dots == 0 {
            return Some(width);
        }
        let dot_x = at.x + width + DOT_GAP * space;
        // Next to the highest hook, which is a space higher for every two more of them
        let dot_space = match length.duration.beams() {
            0..=2 => 0.5,
            3..=4 => 1.5,
            _ => 2.5,
        };
        // That of a whole rest is under the line that it hangs from
        let under = if glyph == smufl::staff_rest(Duration::Whole) {
            space
        } else {
            0.0
        };
        let dot_y = y - under + dot_space * space;
        let end = self.dots(canvas, length, dot_x, dot_y, space)?;
        Some(width.max(end - at.x))
    }

    /// Draws the length's dots from `x`; returns where the last one ends
    fn dots(&self, canvas: &mut Canvas, length: Length, x: f32, y: f32, space: f32) -> Option<f32> {
        let mut end = x;
        for dot in 0..length.dots {
            let dot_x = x + dot as f32 * DOT_ADVANCE * space;
            end = dot_x + canvas.glyph(self, AUGMENTATION_DOT, dot_x, y)?;
        }
        Some(end)
    }
}

pub(super) fn rest_glyph(rest: &Event) -> char {
    match rest.fills_bar_of() {
        Some(time) => smufl::bar_rest(time),
        None => smufl::staff_rest(rest.length().duration),
    }
}

/// How far a rest is over the middle line, in staff positions: a whole one hangs from the line
/// above it, and the others are centered on it; that of one of several voices is higher or lower
pub(super) fn rest_position(placed: &PlacedEvent) -> i32 {
    match placed.side {
        Some(Side::Above) => VOICE_REST,
        Some(Side::Below) => -VOICE_REST,
        None if rest_glyph(&placed.event) == smufl::staff_rest(Duration::Whole) => 2,
        None => 0,
    }
}

/// The height that a rest is drawn at
fn rest_y(lines: LineGroup, layout: &Layout, at: Spot) -> f32 {
    lines.y(at.staff, lines.middle_position() + layout.rest_position)
}

/// Where the stem of a beamed note or a chord starts; `head` is how wide its heads are,
/// and `event_box` the index of its box in the part
fn stem(lines: LineGroup, layout: &Layout, at: Spot, head: f32, event_box: usize) -> BeamedNote {
    let lowest = lines.y(at.staff, layout.heads[0].position);
    let highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
    let from_head = STEM_FROM_HEAD * lines.space;
    let beams = layout.placed.event.length().duration.beams();
    let tremolo_lines = layout.placed.event.tremolo_lines();
    let points_back = match layout.placed.beam {
        Some(role) => role.points_back,
        None => false,
    };
    if layout.stem_up {
        BeamedNote {
            stem_x: at.x + head - STEM_THICKNESS * lines.space,
            stem_up: true,
            is_rest: false,
            from_y: lowest + from_head,
            stem_y: highest + from_head,
            beams,
            tremolo_lines,
            points_back,
            event_box,
        }
    } else {
        BeamedNote {
            stem_x: at.x,
            stem_up: false,
            is_rest: false,
            from_y: highest - from_head,
            stem_y: lowest - from_head,
            beams,
            tremolo_lines,
            points_back,
            event_box,
        }
    }
}

/// The spaces of the staff that the heads' dots go in, from the highest down
///
/// The dot of a note on a line goes in the space above it, and when another note's dot is
/// there already, in the next free space below
pub(super) fn dot_positions(heads: &[Head]) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in heads.iter().rev() {
        let is_on_line = head.position % 2 == 0;
        let mut position = if is_on_line {
            head.position + 1
        } else {
            head.position
        };
        while positions.contains(&position) {
            position -= 2;
        }
        positions.push(position);
    }
    positions
}

/// The short lines that lead to a head at `x` above or below the staff; `head` is how wide it is,
/// and `scale` how large it is: they reach out as much less on both sides
pub(super) fn ledger_lines(
    canvas: &mut Canvas,
    lines: LineGroup,
    x: f32,
    staff: f32,
    position: i32,
    head: f32,
    scale: f32,
) {
    // The first line above the staff, and the first one below it
    let above = lines.top_position() + 2..=position;
    let below = position..=-2;
    let beyond = scale * LEDGER_BEYOND_HEAD * lines.space;
    for ledger in above.chain(below) {
        // Lines are at the even positions, and spaces at the odd ones
        if ledger % 2 == 0 {
            let y = lines.y(staff, ledger);
            canvas.line(x - beyond, x + head + beyond, y, lines.thickness);
        }
    }
}

/// Whether the stem of the event is on this side of its head, or the tremolo of a note without
/// one, which is where it would be
pub(super) fn has_stem_on(event: &Event, stem_up: bool, side: Side) -> bool {
    let has_stem = event.length().duration.has_stem() || event.tremolo_lines() > 0;
    has_stem && stem_up == (side == Side::Above)
}

/// Where a tie can end; its fields mean what they do in [`TieStart`], but on the left
#[derive(Clone, Copy)]
struct TieEnd {
    position: i32,
    over_x: f32,
    beside_x: f32,
    /// To the left of the accidentals, for the second half of a broken tie; None without any
    before_signs_x: Option<f32>,
    y: f32,
    stem_up: bool,
    above: Option<bool>,
}

/// The ties of a chord's upper half curve up, and those of its lower half down; None for a single
/// note, as its stem decides
fn chord_tie_above(layout: &Layout, index: usize) -> Option<bool> {
    let count = layout.heads.len();
    (count > 1).then_some(2 * index >= count)
}

/// A short tie at each head, all from this x, that has no other note at its other end; returns the
/// highest that one reaches
fn open_ties(canvas: &mut Canvas, lines: LineGroup, layout: &Layout, at: Spot, from_x: f32) -> f32 {
    let space = lines.space;
    let mut high = f32::NEG_INFINITY;
    for (index, head) in layout.heads.iter().enumerate() {
        let above = match layout.placed.side {
            Some(side) => side == Side::Above,
            None => chord_tie_above(layout, index).unwrap_or(!layout.stem_up),
        };
        let from_head = if above {
            CHORD_TIE_FROM_HEAD
        } else {
            -CHORD_TIE_FROM_HEAD
        };
        let y = lines.y(at.staff, head.position) + from_head * space;
        canvas.tie(from_x, from_x + OPEN_TIE * space, y, space, above);
        // It is not as high as half a space
        high = high.max(y + space / 2.0);
    }
    high
}

fn draw_tie(canvas: &mut Canvas, system: &System, start: TieStart, end: TieEnd) {
    let space = system.lines.space;
    let is_beside = start.above.is_some() || end.above.is_some();
    let above = match (start.above, end.above) {
        _ if start.side.is_some() => start.side == Some(Side::Above),
        (Some(above), _) => above,
        (None, Some(above)) => above,
        // The clef changes in between: it curves away from the first stem
        (None, None) if start.position != end.position => !start.stem_up,
        // It curves away from the stems: below when both notes' stems are up, above otherwise
        (None, None) => !(start.stem_up && end.stem_up),
    };
    let distance = if is_beside {
        CHORD_TIE_FROM_HEAD
    } else {
        TIE_FROM_HEAD
    };
    let from_head = if above { distance } else { -distance } * space;
    let from_x = if is_beside {
        start.beside_x
    } else {
        start.over_x
    };
    let to_x = if is_beside { end.beside_x } else { end.over_x };
    let from_y = start.y + from_head;
    if start.system == system.index {
        canvas.tie(from_x, to_x, from_y, space, above);
    } else {
        canvas.tie(from_x, from_x + HALF_TIE * space, from_y, space, above);
        if let Some(to_x) = end.before_signs_x {
            let from_head = if above {
                CHORD_TIE_FROM_HEAD
            } else {
                -CHORD_TIE_FROM_HEAD
            };
            let to_y = end.y + from_head * space;
            canvas.tie(to_x - OPEN_TIE * space, to_x, to_y, space, above);
            return;
        }
        let to_y = end.y + from_head;
        let half = if is_beside { CHORD_HALF_TIE } else { HALF_TIE };
        canvas.tie(to_x - half * space, to_x, to_y, space, above);
    }
}
