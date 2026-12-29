//! Notes, chords and rests: their glyphs, stems, ledger lines, dots, ties and slides

use diana_music::{Duration, Event, HeadShape, Length, Pitch, Side, Technique, TremoloPlace};

use super::again::again_glyph;
use super::arpeggio::arpeggio;
use super::beam::{
    BeamedNote, STEM_THICKNESS, TREMOLO_FROM_HEAD, beam_group, extra_stem, own_stem_length,
    tremolo_from_end,
};
use super::bend::bends;
use super::canvas::Canvas;
use super::event_box::{EventBox, is_across};
use super::head::{HeadColumn, beyond_head, stem_from_head, stem_length_from_head};
use super::layout::{Head, Layout};
use super::line::{LineGroup, staff_position};
use super::placed::PlacedEvent;
use super::slide::{SlideEnd, slides};
use super::{System, Voice};
use crate::smufl::AUGMENTATION_DOT;
use crate::{Engraver, smufl};

/// From the middle line to a rest in one of several voices, in staff positions
const VOICE_REST: i32 = 4;

/// Between a head or rest and its first dot, in staff spaces
pub(super) const DOT_GAP: f32 = 0.3;
pub(super) const DOT_ADVANCE: f32 = 0.5;
/// How far a ledger line reaches out on both sides of its head, in staff spaces
const LEDGER_BEYOND_HEAD: f32 = 0.4;
/// How far a tie starts above or below the middle of the noteheads it joins
const TIE_FROM_HEAD: f32 = 0.6;
/// The same in a chord, where the ties go between the heads and not over them
const CHORD_TIE_FROM_HEAD: f32 = 0.2;
const CHORD_TIE_GAP: f32 = 0.15;

/// A tie broken by the end of a system is drawn as two halves this long, in staff spaces
const HALF_TIE: f32 = 2.5;
/// The second half in front of a chord, short enough to stay clear of the key signature
const CHORD_HALF_TIE: f32 = 1.2;

const OPEN_TIE: f32 = 1.2;
pub(super) const OPEN_TIE_ROOM: f32 = OPEN_TIE + 2.0 * CHORD_TIE_GAP;

