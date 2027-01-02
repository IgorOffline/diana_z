//! Each grace note as it is drawn: its heads, stem, flag, dots and slur

use crate::staff::ink::Ink;
use diana_music::{BeamPlace, Duration, Omission, Side};

use crate::smufl::{AUGMENTATION_DOT, grace_slash};
use crate::staff::System;
use crate::staff::arpeggio::schleifer_room;
use crate::staff::articulation::{ArticulationRow, HEAD_EDGE, articulations_on, is_small};
use crate::staff::beam::{
    BeamCutPair, BeamSize, BeamedNote, STEM_THICKNESS, beam_group, draw_stem, extra_stem,
    own_stem_length,
};
use crate::staff::canvas::{Canvas, Curve};
use crate::staff::event_box::{ChangeBox, SlurHeads, SmallNote};
use crate::staff::fret::is_on_string;
use crate::staff::head::{HeadColumn, half_head, stem_from_head, stem_length_from_head};
use crate::staff::layout::Layout;
use crate::staff::line::LineGroup;
use crate::staff::note::{
    DOT_ADVANCE, DOT_GAP, Spot, dot_positions, has_stem_on, heights, ledger_lines,
};
use crate::staff::slide::{SlideEnd, slides};
use crate::staff::tie::{SmallTieNote, TieStart, small_ties};
use crate::{Engraver, smufl};

use super::{
    GraceLayout, GraceNote, GraceRoom, MAX_SLUR_SLANT, SLASH_FROM_END, SLUR_CLEARANCE, SLUR_HEIGHT,
    SLUR_HEIGHT_PER_SPACE,
};

