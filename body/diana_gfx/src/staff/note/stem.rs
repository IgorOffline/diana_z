//! The stems of notes and chords, and the strokes of their tremolos

use crate::staff::ink::Ink;
use diana_music::{BeamPlace, Duration, Event, HeadShape, Omission, TremoloPlace};

use crate::staff::beam::{
    AskedStem, BeamCut, BeamCutPair, BeamSize, BeamedNote, STEM_LENGTH, STEM_THICKNESS,
    TREMOLO_FROM_HEAD, beam_group, draw_stem, extra_stem, own_stem_length, stem_scale,
    tremolo_from_end,
};
use crate::staff::canvas::Canvas;
use crate::staff::event_box::is_across;
use crate::staff::fret::is_on_string;
use crate::staff::head::{HeadColumn, stem_from_head, stem_length_from_head};
use crate::staff::layout::Layout;
use crate::staff::line::LineGroup;
use crate::staff::size::scale_of;
use crate::staff::slur::FROM_BEFORE;
use crate::staff::{System, Voice};
use crate::{Engraver, smufl};

use super::Spot;

impl Engraver {
    /// Returns how far they reach to the right of `at.x`
    pub(super) fn heads_and_stem(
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
            is_whole &= !event.omits(sign) && Ink::of(event, sign) == Ink::PLAIN;
        }
        let is_one_glyph = is_plain
            && duration != Duration::Longa
            && scale == 1.0
            && lines.scale == 1.0
            && is_whole
            && stem_scale(event) == 1.0
            && layout.heads[0].ink == Ink::PLAIN
            && (!duration.has_stem() || reaches_middle(lines, layout));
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
            canvas.dip(each.ink.hidden_if(event.is_hidden() || each.is_merged));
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
            self.beams(canvas, system, voice, None)?;
        }
        Some(0.0)
    }

    /// Draws the beams of the notes that wait for them, and their stems; `line_end` is where the
    /// line ends when they go on in the next one
    pub(in crate::staff) fn beams(
        &self,
        canvas: &mut Canvas,
        system: &System,
        voice: &mut Voice,
        line_end: Option<f32>,
    ) -> Option<()> {
        if voice.beam.is_empty() {
            return Some(());
        }
        let first = &voice.boxes[voice.beam[0].event_box];
        let last = &voice.boxes[voice.beam[voice.beam.len() - 1].event_box];
        let cuts = BeamCutPair {
            before: first.beam.filter(|role| !role.first).map(|role| BeamCut {
                x: first.left - FROM_BEFORE * system.lines.space,
                beams: role.beams_before,
            }),
            after: line_end.map(|x| BeamCut {
                x,
                beams: last.beam.map_or(0, |role| role.beams_after),
            }),
        };
        let lines = system.lines_of(last.staff);
        let is_across = is_across(&voice.boxes[voice.beam[0].event_box..]);
        let middle = if !is_across {
            system.staves[last.staff] + lines.height() / 2.0
        } else if voice.beam.iter().rfind(|note| !note.is_rest)?.stem_up {
            f32::NEG_INFINITY
        } else {
            f32::INFINITY
        };
        if cuts.before.is_none() {
            voice.beam_ends = first.beam_ends;
        }
        // From the middle line of the staff that the beam starts on
        let first_lines = system.lines_of(first.staff);
        let first_middle = system.staves[first.staff] + first_lines.height() / 2.0;
        let fixed = voice.beam_ends.map(|(left, right)| {
            let hundredth = first_lines.scale * lines.space / 100.0;
            (
                first_middle + left as f32 * hundredth,
                first_middle + right as f32 * hundredth,
            )
        });
        let ends = beam_group(
            canvas,
            BeamSize::on(lines),
            middle,
            &voice.beam,
            cuts,
            fixed,
        );
        for (note, end) in voice.beam.iter().zip(ends) {
            if !(is_across && system.is_trial) {
                voice.boxes[note.event_box].include(end);
            }
            canvas.hide(note.is_hidden);
            self.tremolo_on_stem(canvas, lines, note, (end, true), lines.scale)?;
        }
        canvas.hide(false);
        voice.beam.clear();
        Some(())
    }

    /// The stem of a chord or a note with a tremolo, without a beam, and its flag; returns how far
    /// they reach
    pub(super) fn chord_stem(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        stem: BeamedNote,
    ) -> Option<f32> {
        let middle = at.staff + lines.height() / 2.0;
        let usual = own_stem_length(stem.beams, stem.tremolo_lines);
        let length = stem.stem_scale * usual * lines.scale * lines.space;
        let end = if layout.stem_up {
            (stem.stem_y + length).max(middle)
        } else {
            (stem.stem_y - length).min(middle)
        };
        let thickness = STEM_THICKNESS * lines.space;
        let event = &layout.placed.event;
        if !stem.omits_stem {
            canvas.dip(stem.stem_ink);
            draw_stem(canvas, &stem, end, lines.space);
        }
        let flag_ink = Ink::of(event, Omission::Flag);
        canvas.dip(flag_ink.hidden_if(stem.stem_ink.is_hidden));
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
        let tremolo = self.tremolo_on_stem(canvas, lines, &stem, (end, false), lines.scale)?;
        Some(stem.stem_x + reach.max(tremolo) - at.x)
    }

    /// The lines of a tremolo through a stem that ends at `end`, in the middle between the head and
    /// the beams, or next to the head when flags hang down beside the stem; returns how far
    /// they reach to the right of the stem, 0 without any; all of it is `scale` times as large
    pub(in crate::staff) fn tremolo_on_stem(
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
    pub(super) fn tremolo_without_stem(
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
        let scale = lines.scale;
        let height = scale * (bounds.y_max - bounds.y_min);
        let away = TREMOLO_FROM_HEAD * scale * lines.space + height / 2.0;
        let y = if layout.stem_up {
            lines.y(at.staff, layout.heads[layout.heads.len() - 1].position) + away
        } else {
            lines.y(at.staff, layout.heads[0].position) - away
        };
        let head = self.head_width(&layout.placed.event)?;
        self.tremolo(canvas, glyph, (at.x + head / 2.0, y), scale)?;
        let event_box = voice.boxes.last_mut()?;
        event_box.include(y - height / 2.0);
        event_box.include(y + height / 2.0);
        Some(0.0)
    }

    pub(super) fn tremolo(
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
}

/// How many beams of a tremolo between two notes touch their stems: all of them between half notes,
/// which would otherwise look like quarters, and elsewhere those that the notes have anyway
pub(super) fn beams_on_stems(written: Duration, each: Duration) -> u32 {
    if written == Duration::Half {
        each.beams()
    } else {
        written.beams()
    }
}

/// How many more beams of a tremolo do not touch the stems, as the music says: only between half
/// notes, as elsewhere all do that the notes do not have anyway
fn gap_count(event: &Event, written: Duration) -> u32 {
    if written == Duration::Half {
        event.beam_gap_count()
    } else {
        0
    }
}

/// Where the stem of a beamed note or a chord starts; `head` is how wide its heads are,
/// and `event_box` the index of its box in the part
pub(super) fn stem(
    lines: LineGroup,
    layout: &Layout,
    at: Spot,
    head: f32,
    event_box: usize,
) -> BeamedNote {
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
    let is_fret = is_on_string(first.shape);
    let from_head = scale * stem_from_head(duration, first.shape, layout.stem_up) * lines.space;
    let to_head =
        scale * stem_length_from_head(duration, first.shape, layout.stem_up) * lines.space;
    let omits_stem = event.omits(Omission::Stem);
    let stem_ink = Ink::of(event, Omission::Stem).hidden_if(event.is_hidden());
    let beam_ink = Ink::of(event, Omission::Beam).hidden_if(event.omits(Omission::Beam));
    let (beams, joined_beams) = match (event.tremolo_place(), event.tremolo()) {
        (Some(_), Some(each)) => {
            let joined = beams_on_stems(duration, each);
            (
                each.beams(),
                joined.saturating_sub(gap_count(event, duration)),
            )
        }
        _ => (duration.beams(), duration.beams()),
    };
    let beam_gap = event.beam_gap().map(|gap| gap as f32 / 100.0);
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
        _ if is_fret => at.x + (head - STEM_THICKNESS * lines.space) / 2.0,
        _ if layout.stem_up => at.x + head - STEM_THICKNESS * lines.space,
        _ => at.x,
    };
    if layout.stem_up {
        BeamedNote {
            stem_x,
            stem_up: true,
            is_rest: false,
            is_hidden: event.is_hidden(),
            beam_ink,
            is_placed: false,
            // It does not go through the numbers of a chord
            from_y: if is_fret { highest } else { lowest } + from_head,
            stem_y: highest + to_head,
            beams,
            joined_beams,
            beam_gap,
            has_stem,
            omits_stem,
            stem_ink,
            is_double: is_fret && duration == Duration::Half,
            tremolo_lines,
            stem_scale: stem_scale(event),
            asked_stem: AskedStem::of(event, beams),
            place,
            event_box,
        }
    } else {
        BeamedNote {
            stem_x,
            stem_up: false,
            is_rest: false,
            is_hidden: event.is_hidden(),
            beam_ink,
            is_placed: false,
            from_y: if is_fret { lowest } else { highest } - from_head,
            stem_y: lowest - to_head,
            beams,
            joined_beams,
            beam_gap,
            has_stem,
            omits_stem,
            stem_ink,
            is_double: is_fret && duration == Duration::Half,
            tremolo_lines,
            stem_scale: stem_scale(event),
            asked_stem: AskedStem::of(event, beams),
            place,
            event_box,
        }
    }
}

/// Whether the usual stem of this single note is long enough, as it goes at least to the middle
/// line of its staff
fn reaches_middle(lines: LineGroup, layout: &Layout) -> bool {
    let over_middle = layout.heads[0].position - lines.middle_position();
    let to_middle = if layout.stem_up {
        -over_middle
    } else {
        over_middle
    };
    // Two steps are one space
    to_middle as f32 / 2.0 <= STEM_LENGTH
}