/// Where a tie begins, waiting for the note that it holds on to
#[derive(Clone, Copy)]
pub(super) struct TieStart {
    pitch: Pitch,
    position: i32,
    over_x: f32,
    beside_x: f32,
    /// Past the stem of a small note, for one on the side of the stem; None for others
    past_stem_x: Option<f32>,
    y: f32,
    /// How much farther its head reaches up and down than others, in staff spaces
    taller: f32,
    stem_up: bool,
    /// Which way it curves; None when its note is not in a chord, so the stems decide
    above: Option<bool>,
    /// That of one of several voices, which decides before all else
    side: Option<Side>,
    system: usize,
}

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
            let lines = system.lines;
            canvas.hide(event.is_hidden());
            let mut width = self.rest(canvas, lines, layout, at)?;
            canvas.hide(false);
            let rest = self.outline(rest_glyph(event))?;
            let right = rest.bounds.x_max + self.more_slashes(system.lines, event);
            let mut event_box = EventBox::new(system.lines, layout, at, right);
            let y = rest_y(system.lines, layout, at);
            let dots_end = self.dots_end(lines, event.length(), right);
            for pair in self.parentheses(lines, event, (&[], &[]), right, dots_end)? {
                let middle = y + (rest.bounds.y_min + rest.bounds.y_max) / 2.0;
                self.pair_at(canvas, &pair, at.x, middle, 1.0)?;
                width = width.max(pair.end);
            }
            if !event.is_skip() {
                event_box.include(y + rest.bounds.y_min);
                event_box.include(y + rest.bounds.y_max);
            }
            voice.boxes.push(event_box);
            if let Some(role) = layout.placed.beam {
                let near = if event.is_skip() {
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
                    is_hidden: event.is_hidden(),
                    is_placed: event.rest_pitch().is_some(),
                    from_y: y + near,
                    stem_y: y + near,
                    beams: event.length().duration.beams(),
                    joined_beams: event.length().duration.beams(),
                    has_stem: false,
                    tremolo_lines: 0,
                    points_back: false,
                    event_box: voice.boxes.len() - 1,
                });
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
        let lines = system.lines;
        let space = lines.space;
        let length = layout.placed.event.length();
        let is_hidden = layout.placed.event.is_hidden();
        canvas.hide(is_hidden);
        let mut signs_left = at.x;
        let mut signs_high = f32::NEG_INFINITY;
        for sign in &layout.signs {
            let y = lines.y(at.staff, sign.position);
            self.draw_sign(canvas, lines, sign, at, 1.0)?;
            signs_left = signs_left.min(at.x + sign.x);
            signs_high = signs_high.max(y + self.outline(sign.glyph)?.bounds.y_max);
        }

        let head = self.head_width(&layout.placed.event)?;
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
        canvas.hide(false);
        let inside = (layout.heads.as_slice(), layout.signs.as_slice());
        let dots_end = self.dots_end(lines, length, layout.dots_left);
        let mut parentheses_end = 0.0_f32;
        for pair in self.parentheses(lines, &layout.placed.event, inside, head, dots_end)? {
            self.draw_parentheses(canvas, lines, &pair, at, 1.0)?;
            left = left.min(pair.left);
            parentheses_end = parentheses_end.max(pair.end);
        }
        signs_left = signs_left.min(at.x + left);
        let mut front = at.x - layout.x - layout.reach - layout.front_gap;
        let front_at = |x: f32| Spot { x, staff: at.staff };
        if layout
            .placed
            .event
            .techniques()
            .contains(&Technique::Schleifer)
        {
            let (left, top) = self.schleifer(canvas, lines, &layout.heads, front_at(front), 1.0)?;
            signs_left = left;
            front = left;
            signs_high = signs_high.max(top);
        }
        if let Some(shape) = layout.placed.event.arpeggio() {
            let (left, top) = arpeggio(canvas, lines, &layout.heads, front_at(front), shape, 1.0);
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
        canvas.hide(is_hidden);
        let mut width = right.max(self.heads_and_stem(canvas, system, layout, at, voice)?);
        canvas.hide(is_hidden);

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
        canvas.hide(false);

        self.draw_plucks(canvas, lines, &layout.plucks, at, 1.0)?;
        let plucks_end = layout.plucks.end;
        width = width.max(parentheses_end).max(plucks_end);
        beside_x = beside_x.max(at.x + parentheses_end + CHORD_TIE_GAP * space);
        beside_x = beside_x.max(at.x + plucks_end);

        let after_heads = at.x + layout.dots_left + CHORD_TIE_GAP * space;
        if let Some(steps) = layout.placed.event.bend_after() {
            let mut end = at.x + layout.dots_left.max(parentheses_end).max(plucks_end);
            if length.dots > 0 {
                end = end.max(over_x);
            }
            if steps > 0 && layout.stem_up {
                // After its flag
                end = end.max(at.x + width);
            }
            bends(canvas, lines, layout, at, end, steps);
        }
        if layout.placed.event.has_open_tie_after() {
            open_ties(canvas, lines, layout, at, beside_x.max(after_heads));
        }

        let slide_end = SlideEnd {
            // A note that stands aside has the head of another voice in front of it
            x: signs_left.min(at.x - layout.x),
            heads: heights(lines, &layout.placed.event, &layout.heads),
            staff: at.staff,
            system: system.index,
        };
        if let Some(start) = voice.slide.take() {
            slides(canvas, system, &start, &slide_end);
        }
        if layout.placed.event.slides() {
            voice.slide = Some(SlideEnd {
                x: (at.x + layout.dots_left.max(parentheses_end).max(plucks_end))
                    .max(if length.dots > 0 { over_x } else { at.x }),
                ..slide_end
            });
        }

        let before_signs_x = if layout.signs.is_empty() {
            None
        } else {
            Some(signs_left - CHORD_TIE_GAP * space)
        };
        for (index, each) in layout.heads.iter().enumerate() {
            let above = chord_tie_above(layout.heads.len(), index);
            let end = TieEnd {
                position: each.position,
                over_x: at.x + 0.25 * head,
                beside_x: at.x + left - CHORD_TIE_GAP * space,
                before_signs_x,
                y: lines.y(at.staff, each.position),
                taller: beyond_head(each.shape),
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
                    past_stem_x: None,
                    y: lines.y(at.staff, each.position),
                    taller: beyond_head(each.shape),
                    stem_up: layout.stem_up,
                    above: chord_tie_above(layout.heads.len(), index),
                    side: layout.placed.event.side(diana_music::Sign::Tie),
                    system: system.index,
                });
            }
        }
        Some(width)
    }

    /// Returns how far they reach to the right of `at.x`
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
        let is_plain = layout.heads.len() == 1 && layout.heads[0].shape == HeadShape::Normal;
        if is_plain && layout.placed.beam.is_none() && tremolo_lines == 0 {
            // A single glyph has the head, the stem and the flag; a tremolo may need a longer stem
            let note = smufl::staff_note(duration, layout.stem_up);
            let y = lines.y(at.staff, layout.heads[0].position);
            return canvas.glyph(self, note, at.x, y);
        }

        let widest = self.head_width(&layout.placed.event)?;
        let column = HeadColumn {
            duration,
            stem_up: layout.stem_up,
            widest,
            x: at.x,
            scale: 1.0,
        };
        for each in &layout.heads {
            let y = lines.y(at.staff, each.position);
            self.head(canvas, &column, each, y)?;
        }
        if !duration.has_stem() && layout.placed.beam.is_none() {
            return self.tremolo_without_stem(canvas, lines, layout, at, voice);
        }
        let stem = stem(lines, layout, at, widest, voice.boxes.len() - 1);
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
                f32::NEG_INFINITY
            } else {
                f32::INFINITY
            };
            let ends = beam_group(canvas, lines.space, middle, &voice.beam);
            for (note, end) in voice.beam.iter().zip(ends) {
                if !(is_across && system.is_trial) {
                    voice.boxes[note.event_box].include(end);
                }
                canvas.hide(note.is_hidden);
                self.tremolo_on_stem(canvas, lines, note, (end, true), 1.0)?;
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
        let tremolo = self.tremolo_on_stem(canvas, lines, &stem, (end, false), 1.0)?;
        Some(stem.stem_x + reach.max(tremolo) - at.x)
    }

    /// The lines of a tremolo through a stem that ends at `end`, in the middle between the head and
    /// the beams, or next to the head when flags hang down beside the stem; returns how far
    /// they reach to the right of the stem, 0 without any; all of it is `scale` times as large
    pub(super) fn tremolo_on_stem(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        stem: &BeamedNote,
        (end, has_beam): (f32, bool),
        scale: f32,
    ) -> Option<f32> {
        let space = scale * lines.space;
        let Some(glyph) = smufl::tremolo(stem.tremolo_lines) else {
            return Some(0.0);
        };
        let toward = (end - stem.stem_y).signum() * space;
        let near = stem.stem_y + toward * TREMOLO_FROM_HEAD;
        let far = end - toward * tremolo_from_end(stem.beams);
        let bounds = self.outline(glyph)?.bounds;
        let y = if stem.beams > 0 && !has_beam {
            near + toward.signum() * scale * (bounds.y_max - bounds.y_min) / 2.0
        } else {
            (near + far) / 2.0
        };
        let x = stem.stem_x + STEM_THICKNESS * space / 2.0;
        self.tremolo(canvas, glyph, (x, y), scale)?;
        Some(scale * (bounds.x_max - bounds.x_min) / 2.0)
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
        let head = self.head_width(&layout.placed.event)?;
        self.tremolo(canvas, glyph, (at.x + head / 2.0, y), 1.0)?;
        let event_box = voice.boxes.last_mut()?;
        event_box.include(y - height / 2.0);
        event_box.include(y + height / 2.0);
        Some(0.0)
    }

    fn tremolo(
        &self,
        canvas: &mut Canvas,
        glyph: char,
        (x, y): (f32, f32),
        scale: f32,
    ) -> Option<()> {
        let bounds = self.outline(glyph)?.bounds;
        canvas.scaled_glyph(
            self,
            glyph,
            x - scale * (bounds.x_min + bounds.x_max) / 2.0,
            y - scale * (bounds.y_min + bounds.y_max) / 2.0,
            scale,
        )?;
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
        if event.again_sign().is_some() {
            return self.again(canvas, lines, event, at.x, y);
        }
        let width = canvas.glyph(self, glyph, at.x, y)?;
        for position in rest_lines(lines, glyph, layout.rest_position) {
            let beyond = LEDGER_BEYOND_HEAD * space;
            let line_y = lines.y(at.staff, lines.middle_position() + position);
            canvas.line(
                at.x - beyond,
                at.x + width + beyond,
                line_y,
                lines.thickness,
            );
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
        // Between two lines the dot is right next to it
        let lower = if layout.rest_position % 2 == 0 {
            0.0
        } else {
            0.5
        };
        let dot_y = y - under + (dot_space - lower) * space;
        let end = self.dots(canvas, length, dot_x, dot_y, space)?;
        Some(width.max(end - at.x))
    }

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
    if let Some(again) = rest.again_sign() {
        return again_glyph(again.sign);
    }
    match rest.fills_bar_of() {
        Some(time) => smufl::bar_rest(time),
        None => smufl::staff_rest(rest.length().duration),
    }
}

