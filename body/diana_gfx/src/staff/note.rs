//! Notes and chords: their glyphs, ledger lines, dots and slides; their stems are in note/stem.rs,
//! and rests and ties in rest.rs and tie.rs

mod stem;

use super::ink::Ink;
use diana_music::{Event, Omission, Side, Technique};

use super::arpeggio::{arpeggio, schleifer_heads};
use super::beam::BeamedNote;
use super::bend::bends;
use super::canvas::Canvas;
use super::event_box::EventBox;
use super::head::beyond_head;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::rest::{rest_glyph, rest_y};
use super::size::{rest_scale, scale_of};
use super::slide::{SlideEnd, slides};
use super::tie::{
    CHORD_TIE_GAP, OPEN_TIE, TieEnd, TieHead, TieStart, draw_ties, is_high, open_ties,
};
use super::{System, Voice};
use crate::Engraver;
use crate::smufl::AUGMENTATION_DOT;

/// Between a head or rest and its first dot, in staff spaces
pub(super) const DOT_GAP: f32 = 0.3;
pub(super) const DOT_ADVANCE: f32 = 0.5;
/// How far a ledger line reaches out on both sides of its head, in staff spaces
pub(super) const LEDGER_BEYOND_HEAD: f32 = 0.4;
/// How much thicker one is than the lines of the staff, in staff spaces
const LEDGER_THICKER: f32 = 0.1;

#[derive(Clone, Copy)]
pub(super) struct Spot {
    pub(super) x: f32,
    pub(super) staff: f32,
}

