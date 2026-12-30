//! Notes, chords and rests: their glyphs, stems, ledger lines, dots, ties and slides

use diana_music::{
    BeamPlace, CurveStyle, Duration, Event, HeadShape, Omission, Pitch, Side, Technique,
    TremoloPlace,
};

use super::again::again_glyph;
use super::arpeggio::{arpeggio, schleifer_heads};
use super::bar_rest::MOST_BARS_IN_SIGNS;
use super::beam::{
    BeamedNote, STEM_THICKNESS, TREMOLO_FROM_HEAD, beam_group, extra_stem, own_stem_length,
    tremolo_from_end,
};
use super::bend::bends;
use super::canvas::Canvas;
use super::event_box::{EventBox, is_across};
use super::head::{HeadColumn, beyond_head, stem_from_head, stem_length_from_head};
use super::layout::{Head, Layout};
use super::line::{LineGroup, from_middle, staff_position};
use super::placed::PlacedEvent;
use super::size::{rest_scale, scale_of};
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
    /// Whether its head is above the middle line, which decides when the stems go different ways
    is_high: bool,
    /// It has its room, but is not drawn
    is_hidden: bool,
    /// Whether its note is in a chord, where ties go beside the heads and not over them
    in_chord: bool,
    /// That of one of several voices, which decides before all else
    side: Option<Side>,
    style: CurveStyle,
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
                    has_beam: !event.has_no(Omission::Beam),
                    is_placed: event.rest_pitch().is_some(),
                    from_y: y + near,
                    stem_y: y + near,
                    beams: event.length().duration.beams(),
                    joined_beams: event.length().duration.beams(),
                    has_stem: false,
                    omits_stem: false,
                    hides_stem: false,
                    tremolo_lines: 0,
                    place: role.place,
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
        if let Some(shape) = layout.placed.event.arpeggio() {
            let (left, top) = arpeggio(canvas, lines, &layout.heads, front_at(front), shape, scale);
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
            if has_stem_on(&layout.placed.event, layout.stem_up, side) {
                continue;
            }
            canvas.hide(event.hides(Omission::Script));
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
            canvas.hide(is_hidden || event.hides(Omission::Dots));
            for &position in &layout.dots {
                let y = lines.y(at.staff, position);
                end = self.dots(canvas, event, dot_x, y, space)?;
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

        // Where lines after the note may start
        let mut signs_end = parentheses_end.max(plucks_end);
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
                // After its flag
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
        for each in &layout.heads {
            ends.push(TieEnd {
                pitch: each.pitch,
                position: each.position,
                over_x: at.x + 0.25 * head,
                beside_x: at.x + left - CHORD_TIE_GAP * space,
                before_signs_x,
                y: lines.y(at.staff, each.position),
                taller: beyond_head(each.shape),
                stem_up: layout.stem_up,
                in_chord,
            });
        }
        draw_ties(canvas, system, &voice.ties, &ends);
        voice.ties.clear();
        for each in &layout.heads {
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
                stem_up: layout.stem_up,
                is_high: is_high(lines, at.staff, each.position),
                in_chord,
                side: layout.placed.event.side(diana_music::Sign::Tie),
                style: layout.placed.event.curve_style(diana_music::Sign::Tie),
                is_hidden: event.hides(Omission::Tie),
                system: system.index,
            });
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
        let lines = system.lines_of(layout.placed.staff);
        let duration = layout.placed.event.length().duration;
        let tremolo_lines = layout.placed.event.tremolo_lines();
        let is_plain = layout.heads.len() == 1 && layout.heads[0].shape == HeadShape::Normal;
        let event = &layout.placed.event;
        let scale = scale_of(event);
        let mut is_whole = true;
        for sign in [Omission::Stem, Omission::Flag] {
            is_whole &= !event.omits(sign) && !event.hides(sign);
        }
        let is_one_glyph = is_plain
            && duration != Duration::Longa
            && scale == 1.0
            && is_whole
            && !layout.heads[0].is_hidden;
        if is_one_glyph && layout.placed.beam.is_none() && tremolo_lines == 0 {
            // A single glyph has the head, the stem and the flag; a tremolo may need a longer stem
            let note = smufl::staff_note(duration, layout.stem_up);
            let y = lines.y(at.staff, layout.heads[0].position);
            return canvas.glyph(self, note, at.x, y);
        }

        let widest = self.head_width(&layout.placed.event)?;
        let column = HeadColumn {
            duration,
            stem_up: layout.stem_up,
            widest: widest / scale,
            scale,
        };
        for each in &layout.heads {
            let y = lines.y(at.staff, each.position);
            canvas.hide(event.is_hidden() || each.is_hidden);
            self.head(canvas, &column, each, (at.x + each.x, y))?;
        }
        canvas.hide(event.is_hidden());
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
        let event = &layout.placed.event;
        if !stem.omits_stem {
            canvas.hide(stem.hides_stem);
            canvas.rect(
                stem.stem_x,
                stem.from_y.min(end),
                thickness,
                (end - stem.from_y).abs(),
            );
        }
        canvas.hide(stem.hides_stem || event.hides(Omission::Flag));
        let mut reach = thickness;
        if let Some(flag) = smufl::flag(event.length().duration, layout.stem_up)
            && !event.omits(Omission::Flag)
        {
            let scale = scale_of(event);
            // The font has the flags where a sixteenth's stem ends, and the third and fourth beyond
            let extra = scale * extra_stem(stem.beams) * lines.space;
            let flag_y = if layout.stem_up {
                end - extra
            } else {
                end + extra
            };
            reach = canvas.scaled_glyph(self, flag, stem.stem_x, flag_y, scale)?;
        }
        canvas.hide(event.is_hidden());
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
        let glyph = rest_glyph(event);
        let scale = rest_scale(event);
        if event.is_skip() || lines.is_row() {
            return Some(scale * self.width(glyph)?);
        }
        let y = rest_y(lines, layout, at);
        if event.again_sign().is_some() {
            return self.again(canvas, lines, event, at.x, y);
        }
        canvas.hide(event.is_hidden() || event.hides_rest());
        let width = canvas.scaled_glyph(self, glyph, at.x, y, scale)?;
        for position in rest_lines(lines, glyph, layout.rest_position) {
            let beyond = scale * LEDGER_BEYOND_HEAD * space;
            let line_y = lines.y(at.staff, lines.middle_position() + position);
            canvas.line(
                at.x - beyond,
                at.x + width + beyond,
                line_y,
                lines.thickness,
            );
        }
        canvas.hide(event.is_hidden());
        if event.shown_dots() == 0 {
            return Some(width);
        }
        let dot_x = at.x + width + scale * DOT_GAP * space;
        // Next to the highest hook, which is a space higher for every two more of them
        let dot_space = match event.length().duration.beams() {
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
        let position = lines.middle_position() + layout.rest_position;
        let lower = if position % 2 == 0 { 0.0 } else { 0.5 };
        let dot_y = y - under + (dot_space - lower) * space;
        let end = self.dots(canvas, event, dot_x, dot_y, space)?;
        Some(width.max(end - at.x))
    }

    fn dots(&self, canvas: &mut Canvas, event: &Event, x: f32, y: f32, space: f32) -> Option<f32> {
        let scale = scale_of(event);
        let mut end = x;
        for dot in 0..event.shown_dots() {
            let dot_x = x + scale * f32::from(dot) * DOT_ADVANCE * space;
            end = dot_x + canvas.scaled_glyph(self, AUGMENTATION_DOT, dot_x, y, scale)?;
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

/// How far a rest is over the middle of the staff, in staff positions, where a whole one hangs from
/// a line and a half one lies on one; that of one of several voices is higher or lower
///
/// One as high as a note is where that would be, and there a whole one hangs a space higher
pub(super) fn rest_position(lines: LineGroup, placed: &PlacedEvent) -> i32 {
    if placed.event.again_sign().is_some() {
        return 0;
    }
    let mut shape = RestShape::of(rest_glyph(&placed.event));
    if placed.event.bar_count() > 1 {
        if placed.side.is_none() && placed.event.bar_count() <= MOST_BARS_IN_SIGNS {
            // The whole one among its signs hangs from the line that it always does
            return middle_rest(lines, RestShape::Whole) - 2;
        }
        shape = RestShape::Short;
    }
    if let Some(pitch) = placed.event.rest_pitch() {
        let hangs = if shape == RestShape::Whole { 2 } else { 0 };
        let position = if placed.reading.is_rhythmic() {
            from_middle(placed.reading, pitch)
        } else {
            staff_position(placed.reading, pitch) - lines.middle_position()
        };
        return position + hangs;
    }
    match placed.side {
        Some(side) => voice_rest(lines, shape, side),
        None => middle_rest(lines, shape),
    }
}

/// How a rest is on the lines of its staff
#[derive(Clone, Copy, PartialEq, Eq)]
enum RestShape {
    /// It hangs from a line
    Whole,
    /// It lies on a line
    Half,
    /// It is between two lines
    Long,
    /// It can be anywhere
    Short,
}

impl RestShape {
    fn of(glyph: char) -> RestShape {
        if glyph == smufl::staff_rest(Duration::Whole) {
            RestShape::Whole
        } else if glyph == smufl::staff_rest(Duration::Half) {
            RestShape::Half
        } else if glyph == smufl::staff_rest(Duration::DoubleWhole)
            || glyph == smufl::staff_rest(Duration::Longa)
        {
            RestShape::Long
        } else {
            RestShape::Short
        }
    }
}

/// Where a rest of the only voice is: on the middle line, or on those around the middle where no
/// line is there
fn middle_rest(lines: LineGroup, shape: RestShape) -> i32 {
    let has_middle_line = lines.middle_position() % 2 == 0;
    match shape {
        RestShape::Short => 0,
        // All of these are at the only line
        RestShape::Long if lines.count == 1 => -2,
        RestShape::Whole | RestShape::Half if lines.count == 1 => 0,
        RestShape::Whole if has_middle_line => 2,
        RestShape::Whole => 1,
        RestShape::Half | RestShape::Long if has_middle_line => 0,
        RestShape::Half | RestShape::Long => -1,
    }
}

/// Where a rest of one of several voices is: a long one is on the outer line of its side, or beyond
/// that where so few lines leave no room for those of both sides
fn voice_rest(lines: LineGroup, shape: RestShape, side: Side) -> i32 {
    let toward = if side == Side::Above { 1 } else { -1 };
    if shape == RestShape::Short {
        return toward * VOICE_REST;
    }
    let hangs_above = shape == RestShape::Whole && side == Side::Above;
    let position = match lines.count {
        2 if hangs_above => 5,
        2 if shape != RestShape::Whole && side == Side::Below => 5,
        2 => 1,
        3 if hangs_above => 6,
        3 => 2,
        4 => 3,
        _ => VOICE_REST,
    };
    toward * position
}

/// Where a long rest needs short lines of its own, as it touches none of the staff: one that a
/// whole rest hangs from or a half rest lies on, two around a double whole one,
/// and three for a longa
fn rest_lines(lines: LineGroup, glyph: char, position: i32) -> Vec<i32> {
    let touched = if glyph == smufl::staff_rest(Duration::DoubleWhole) {
        vec![position, position + 2]
    } else if glyph == smufl::staff_rest(Duration::Longa) {
        vec![position - 2, position, position + 2]
    } else if glyph == smufl::staff_rest(Duration::Whole)
        || glyph == smufl::staff_rest(Duration::Half)
    {
        vec![position]
    } else {
        Vec::new()
    };
    for &each in &touched {
        if (each + lines.middle_position()) % 2 == 0 && each.abs() <= lines.middle_position() {
            return Vec::new();
        }
    }
    touched
}

fn rest_y(lines: LineGroup, layout: &Layout, at: Spot) -> f32 {
    lines.y(at.staff, lines.middle_position() + layout.rest_position)
}

/// How many beams of a tremolo between two notes touch their stems: all of them between half notes,
/// which would otherwise look like quarters, and elsewhere those that the notes have anyway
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
    let event = &layout.placed.event;
    let scale = scale_of(event);
    let from_head = scale * stem_from_head(duration, first.shape, layout.stem_up) * lines.space;
    let to_head =
        scale * stem_length_from_head(duration, first.shape, layout.stem_up) * lines.space;
    let omits_stem = event.omits(Omission::Stem);
    let hides_stem = event.is_hidden() || event.hides(Omission::Stem);
    let (beams, joined_beams) = match (event.tremolo_place(), event.tremolo()) {
        (Some(_), Some(each)) => (each.beams(), beams_on_stems(duration, each)),
        _ => (duration.beams(), duration.beams()),
    };
    let tremolo_lines = layout.placed.event.tremolo_lines();
    let place = match layout.placed.beam {
        Some(role) => role.place,
        None => BeamPlace::ALONE,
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
            has_beam: !event.has_no(Omission::Beam),
            is_placed: false,
            from_y: lowest + from_head,
            stem_y: highest + to_head,
            beams,
            joined_beams,
            has_stem,
            omits_stem,
            hides_stem,
            tremolo_lines,
            place,
            event_box,
        }
    } else {
        BeamedNote {
            stem_x,
            stem_up: false,
            is_rest: false,
            is_hidden: event.is_hidden(),
            has_beam: !event.has_no(Omission::Beam),
            is_placed: false,
            from_y: highest - from_head,
            stem_y: lowest - to_head,
            beams,
            joined_beams,
            has_stem,
            omits_stem,
            hides_stem,
            tremolo_lines,
            place,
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
    /// The lines and the height of its staff
    pub(super) lines: LineGroup,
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
    let in_chord = note.heads.len() > 1;
    let mut ends: Vec<TieEnd> = Vec::new();
    let mut next: Vec<TieStart> = Vec::new();
    for each in note.heads {
        let y = note.lines.y(note.staff, each.position);
        ends.push(TieEnd {
            pitch: each.pitch,
            position: each.position,
            over_x: note.x + 0.25 * note.head,
            beside_x: note.x - gap,
            before_signs_x: None,
            y,
            taller: 0.0,
            stem_up: note.stem_up,
            in_chord,
        });
        if note.event.ties(each.pitch) {
            next.push(TieStart {
                pitch: each.pitch,
                position: each.position,
                over_x: note.x + 0.75 * note.head,
                beside_x: note.x + note.right + gap,
                past_stem_x: note.stem_up.then_some(note.x + note.right + gap),
                y,
                taller: 0.0,
                stem_up: note.stem_up,
                is_high: is_high(note.lines, note.staff, each.position),
                is_hidden: false,
                in_chord,
                side: note.event.side(diana_music::Sign::Tie),
                style: note.event.curve_style(diana_music::Sign::Tie),
                system: system.index,
            });
        }
    }
    draw_ties(canvas, system, ties, &ends);
    *ties = next;
}

/// Where a tie can end; its fields mean what they do in [`TieStart`], but on the left
#[derive(Clone, Copy)]
struct TieEnd {
    pitch: Pitch,
    position: i32,
    over_x: f32,
    beside_x: f32,
    /// To the left of the accidentals, for the second half of a broken tie; None without any
    before_signs_x: Option<f32>,
    y: f32,
    taller: f32,
    stem_up: bool,
    in_chord: bool,
}

/// A tie that is drawn, from its start to its end
struct TiePair {
    start: TieStart,
    end: TieEnd,
}

/// The open ties of a chord's upper half curve up, and those of its lower half down; None for a
/// single note, as its stem decides
fn chord_tie_above(count: usize, index: usize) -> Option<bool> {
    (count > 1).then_some(2 * index >= count)
}

/// Which way a tie between chords curves, by its place among the `count` ties that are drawn
/// there, counted from the lowest: the lower half down, the upper half up, and the middle one of
/// an odd number away from the stems, as a lone tie of a chord does too
fn column_above(index: usize, count: usize, pair: &TiePair) -> bool {
    if 2 * index + 1 == count {
        return away_from_stems(&pair.start, &pair.end);
    }
    2 * index >= count
}

/// Whether a tie that its stems decide curves up: not when both stems are up, but when both are
/// down; when they go different ways, only above the middle line
fn away_from_stems(start: &TieStart, end: &TieEnd) -> bool {
    if start.stem_up == end.stem_up {
        return !start.stem_up;
    }
    start.is_high
}

/// Whether a head at this position is above the middle line of its staff
fn is_high(lines: LineGroup, staff: f32, position: i32) -> bool {
    let middle = staff + lines.height() / 2.0;
    lines.y(staff, position) > middle + lines.space / 4.0
}

/// Draws each tie from `starts` that has an end of the same pitch; `ends` go from the lowest head
/// up
fn draw_ties(canvas: &mut Canvas, system: &System, starts: &[TieStart], ends: &[TieEnd]) {
    let mut pairs: Vec<TiePair> = Vec::new();
    for &end in ends {
        for &start in starts {
            if start.pitch == end.pitch {
                pairs.push(TiePair { start, end });
            }
        }
    }
    let count = pairs.len();
    for (index, pair) in pairs.iter().enumerate() {
        let above = if pair.start.in_chord || pair.end.in_chord {
            Some(column_above(index, count, pair))
        } else {
            None
        };
        canvas.hide(pair.start.is_hidden);
        draw_tie(canvas, system, pair.start, pair.end, above);
        canvas.hide(false);
    }
}

/// A short tie at each of these heads, all from this x, that has no other note at its other end;
/// returns the highest that one reaches
///
/// They curve like those between chords, and the heads without one do not count. Only a single one
/// of a note without a stem, or the middle one of several, is up when above the middle line
fn open_ties(
    canvas: &mut Canvas,
    lines: LineGroup,
    layout: &Layout,
    heads: &[&Head],
    at: Spot,
    from_x: f32,
) -> f32 {
    let space = lines.space;
    let mut high = f32::NEG_INFINITY;
    for (index, head) in heads.iter().enumerate() {
        let above = match layout.placed.side {
            Some(side) => side == Side::Above,
            None => {
                let has_stem = layout.placed.event.length().duration.has_stem();
                let is_middle = 2 * index + 1 == heads.len();
                if is_middle && (heads.len() > 1 || !has_stem) {
                    is_high(lines, at.staff, head.position)
                } else {
                    chord_tie_above(heads.len(), index).unwrap_or(!layout.stem_up)
                }
            }
        };
        let from_head = if above {
            CHORD_TIE_FROM_HEAD
        } else {
            -CHORD_TIE_FROM_HEAD
        };
        let y = lines.y(at.staff, head.position) + from_head * space;
        let to_x = from_x + OPEN_TIE * space;
        // These are solid in every style
        canvas.tie(from_x, to_x, y, space, above, CurveStyle::Solid);
        high = high.max(y + space / 2.0);
    }
    high
}

/// `above` is which way it curves between chords; None between single notes, as their stems decide
fn draw_tie(
    canvas: &mut Canvas,
    system: &System,
    start: TieStart,
    end: TieEnd,
    above: Option<bool>,
) {
    let space = system.lines.space;
    let is_beside = start.in_chord || end.in_chord;
    let above = match above {
        _ if start.side.is_some() => start.side == Some(Side::Above),
        Some(above) => above,
        None if start.position != end.position => !start.stem_up,
        None => away_from_stems(&start, &end),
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
        canvas.tie(from_x, to_x, from_y, space, above, start.style);
    } else {
        canvas.tie(
            from_x,
            from_x + HALF_TIE * space,
            from_y,
            space,
            above,
            start.style,
        );
        if let Some(to_x) = end.before_signs_x {
            let from_head = if above {
                CHORD_TIE_FROM_HEAD
            } else {
                -CHORD_TIE_FROM_HEAD
            };
            let to_y = end.y + from_head * space;
            canvas.tie(
                to_x - OPEN_TIE * space,
                to_x,
                to_y,
                space,
                above,
                start.style,
            );
            return;
        }
        let to_y = end.y + from_head;
        let half = if is_beside { CHORD_HALF_TIE } else { HALF_TIE };
        canvas.tie(to_x - half * space, to_x, to_y, space, above, start.style);
    }
}