/// How far a rest is over the middle line, in staff positions: a whole one hangs from the line
/// above it, and the others are centered on it; that of one of several voices is higher or lower
///
/// One as high as a note is where that would be, and there a whole one hangs a space higher too
pub(super) fn rest_position(lines: LineGroup, placed: &PlacedEvent) -> i32 {
    if placed.event.again_sign().is_some() {
        return 0;
    }
    let hangs = if placed.event.bar_count() > 1 {
        0
    } else if rest_glyph(&placed.event) == smufl::staff_rest(Duration::Whole) {
        2
    } else {
        0
    };
    if let Some(pitch) = placed.event.rest_pitch() {
        return staff_position(placed.reading, pitch) - lines.middle_position() + hangs;
    }
    match placed.side {
        Some(Side::Above) => VOICE_REST,
        Some(Side::Below) => -VOICE_REST,
        None => hangs,
    }
}

/// Where a long rest needs short lines of its own, as it touches none of the staff: one that a
/// whole rest hangs from or a half rest lies on, and two around a double whole one
fn rest_lines(lines: LineGroup, glyph: char, position: i32) -> Vec<i32> {
    let touched = if glyph == smufl::staff_rest(Duration::DoubleWhole) {
        vec![position, position + 2]
    } else if glyph == smufl::staff_rest(Duration::Whole)
        || glyph == smufl::staff_rest(Duration::Half)
    {
        vec![position]
    } else {
        Vec::new()
    };
    for &each in &touched {
        if each % 2 == 0 && each.abs() <= lines.middle_position() {
            return Vec::new();
        }
    }
    touched
}

