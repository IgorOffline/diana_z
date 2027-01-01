//! One bar of a system: its notes, rests and clefs, and the barline that ends it

use diana_music::{Bar, Barline, StaffSign};

use super::accidental::AccidentalMemory;
use super::bar_rest::{empty_bar_gap, is_only_rests};
use super::canvas::Canvas;
use super::ending::Edge;
use super::event_box::ChangeBox;
use super::grace::GraceGroup;
use super::later::LaterLayout;
use super::layout::Layout;
use super::lyrics::SungBox;
use super::note::Spot;
use super::part::Part;
use super::staff_lines::ColumnFront;
use super::system::{System, columns};
use super::voice::make_room_for_visitors;
use crate::{Engraver, smufl};

use super::{AfterBarline, MIN_GAP, PlaceMap, THIN_BARLINE, gap};

/// The least room after the last stem of a line under a beam that goes on in the next one, in
/// staff spaces
const BEAM_TO_LINE_END: f32 = 2.0;

impl Engraver {
    /// Draws what ends this bar at `x`, on every staff: a barline, a repeat sign or what the music
    /// asks for; returns where it ends
    pub(super) fn barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        bar: Bar,
        ends_system: bool,
        x: f32,
    ) -> Option<f32> {
        let ends_music = system.is_last && ends_system;
        let tick = if ends_music {
            system.music_end
        } else {
            bar.end
        };
        let looks = system.looks(StaffSign::BarLine, tick);
        if !system.has_barlines(&looks) {
            return Some(x);
        }
        if let Some(&sign) = system.repeat_signs.get(&tick) {
            let sign = if ends_system {
                sign.at_line_end()
            } else {
                Some(sign)
            };
            if let Some(sign) = sign {
                return self.repeat_sign(canvas, system, sign, &looks, x);
            }
        }
        if let Some(&barline) = system.barlines.get(&tick) {
            return self.own_barline(canvas, system, barline, &looks, x);
        }
        // No barline where the bar goes on, as after a line break in a cadenza, or where the music
        // ends inside it; a complete last bar ends with a plain one unless the music asks otherwise
        if system.bars_go_on.contains(&tick) || tick < bar.end {
            return Some(x);
        }
        Some(system.barline(canvas, &looks, x, THIN_BARLINE))
    }

    /// Draws the notes and rests of one bar from `x`, and the clefs that change after them;
    /// returns where its barline goes, and adds to `places` what is in it
    pub(super) fn bar(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        bar: Bar,
        x: f32,
        places: &mut PlaceMap,
    ) -> Option<f32> {
        let space = system.lines.space;
        let columns = columns(parts, system, bar);
        let mut written: Vec<AccidentalMemory> = Vec::new();
        for part in parts.iter_mut() {
            let before = part.written.take();
            let has_new_key = part.key_at(bar.start).is_some();
            written.push(match before {
                Some(mut before) if !has_new_key => {
                    if !system.bars_go_on.contains(&bar.start) {
                        before.next_bar();
                    }
                    before
                }
                _ => AccidentalMemory::new(part.key),
            });
        }

        let mut has_many_rests = false;
        // The rests that fill the bar: they are drawn when its width is known
        let mut bar_rests: Vec<BarRest> = Vec::new();
        let mut bar_left = x;
        let mut first_column = x;
        let mut x = x;
        // A note of an earlier bar may go on in this one, until something starts here or up to its
        // end
        let end = bar.end.min(system.music_end);
        let only_rests = is_only_rests(parts, bar);
        let first_start = columns.first().map_or(end, |&start| start);
        if bar.start >= system.start && first_start > bar.start {
            x += system.stretch * gap(first_start - bar.start) * space;
        }
        for (index, &start) in columns.iter().enumerate() {
            let mut barline: Option<f32> = None;
            let mut own_barline: Option<Edge> = None;
            let mut signs_left = x;
            if start != system.start {
                // Those at the start of the bar were drawn before its barline, as the breath marks
                // below were
                if start != bar.start {
                    x = self.after_graces(canvas, system, parts, &mut written, start, x)?;
                }
                for (part, written) in parts.iter().zip(&mut written) {
                    if let Some(key) = part.key_at(start) {
                        written.change_key(key);
                    }
                    if part.clef_at(start) != part.clef {
                        written.change_clef();
                    }
                }
                if start != bar.start {
                    x = self.breaths(canvas, system, parts, start, x)?;
                }
                signs_left = x;
                x = self.clef_changes(canvas, system, parts, start, x)?;
                if start == bar.start {
                    barline = places.edges.get(&start).map(|edge| edge.left);
                } else {
                    let left = x;
                    let looks = system.looks(StaffSign::BarLine, start);
                    if !system.has_barlines(&looks) {
                        // Nothing is there
                    } else if let Some(&sign) = system.repeat_signs.get(&start) {
                        barline = Some(left);
                        let right = self.repeat_sign(canvas, system, sign, &looks, x)?;
                        own_barline = Some(Edge { left, right });
                        x = right + space;
                    } else if let Some(&own) = system.barlines.get(&start)
                        && own != Barline::Hidden
                    {
                        barline = Some(left);
                        let right = self.own_barline(canvas, system, own, &looks, x)?;
                        own_barline = Some(Edge { left, right });
                        x = right + space;
                    }
                }
                x = self.key_changes(canvas, system, parts, start, x)?;
                if let Some(time) = system.time_with_passing_at(start) {
                    let left = x;
                    x = self.time_signature(canvas, system, time, start, left)?;
                    if x > left {
                        places.times.insert(start, left);
                    }
                }
            }
            places
                .edges
                .entry(start)
                .or_insert(Edge { left: x, right: x });
            let mut room = 0.0_f32;
            let mut layouts: Vec<Vec<Option<Layout>>> = Vec::new();
            for (staff, written) in written.iter_mut().enumerate() {
                written.set_line_start(start == system.start);
                written.set_now(start);
                written.set_style(system.accidental_style(staff, start));
            }
            let mut graces: Vec<Vec<GraceGroup>> = Vec::new();
            for part in parts.iter() {
                graces.push(self.part_graces(system, part, start, &mut written)?);
            }
            system.groups.share_notes(&mut written);
            for (part, graces) in parts.iter().zip(graces) {
                layouts.push(self.part_layouts(system, part, start, graces, &mut written)?);
            }
            system.groups.share_notes(&mut written);
            make_room_for_visitors(&mut layouts);
            let mut laters: Vec<Vec<LaterLayout>> = Vec::new();
            for part in parts.iter() {
                laters.push(self.later_layouts(system.lines, part, start)?);
            }
            for (part, laters) in parts.iter().zip(&laters) {
                for later in laters {
                    room = room.max(later.room);
                    if let Some(front) = later.verse_numbers {
                        room = room.max(part.lyrics_end + front - x);
                    }
                }
            }
            let mut figures_end = 0.0_f32;
            for part in parts.iter() {
                let (left, right) = self.figure_room(system.lines, part, start)?;
                room = room.max(left);
                figures_end = figures_end.max(right);
            }
            for (part, layouts) in parts.iter().zip(&layouts) {
                for layout in layouts.iter().flatten() {
                    room = room.max(layout.room);
                    // The sign of the middle pedal starts after the last one
                    if let Some(reach) = &layout.sostenuto {
                        room = room.max(part.pedal_end + reach.left - x);
                    }
                    // Names and grids of chords may be over other notes, but not over each other
                    for label in &layout.labels {
                        if let Some(end) = part.label_ends.get(&label.line) {
                            room = room.max(end + label.left - layout.x - x);
                        }
                    }
                    // The number of a verse too, which may be under a clef
                    if let Some(front) = layout.verse_numbers {
                        room = room.max(part.lyrics_end + front - x);
                    }
                }
            }
            if start == bar.start {
                bar_left = x - space;
                first_column = x + room;
            }
            x += room;
            if let Some(barline) = barline {
                places.after_barlines.push(AfterBarline { x, barline });
            }
            if start != bar.start {
                let front = ColumnFront {
                    tick: start,
                    signs: signs_left,
                    barline: own_barline,
                    notes: x,
                };
                let turns = system.turns_in_bar(parts, &layouts, &front);
                places.line_turns.extend(turns);
            }

            let mut advance = 0.0_f32;
            let mut marks_end = figures_end;
            for part in parts.iter_mut() {
                part.place_figures(start, x);
            }
            // Where the notes and rests at this place end, in all voices
            let mut column_right = x;
            let mut graces: Vec<(usize, ChangeBox)> = Vec::new();
            for ((index_of_part, part), layouts) in parts.iter_mut().enumerate().zip(layouts) {
                for (voice, layout) in part.voices.iter_mut().zip(layouts) {
                    let Some(layout) = layout else {
                        continue;
                    };
                    if let Some(word_end) = layout.word_end {
                        part.word_end = x + word_end;
                    } else if let Some(grace) = &layout.grace {
                        let signs = grace.small_signs(x + layout.x);
                        if let Some(word_end) = self.small_word_end(system.lines, &signs)? {
                            part.word_end = word_end;
                        }
                    }
                    if let Some(reach) = &layout.sostenuto {
                        part.pedal_end = x + reach.right;
                    }
                    part.lyrics_end = part.lyrics_end.max(x + layout.lyrics_right);
                    for label in &layout.labels {
                        let end = x + layout.x + label.right;
                        part.label_ends.insert(label.line, end);
                    }
                    if layout.placed.event.fills_bar() {
                        let head = self.width(smufl::NOTEHEAD_BLACK)?;
                        part.sung
                            .push(SungBox::of_bar_rest(&layout.placed, x, head));
                        has_many_rests |= layout.placed.event.bar_count() > 1;
                        advance =
                            advance.max(self.bar_rest_width(system.lines, &layout.placed.event)?);
                        marks_end = marks_end.max(layout.marks_end);
                        bar_rests.push(BarRest {
                            part: index_of_part,
                            voice: layout.placed.voice,
                            layout,
                        });
                        continue;
                    }
                    let at = Spot {
                        x: x + layout.x,
                        staff: system.staves[layout.placed.staff],
                    };
                    let slide = voice.slide.clone();
                    let grace = self.grace(canvas, system, &layout, at, slide)?;
                    if let Some(grace) = &grace {
                        voice.ties.extend(&grace.ties);
                        voice.slide = grace.slide.clone();
                    }
                    let width = self.event(canvas, system, &layout, at, voice)?;
                    if let Some(trill) = &layout.trill_head {
                        let lines = system.lines_of(layout.placed.staff);
                        let taken = self.draw_trill_head(canvas, lines, trill, at)?;
                        graces.push((layout.placed.staff, taken));
                    }
                    if let Some(event) = voice.boxes.last_mut() {
                        column_right = column_right.max(event.right);
                        if let Some(grace) = grace {
                            graces.push((layout.placed.staff, grace.around));
                            event.grace_notes = grace.notes;
                        }
                    }
                    let turn = layout.placed.beam.map_or(0.0, |role| role.room_after());
                    advance = advance.max(layout.x + width + turn * space);
                    marks_end = marks_end.max(layout.x + layout.marks_end);
                }
            }
            for (staff, grace) in graces {
                parts[staff].graces.push(grace);
            }
            for (part, laters) in parts.iter_mut().zip(&laters) {
                for later in laters {
                    marks_end = marks_end.max(later.marks_end);
                    if let Some(word_end) = later.word_end {
                        part.word_end = x + word_end;
                    }
                    part.lyrics_end = part.lyrics_end.max(x + later.lyrics_right);
                    part.sung.extend(later.sung(x));
                    // They belong to the note that goes on, which is the last one of its voice
                    if later.has_dynamic()
                        && let Some(event) = part.voices[later.voice].boxes.last_mut()
                    {
                        event.signs_later.push(later.sign(x, column_right));
                    }
                }
            }
            let is_last = index == columns.len() - 1;
            let next = if is_last { bar.end } else { columns[index + 1] };
            let mut least = marks_end + MIN_GAP * space;
            for span in &system.hairpin_spans {
                least = least.max(span.share(start, next) * space);
            }
            let mut column_gap = gap(next - start);
            if only_rests {
                column_gap = column_gap.max(empty_bar_gap(bar, system.usual_shortest));
            }
            x += (advance + system.stretch * column_gap * space).max(least);
            // Other notes may stand over a word such as cresc., but not what ends it
            for part in parts.iter() {
                if next == system.end || part.ends_hairpin_at(next) {
                    x = x.max(part.word_end + MIN_GAP * space);
                }
                if next == system.end {
                    x = x.max(part.pedal_end);
                    for voice in &part.voices {
                        if let Some(note) = voice.beam.last() {
                            x = x.max(note.stem_x + BEAM_TO_LINE_END * space);
                        }
                    }
                    for end in part.label_ends.values() {
                        x = x.max(*end);
                    }
                }
            }
        }
        let x = x - 0.5 * space;
        let bar_right = self.after_graces(canvas, system, parts, &mut written, end, x)?;
        for rest in &bar_rests {
            let at = Spot {
                x: first_column,
                staff: system.staves[rest.layout.placed.staff],
            };
            let voice = &mut parts[rest.part].voices[rest.voice];
            self.bar_rest(
                canvas,
                system,
                &rest.layout,
                at,
                (bar_left, bar_right),
                voice,
            )?;
        }
        for (part, mut written) in parts.iter_mut().zip(written) {
            if has_many_rests {
                written.forget_notes();
            }
            if part.clef_at(bar.end) != part.clef {
                written.change_clef();
            }
            part.written = Some(written);
        }
        // What is at the start of the next bar is in front of the barline
        let x = self.breaths(canvas, system, parts, end, bar_right)?;
        self.clef_changes(canvas, system, parts, bar.end, x)
    }
}

/// A rest that fills a bar, until it is drawn
struct BarRest {
    part: usize,
    voice: usize,
    layout: Layout,
}