impl Engraver {
    /// Draws one note, chord or rest with its dots, and the ties and slides that end or start at
    /// it; returns how far it reaches to the right of `at.x`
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
            let lines = system.lines_of(layout.placed.staff);
            canvas.hide(event.is_hidden());
            let mut width = self.rest(canvas, lines, layout, at)?;
            canvas.hide(false);
            let bounds = self.outline(rest_glyph(event))?.bounds;
            let scale = rest_scale(event);
            let (low, high) = (scale * bounds.y_min, scale * bounds.y_max);
            let right = scale * bounds.x_max + self.more_slashes(lines, event);
            let mut event_box = EventBox::new(lines, layout, at, right);
            let y = rest_y(lines, layout, at);
            let dots_end = self.dots_end(lines, event, right);
            for pair in self.parentheses(lines, event, (&[], &[]), right, dots_end)? {
                let middle = y + (low + high) / 2.0;
                self.pair_at(canvas, &pair, at.x, middle, 1.0)?;
                width = width.max(pair.end);
            }
            if !event.is_skip() && !lines.is_row() {
                event_box.include(y + low);
                event_box.include(y + high);
            }
            voice.boxes.push(event_box);
            if let Some(role) = layout.placed.beam {
                let near = if event.is_skip() {
                    0.0
                } else if role.stem_up {
                    high
                } else {
                    low
                };
                voice.beam.push(BeamedNote {
                    stem_x: at.x + scale * bounds.x_max / 2.0,
                    stem_up: role.stem_up,
                    is_rest: true,
                    is_hidden: event.is_hidden(),
                    beam_ink: Ink::of(event, Omission::Beam).hidden_if(event.omits(Omission::Beam)),
                    is_placed: event.rest_pitch().is_some() || event.rest_place().is_some(),
                    from_y: y + near,
                    stem_y: y + near,
                    beams: event.length().duration.beams(),
                    joined_beams: event.length().duration.beams(),
                    beam_gap: None,
                    has_stem: false,
                    omits_stem: false,
                    stem_ink: Ink::PLAIN,
                    is_double: false,
                    tremolo_lines: 0,
                    stem_scale: 1.0,
                    asked_stem: None,
                    place: role.place,
                    event_box: voice.boxes.len() - 1,
                });
                if role.last {
                    self.beams(canvas, system, voice, None)?;
                }
            }
            return Some(width);
        }
        self.note(canvas, system, layout, at, voice)
    }

    fn note(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        voice: &mut Voice,
    ) -> Option<f32> {
        let lines = system.lines_of(layout.placed.staff);
        let space = lines.space;
        let event = &layout.placed.event;
        let scale = scale_of(event);
        let is_hidden = layout.placed.event.is_hidden();
        canvas.hide(is_hidden);
        let mut signs_left = at.x;
        let mut signs_high = f32::NEG_INFINITY;
        for sign in &layout.signs {
            let y = lines.y(at.staff, sign.position);
            self.draw_sign(canvas, lines, sign, at, 1.0)?;
            signs_left = signs_left.min(at.x + sign.x);
            signs_high = signs_high.max(y + sign.scale * self.outline(sign.glyph)?.bounds.y_max);
        }

        let head = self.head_width(&layout.placed.event)?;
        let mut left = 0.0_f32;
        let mut right = 0.0_f32;
        for each in &layout.heads {
            left = left.min(each.x);
            right = right.max(each.x + head);
            if event.omits(Omission::NoteHead) {
                continue;
            }
            ledger_lines(
                canvas,
                lines,
                at.x + each.x,
                at.staff,
                each.position,
                head,
                scale,
            );
        }
        canvas.hide(false);
        let inside = (layout.heads.as_slice(), layout.signs.as_slice());
        let dots_end = self.dots_end(lines, event, layout.dots_left);
        let mut parentheses_end = 0.0_f32;
        for pair in self.parentheses(lines, &layout.placed.event, inside, head, dots_end)? {
            self.draw_parentheses(canvas, lines, &pair, at, 1.0)?;
            left = left.min(pair.left);
            parentheses_end = parentheses_end.max(pair.end);
        }
        signs_left = signs_left.min(at.x + left);
        let column = Spot {
            x: at.x - layout.x,
            staff: at.staff,
        };
        if let Some((left, high)) = self.draw_beside(canvas, lines, &layout.before, column, 1.0)? {
            signs_left = signs_left.min(left);
            signs_high = signs_high.max(high);
        }
        let mut front = at.x - layout.x - layout.reach - layout.front_gap;
        let front_at = |x: f32| Spot { x, staff: at.staff };
        if layout
            .placed
            .event
            .techniques()
            .contains(&Technique::Schleifer)
        {
            let heads = schleifer_heads(&layout.placed.event, &layout.heads);
            let (left, top) = self.schleifer(canvas, lines, heads, front_at(front), scale)?;
            signs_left = left;
            front = left;
            signs_high = signs_high.max(top);
        }
        if let Some(place) = layout.arpeggio {
            let (left, top) = arpeggio(canvas, lines, place, front_at(front));
            signs_left = left;
            front = left;
            signs_high = signs_high.max(top);
        }
        if layout.placed.event.has_open_tie_before() {
            let from_x = front - (OPEN_TIE + CHORD_TIE_GAP) * space;
            let mut heads: Vec<&Head> = Vec::new();
            for head in &layout.heads {
                if layout.placed.event.comes_from_nothing(head.pitch) {
                    heads.push(head);
                }
            }
            signs_high = signs_high.max(open_ties(canvas, lines, layout, &heads, at, from_x));
            signs_left = from_x;
        }
        let mut event_box = EventBox::new(lines, layout, at, head);
        event_box.signs_left = signs_left;
        event_box.signs_high = signs_high;
        for side in [Side::Above, Side::Below] {
            // Those at the stem are beyond its end, with the outer marks
            let is_beyond_slurs = layout.placed.sides_beyond_slurs.contains(&side);
            if has_stem_on(&layout.placed.event, layout.stem_up, side) || is_beyond_slurs {
                continue;
            }
            canvas.dip(Ink::of(event, Omission::Script));
            if let Some(reach) = self.articulations(canvas, lines, layout, at, head, side)? {
                event_box.include(reach);
            }
            canvas.hide(false);
        }
        voice.boxes.push(event_box);
        canvas.hide(is_hidden);
        let mut width = right.max(self.heads_and_stem(canvas, system, layout, at, voice)?);
        canvas.hide(is_hidden);

        let mut over_x = at.x + 0.75 * head;
        let mut beside_x = at.x + right + CHORD_TIE_GAP * space;
        let has_dots = event.shown_dots() > 0;
        if has_dots {
            let dot_x = at.x + layout.dots_left + scale * DOT_GAP * space;
            let mut end = dot_x;
            canvas.dip(Ink::of(event, Omission::Dots).hidden_if(is_hidden));
            for &position in &layout.dots {
                let y = lines.y(at.staff, position);
                end = self.dots(canvas, event, dot_x, y, space)?;
            }
            width = width.max(end - at.x);
            over_x = end;
            beside_x = end;
        }
        canvas.hide(false);

        self.draw_beside(canvas, lines, &layout.after, at, 1.0)?;
        let after_end = layout.after.end;
        width = width.max(parentheses_end).max(after_end);
        beside_x = beside_x.max(at.x + parentheses_end + CHORD_TIE_GAP * space);
        beside_x = beside_x.max(at.x + after_end);

        // Where lines after the note may start
        let mut signs_end = parentheses_end.max(after_end);
        if let Some(trill) = &layout.trill_head {
            signs_end = signs_end.max(trill.end());
        }
        let after_heads = at.x + signs_end.max(layout.dots_left) + CHORD_TIE_GAP * space;
        if let Some(steps) = layout.placed.event.bend_after() {
            let mut end = at.x + layout.dots_left.max(signs_end);
            if has_dots {
                end = end.max(over_x);
            }
            if steps > 0 && layout.stem_up {
                end = end.max(at.x + width);
            }
            bends(canvas, lines, layout, at, end, steps);
        }
        if layout.placed.event.has_open_tie_after() {
            let mut heads: Vec<&Head> = Vec::new();
            for head in &layout.heads {
                if layout.placed.event.rings_on(head.pitch) {
                    heads.push(head);
                }
            }
            open_ties(canvas, lines, layout, &heads, at, beside_x.max(after_heads));
        }

        let slide_end = SlideEnd {
            // A note that stands aside has the head of another voice in front of it
            x: signs_left.min(at.x - layout.x),
            heads: heights(lines, &layout.placed.event, &layout.heads),
            rising: layout.placed.event.rising_slides().to_vec(),
            staff: at.staff,
            system: system.index,
        };
        if let Some(start) = voice.slide.take() {
            slides(canvas, system, &start, &slide_end);
        }
        if layout.placed.event.slides() {
            voice.slide = Some(SlideEnd {
                x: (at.x + layout.dots_left.max(signs_end)).max(if has_dots {
                    over_x
                } else {
                    at.x
                }),
                ..slide_end
            });
        }

        let before_signs_x = if layout.signs.is_empty() {
            None
        } else {
            Some(signs_left - CHORD_TIE_GAP * space)
        };
        let in_chord = layout.heads.len() > 1;
        let mut ends: Vec<TieEnd> = Vec::new();
        let stem_up = has_tie_stem_up(lines, layout, at.staff);
        for (index, each) in layout.heads.iter().enumerate() {
            ends.push(TieEnd {
                pitch: each.pitch,
                position: each.position,
                over_x: at.x + 0.25 * head,
                beside_x: at.x + left - CHORD_TIE_GAP * space,
                before_signs_x,
                y: lines.y(at.staff, each.position),
                taller: beyond_head(each.shape),
                stem_up,
                in_chord,
                head: Some(TieHead::of(layout, index, at, head, lines)),
            });
        }
        draw_ties(canvas, system, &voice.ties, &ends);
        voice.ties.clear();
        // A shape of its own is only for the first one of a chord, in the order it is written in
        let first_tie = event
            .pitches()
            .iter()
            .copied()
            .find(|&pitch| event.ties(pitch));
        for (index, each) in layout.heads.iter().enumerate() {
            if !event.ties(each.pitch) || event.omits(Omission::Tie) {
                continue;
            }
            voice.ties.push(TieStart {
                pitch: each.pitch,
                position: each.position,
                over_x,
                beside_x,
                past_stem_x: None,
                y: lines.y(at.staff, each.position),
                taller: beyond_head(each.shape),
                stem_up,
                is_high: is_high(lines, at.staff, each.position),
                in_chord,
                head: Some(TieHead::of(layout, index, at, head, lines)),
                side: layout.placed.event.side(diana_music::Sign::Tie),
                style: layout.placed.event.curve_style(diana_music::Sign::Tie),
                ink: if first_tie == Some(each.pitch) {
                    Ink::of(event, Omission::Tie)
                } else {
                    Ink::of(event, Omission::Tie).without_shape()
                },
                system: system.index,
            });
        }
        Some(width)
    }

    pub(super) fn dots(
        &self,
        canvas: &mut Canvas,
        event: &Event,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<f32> {
        let scale = scale_of(event);
        let mut end = x;
        for dot in 0..event.shown_dots() {
            let dot_x = x + scale * f32::from(dot) * DOT_ADVANCE * space;
            end = dot_x + canvas.scaled_glyph(self, AUGMENTATION_DOT, dot_x, y, scale)?;
        }
        Some(end)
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

/// That of the short lines over and under a staff
pub(super) fn ledger_thickness(lines: LineGroup) -> f32 {
    lines.thickness + LEDGER_THICKER * lines.space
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
        if ledger % 2 == 0 {
            let y = lines.y(staff, ledger);
            canvas.line(x - beyond, x + head + beyond, y, ledger_thickness(lines));
        }
    }
}

/// Whether the ties of this note curve as with a stem that goes up; those of a note without one go
/// by its height where they are free, and not by the side of its voice
fn has_tie_stem_up(lines: LineGroup, layout: &Layout, staff: f32) -> bool {
    let event = &layout.placed.event;
    if !event.has_free_ties() || event.length().duration.has_stem() {
        return layout.stem_up;
    }
    let middle = staff + lines.height() / 2.0;
    let mut sum = 0.0;
    for head in &layout.heads {
        sum += lines.y(staff, head.position) - middle;
    }
    sum < -lines.space / 4.0
}

/// Whether the stem of the event is on this side of its head, or the tremolo of a note without
/// one, which is where it would be
pub(super) fn has_stem_on(event: &Event, stem_up: bool, side: Side) -> bool {
    let has_stem = event.length().duration.has_stem() || event.tremolo().is_some();
    has_stem && stem_up == (side == Side::Above)
}

/// How high each head of this event is over the staff's bottom line, in written order
pub(super) fn heights(lines: LineGroup, event: &Event, heads: &[Head]) -> Vec<f32> {
    let mut heights: Vec<f32> = Vec::new();
    for pitch in event.pitches() {
        for each in heads {
            if each.pitch == *pitch {
                heights.push(lines.y(0.0, each.position));
            }
        }
    }
    heights
}