fn rest_y(lines: LineGroup, layout: &Layout, at: Spot) -> f32 {
    lines.y(at.staff, lines.middle_position() + layout.rest_position)
}

/// How many beams of a tremolo between two notes touch their stems: all of them between half notes,
/// which would look like quarters otherwise, and else those that the notes have anyway
fn beams_on_stems(written: Duration, each: Duration) -> u32 {
    if written == Duration::Half {
        each.beams()
    } else {
        written.beams()
    }
}

/// Where the stem of a beamed note or a chord starts; `head` is how wide its heads are,
/// and `event_box` the index of its box in the part
fn stem(lines: LineGroup, layout: &Layout, at: Spot, head: f32, event_box: usize) -> BeamedNote {
    let lowest = lines.y(at.staff, layout.heads[0].position);
    let highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
    let first = if layout.stem_up {
        &layout.heads[0]
    } else {
        &layout.heads[layout.heads.len() - 1]
    };
    let duration = layout.placed.event.length().duration;
    let from_head = stem_from_head(duration, first.shape) * lines.space;
    let to_head = stem_length_from_head(duration, first.shape) * lines.space;
    let event = &layout.placed.event;
    let (beams, joined_beams) = match (event.tremolo_place(), event.tremolo()) {
        (Some(_), Some(each)) => (each.beams(), beams_on_stems(duration, each)),
        _ => (duration.beams(), duration.beams()),
    };
    let tremolo_lines = layout.placed.event.tremolo_lines();
    let points_back = match layout.placed.beam {
        Some(role) => role.points_back,
        None => false,
    };
    // The beams of whole notes are between their heads, and have no stems to be at
    let has_stem = duration.has_stem();
    let stem_x = match event.tremolo_place() {
        Some(TremoloPlace::Start) if !has_stem => at.x + head - STEM_THICKNESS * lines.space,
        Some(TremoloPlace::End) if !has_stem => at.x,
        _ if layout.stem_up => at.x + head - STEM_THICKNESS * lines.space,
        _ => at.x,
    };
    if layout.stem_up {
        BeamedNote {
            stem_x,
            stem_up: true,
            is_rest: false,
            is_hidden: event.is_hidden(),
            is_placed: false,
            from_y: lowest + from_head,
            stem_y: highest + to_head,
            beams,
            joined_beams,
            has_stem,
            tremolo_lines,
            points_back,
            event_box,
        }
    } else {
        BeamedNote {
            stem_x,
            stem_up: false,
            is_rest: false,
            is_hidden: event.is_hidden(),
            is_placed: false,
            from_y: highest - from_head,
            stem_y: lowest - to_head,
            beams,
            joined_beams,
            has_stem,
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
        if ledger % 2 == 0 {
            let y = lines.y(staff, ledger);
            canvas.line(x - beyond, x + head + beyond, y, lines.thickness);
        }
    }
}

/// Whether the stem of the event is on this side of its head, or the tremolo of a note without
/// one, which is where it would be
pub(super) fn has_stem_on(event: &Event, stem_up: bool, side: Side) -> bool {
    let has_stem = event.length().duration.has_stem() || event.tremolo().is_some();
    has_stem && stem_up == (side == Side::Above)
}

/// How high each head of this event is over the staff's bottom line, in the order the notes are
/// written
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

/// A small note as its ties see it
pub(super) struct SmallTieNote<'a> {
    pub(super) event: &'a Event,
    pub(super) heads: &'a [Head],
    pub(super) stem_up: bool,
    pub(super) x: f32,
    /// The height of its staff
    pub(super) staff: f32,
    /// How wide one of its heads is, and how far they and the dots reach to the right of `x`
    pub(super) head: f32,
    pub(super) right: f32,
}