impl Engraver {
    /// Draws these grace notes of this staff in front of `at`, without a slur, and the slide that
    /// comes to them; returns the room they take, for the slurs too
    pub(in crate::staff) fn grace_notes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        staff: usize,
        grace: &GraceLayout,
        at: Spot,
        mut slide: Option<SlideEnd>,
    ) -> Option<GraceRoom> {
        let lines = system.lines_of(staff);
        let mut ties: Vec<TieStart> = Vec::new();
        let small = lines.small_scale() * lines.space;
        let mut around = ChangeBox {
            left: at.x - grace.room,
            right: at.x + grace.notes[grace.notes.len() - 1].x + small,
            low: f32::INFINITY,
            high: f32::NEG_INFINITY,
        };
        let mut notes: Vec<SmallNote> = Vec::new();
        let mut stems: Vec<BeamedNote> = Vec::new();
        for (index, note) in grace.notes.iter().enumerate() {
            let x = at.x + note.x;
            let spot = Spot { x, staff: at.staff };
            let is_hidden = note.event.is_hidden();
            self.grace_heads(canvas, lines, note, grace.stem_up, spot)?;
            self.draw_beside(canvas, lines, &note.after, spot, lines.small_scale())?;
            if let Some((_, high)) =
                self.draw_beside(canvas, lines, &note.before, spot, lines.small_scale())?
            {
                around.include(high);
            }
            if let Some((low, high)) = self.grace_front(canvas, lines, note, spot)? {
                around.include(low);
                around.include(high);
            }
            around.right = around.right.max(x + lines.small_scale() * note.after.end);
            let marks_right = lines.small_scale() * (heads_right(note) + note.marks_reach);
            around.right = around.right.max(x + marks_right);
            let tied = SmallTieNote {
                event: &note.event,
                heads: &note.heads,
                stem_up: grace.stem_up,
                x,
                lines,
                staff: at.staff,
                head: lines.small_scale() * note.head_width,
                right: lines.small_scale() * dots_right(lines, note),
            };
            small_ties(canvas, system, &tied, &mut ties);
            let has_front = note.event.arpeggio().is_some() || schleifer_room(&note.event) > 0.0;
            let front = if has_front { note.room } else { note.reach };
            let slide_end = SlideEnd {
                x: x - lines.small_scale() * front,
                heads: heights(lines, &note.event, &note.heads),
                rising: note.event.rising_slides().to_vec(),
                staff: at.staff,
                system: system.index,
            };
            if let Some(start) = slide.take() {
                slides(canvas, system, &start, &slide_end);
            }
            if note.event.slides() {
                slide = Some(SlideEnd {
                    x: x + self.slide_start(lines, grace, index)?,
                    ..slide_end
                });
            }
            let stem = self.grace_stem(lines, grace, index, at)?;
            let (start, end) = if grace.stem_up {
                (stem.from_y - small, stem.stem_y + small)
            } else {
                (stem.from_y + small, stem.stem_y - small)
            };
            around.include(start);
            around.include(end);
            let highest = note.heads[note.heads.len() - 1].position;
            let half = half_head(note.heads[0].shape) * small;
            let mut room = ChangeBox {
                left: x,
                right: x + lines.small_scale() * heads_right(note),
                low: lines.y(at.staff, note.heads[0].position) - half,
                high: lines.y(at.staff, highest) + half,
            };
            for side in [Side::Above, Side::Below] {
                if has_stem_on(&note.event, grace.stem_up, side) {
                    continue;
                }
                let mut signs = articulations_on(&note.event, grace.stem_up, side);
                signs.retain(|&sign| is_small(sign));
                let row = ArticulationRow {
                    signs: &signs,
                    heads: &note.heads,
                    head_edge: HEAD_EDGE,
                    x: x + lines.small_scale() * note.head_width / 2.0,
                    scale: lines.small_scale(),
                    padding: note.event.script_padding(),
                };
                if let Some(reach) = self.articulation_row(canvas, lines, at.staff, &row, side)? {
                    around.include(reach);
                    room.include(reach);
                }
            }
            if note.length.duration.has_stem() && !grace.is_beamed(index) {
                canvas.hide(is_hidden);
                let end = self.grace_flag(canvas, lines, grace, index, stem)?;
                canvas.hide(false);
                around.include(end);
                room.include(end);
            }
            stems.push(stem);
            notes.push(SmallNote {
                room,
                event: note.event.clone(),
                slur_heads: SlurHeads::of(
                    lines,
                    &note.event,
                    &note.heads,
                    Spot { x, staff: at.staff },
                    note.head_width,
                    lines.small_scale(),
                ),
            });
        }
        for beam in &grace.beams {
            let beamed = &stems[beam.start..beam.end];
            let middle = if grace.stem_up {
                f32::NEG_INFINITY
            } else {
                f32::INFINITY
            };
            let ends = beam_group(
                canvas,
                BeamSize::all(small),
                middle,
                beamed,
                BeamCutPair::NONE,
                None,
            );
            for (stem, &end) in beamed.iter().zip(&ends) {
                self.tremolo_on_stem(canvas, lines, stem, (end, true), lines.small_scale())?;
            }
            for (note, end) in notes[beam.start..beam.end].iter_mut().zip(ends) {
                around.include(end);
                note.room.include(end);
            }
        }
        Some(GraceRoom {
            around,
            notes,
            ties,
            slide,
        })
    }

    fn grace_heads(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        note: &GraceNote,
        stem_up: bool,
        at: Spot,
    ) -> Option<()> {
        let head = lines.small_scale() * note.head_width;
        for pair in self.grace_parentheses(lines, note)? {
            self.draw_parentheses(canvas, lines, &pair, at, lines.small_scale())?;
        }
        canvas.hide(note.event.is_hidden());
        for sign in &note.signs {
            self.draw_sign(canvas, lines, sign, at, lines.small_scale())?;
        }
        let column = HeadColumn {
            duration: note.length.duration,
            stem_up,
            widest: note.head_width,
            scale: lines.small_scale(),
        };
        for each in &note.heads {
            let x = at.x + lines.small_scale() * each.x;
            ledger_lines(
                canvas,
                lines,
                x,
                at.staff,
                each.position,
                head,
                lines.small_scale(),
            );
            let y = lines.y(at.staff, each.position);
            canvas.dip(each.ink.hidden_if(note.event.is_hidden()));
            self.head(canvas, &column, each, (x, y))?;
            canvas.hide(note.event.is_hidden());
        }
        if note.length.dots > 0 {
            let from = at.x + lines.small_scale() * (heads_right(note) + DOT_GAP * lines.space);
            for position in dot_positions(&note.heads) {
                let y = lines.y(at.staff, position);
                for dot in 0..note.length.dots {
                    let x = from + lines.small_scale() * f32::from(dot) * DOT_ADVANCE * lines.space;
                    let before = canvas.dip_unless_hidden(Ink::of(&note.event, Omission::Dots));
                    canvas.scaled_glyph(self, AUGMENTATION_DOT, x, y, lines.small_scale())?;
                    canvas.dip(before);
                }
            }
        }
        canvas.hide(false);
        Some(())
    }

    fn grace_stem(
        &self,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        at: Spot,
    ) -> Option<BeamedNote> {
        let note = &grace.notes[index];
        let head = note.head_width;
        let mut from = note.heads[0].position;
        let mut to = note.heads[note.heads.len() - 1].position;
        let first = if grace.stem_up {
            &note.heads[0]
        } else {
            &note.heads[note.heads.len() - 1]
        };
        let mut from_head = lines.small_scale()
            * stem_from_head(note.length.duration, first.shape, grace.stem_up)
            * lines.space;
        let mut to_head = lines.small_scale()
            * stem_length_from_head(note.length.duration, first.shape, grace.stem_up)
            * lines.space;
        let mut stem_x = at.x + note.x;
        let is_fret = is_on_string(first.shape);
        let beside = lines.small_scale() * (head - STEM_THICKNESS * lines.space);
        if is_fret {
            stem_x += beside / 2.0;
        } else if grace.stem_up {
            stem_x += beside;
        }
        if !grace.stem_up {
            (from, to) = (to, from);
            from_head = -from_head;
            to_head = -to_head;
        }
        if is_fret {
            // It does not go through the numbers of a chord
            from = to;
        }
        Some(BeamedNote {
            stem_x,
            stem_up: grace.stem_up,
            is_rest: false,
            is_hidden: note.event.is_hidden(),
            beam_ink: Ink::of(&note.event, Omission::Beam),
            is_placed: false,
            from_y: lines.y(at.staff, from) + from_head,
            stem_y: lines.y(at.staff, to) + to_head,
            beams: note.length.duration.beams(),
            joined_beams: note.length.duration.beams(),
            beam_gap: None,
            has_stem: true,
            omits_stem: false,
            stem_ink: Ink::of(&note.event, Omission::Stem),
            is_double: is_fret && note.length.duration == Duration::Half,
            tremolo_lines: note.event.tremolo_lines(),
            stem_scale: 1.0,
            asked_stem: None,
            place: grace.beam_place(index),
            event_box: 0,
        })
    }

    /// The stem of a grace note without a beam, and its flag; returns where the stem ends
    fn grace_flag(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        stem: BeamedNote,
    ) -> Option<f32> {
        let small = lines.small_scale() * lines.space;
        let toward = if grace.stem_up { 1.0 } else { -1.0 };
        let end = stem.stem_y + toward * own_stem_length(stem.beams, stem.tremolo_lines) * small;
        let thickness = STEM_THICKNESS * small;
        let before = canvas.dip_unless_hidden(stem.stem_ink);
        draw_stem(canvas, &stem, end, small);
        canvas.dip(before);
        canvas.dip_unless_hidden(Ink::of(&grace.notes[index].event, Omission::Flag));
        if let Some(flag) = smufl::flag(grace.notes[index].length.duration, grace.stem_up) {
            let flag_y = end - toward * extra_stem(stem.beams) * small;
            canvas.scaled_glyph(self, flag, stem.stem_x, flag_y, lines.small_scale())?;
            if grace.is_slashed {
                let glyph = grace_slash(grace.stem_up);
                let slash = self.outline(glyph)?.bounds;
                let x = stem.stem_x + thickness
                    - lines.small_scale() * (slash.x_min + slash.x_max) / 2.0;
                let middle = lines.small_scale() * (slash.y_min + slash.y_max) / 2.0;
                let y = end - toward * SLASH_FROM_END * small - middle;
                canvas.scaled_glyph(self, glyph, x, y, lines.small_scale())?;
            }
        }
        canvas.dip(before);
        self.tremolo_on_stem(canvas, lines, &stem, (end, false), lines.small_scale())?;
        Some(end)
    }

    /// The slur at the heads of the grace notes, on this side of them, to the note they belong to;
    /// returns how far it reaches
    pub(super) fn grace_slur(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        notes: &[SmallNote],
        at: Spot,
        side: Side,
    ) -> Option<f32> {
        let space = lines.space;
        let grace = layout.grace.as_ref()?;
        let (toward, nearest) = match side {
            Side::Above => (1.0, layout.heads.len() - 1),
            Side::Below => (-1.0, 0),
        };
        // All heights are measured toward its side, past the heads and the dots or lines at them
        let edge = |note: &SmallNote| match side {
            Side::Above => note.room.high + SLUR_CLEARANCE * space,
            Side::Below => SLUR_CLEARANCE * space - note.room.low,
        };
        let head_middle = lines.small_scale() * grace.notes[0].head_width / 2.0;
        let from_x = at.x + grace.notes[0].x + head_middle;
        let from_y = edge(&notes[0]);
        let half = half_head(layout.heads[0].shape);
        let head_y = lines.y(at.staff, layout.heads[nearest].position);
        let to_y = toward * head_y + (half + SLUR_CLEARANCE) * space;
        // A stem on its side is in its way, unless the slur comes too steeply from the other side
        let has_stem_there = layout.stem_up == (side == Side::Above);
        let beside_stem = at.x - SLUR_CLEARANCE * space;
        let is_steep = from_y - to_y > beside_stem - from_x;
        let to_x = if side == Side::Below && has_stem_there && !is_steep {
            beside_stem
        } else {
            at.x + head_middle
        };
        let run = to_x - from_x;
        let mut height = SLUR_HEIGHT * space + SLUR_HEIGHT_PER_SPACE * run;
        let mut go_past = |x: f32, y: f32| {
            let t = (x - from_x) / run;
            if t > 0.0 && t < 1.0 {
                let line = from_y + t * (to_y - from_y);
                height = height.max((y - line) / (4.0 * t * (1.0 - t)));
            }
        };
        // Around the first and the last head too, when it goes far up or down between them
        go_past(from_x + head_middle, from_y);
        go_past(at.x, to_y);
        for (note, small_note) in grace.notes.iter().zip(notes).skip(1) {
            go_past(at.x + note.x + head_middle, edge(small_note));
        }
        let (from, to) = ((from_x, toward * from_y), (to_x, toward * to_y));
        let curve = Curve::between(from, to, toward * height);
        canvas.slur(
            &curve,
            space,
            grace.notes[0].event.curve_style(diana_music::Sign::Slur),
        );
        Some(toward * (from_y.max(to_y) + height))
    }

    /// The slur of grace notes on the side of their stems, as in one of several voices: from the
    /// ends of these, which are at the edge of `around`, to the head of the note they belong to,
    /// but not much steeper than others; returns how far it reaches
    pub(super) fn grace_slur_at_stems(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        side: Side,
        around: ChangeBox,
    ) -> Option<f32> {
        let space = lines.space;
        let grace = layout.grace.as_ref()?;
        let head = self.head_width(&layout.placed.event)?;
        let small_head = lines.small_scale() * grace.notes[0].head_width;
        let from_x = at.x + grace.notes[0].x + small_head / 2.0;
        let (toward, nearest, stems, to_x) = match side {
            Side::Above => {
                let nearest = layout.heads[layout.heads.len() - 1].position;
                (1.0, nearest, around.high, at.x + head / 2.0)
            }
            Side::Below => {
                let to_x = at.x - SLUR_CLEARANCE * space;
                (-1.0, layout.heads[0].position, around.low, to_x)
            }
        };
        let mut from_y = toward * stems + SLUR_CLEARANCE * space;
        let half = half_head(layout.heads[0].shape);
        let mut to_y = toward * lines.y(at.staff, nearest) + (half + SLUR_CLEARANCE) * space;
        let run = to_x - from_x;
        let steepest = if grace.notes.len() > 1 {
            0.0
        } else {
            MAX_SLUR_SLANT * run
        };
        to_y = to_y.max(from_y - steepest);
        from_y = from_y.max(to_y - steepest);
        let height = SLUR_HEIGHT * space + SLUR_HEIGHT_PER_SPACE * run;
        let (from, to) = ((from_x, toward * from_y), (to_x, toward * to_y));
        let curve = Curve::between(from, to, toward * height);
        canvas.slur(
            &curve,
            space,
            grace.notes[0].event.curve_style(diana_music::Sign::Slur),
        );
        Some(toward * (from_y.max(to_y) + height))
    }
}

/// How far the heads and dots reach to the right, before they are made smaller
pub(super) fn dots_right(lines: LineGroup, note: &GraceNote) -> f32 {
    let mut right = heads_right(note);
    if note.length.dots > 0 {
        right += (DOT_GAP + DOT_ADVANCE * f32::from(note.length.dots)) * lines.space;
    }
    right
}

/// How far the heads reach to the right, before they are made smaller
pub(super) fn heads_right(note: &GraceNote) -> f32 {
    let mut right = 0.0_f32;
    for each in &note.heads {
        right = right.max(each.x + note.head_width);
    }
    right
}

impl GraceLayout {
    pub(super) fn is_beamed(&self, index: usize) -> bool {
        for beam in &self.beams {
            if index >= beam.start && index < beam.end {
                return true;
            }
        }
        false
    }

    /// How the beams at this note go on; those of a note without any have no meaning
    pub(super) fn beam_place(&self, index: usize) -> BeamPlace {
        for (beam, places) in self.beams.iter().zip(&self.places) {
            if index >= beam.start && index < beam.end {
                return places[index - beam.start];
            }
        }
        BeamPlace::ALONE
    }
}