/// Draws the ties that end at this small note, and puts those that start there in their place
pub(super) fn small_ties(
    canvas: &mut Canvas,
    system: &System,
    note: &SmallTieNote,
    ties: &mut Vec<TieStart>,
) {
    let gap = CHORD_TIE_GAP * system.lines.space;
    let mut next: Vec<TieStart> = Vec::new();
    for (index, each) in note.heads.iter().enumerate() {
        let above = chord_tie_above(note.heads.len(), index);
        let y = system.lines.y(note.staff, each.position);
        let end = TieEnd {
            position: each.position,
            over_x: note.x + 0.25 * note.head,
            beside_x: note.x - gap,
            before_signs_x: None,
            y,
            taller: 0.0,
            stem_up: note.stem_up,
            above,
        };
        for start in ties.iter() {
            if start.pitch == each.pitch {
                draw_tie(canvas, system, *start, end);
            }
        }
        if note.event.is_tied() {
            next.push(TieStart {
                pitch: each.pitch,
                position: each.position,
                over_x: note.x + 0.75 * note.head,
                beside_x: note.x + note.right + gap,
                past_stem_x: note.stem_up.then_some(note.x + note.right + gap),
                y,
                taller: 0.0,
                stem_up: note.stem_up,
                above,
                side: note.event.side(diana_music::Sign::Tie),
                system: system.index,
            });
        }
    }
    *ties = next;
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
    taller: f32,
    stem_up: bool,
    above: Option<bool>,
}

/// The ties of a chord's upper half curve up, and those of its lower half down; None for a single
/// note, as its stem decides
fn chord_tie_above(count: usize, index: usize) -> Option<bool> {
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
            None => chord_tie_above(layout.heads.len(), index).unwrap_or(!layout.stem_up),
        };
        let from_head = if above {
            CHORD_TIE_FROM_HEAD
        } else {
            -CHORD_TIE_FROM_HEAD
        };
        let y = lines.y(at.staff, head.position) + from_head * space;
        canvas.tie(from_x, from_x + OPEN_TIE * space, y, space, above);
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
        (None, None) if start.position != end.position => !start.stem_up,
        // It curves away from the stems: below when both notes' stems are up, above otherwise
        (None, None) => !(start.stem_up && end.stem_up),
    };
    let distance = if is_beside {
        CHORD_TIE_FROM_HEAD
    } else {
        TIE_FROM_HEAD
    };
    let distance = if is_beside {
        distance
    } else {
        distance + start.taller.max(end.taller)
    };
    let from_head = if above { distance } else { -distance } * space;
    let from_x = if is_beside {
        start.beside_x
    } else if let (true, Some(past_stem_x)) = (above, start.past_stem_x) {
        past_stem_x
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
