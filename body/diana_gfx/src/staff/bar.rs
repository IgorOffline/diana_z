//! One bar of a system: its notes, rests and clefs, and the barline that ends it

use diana_music::{Bar, Barline, StaffSign};

use super::accidental::AccidentalMemory;
use super::bar_rest::{empty_bar_width, is_only_rests};
use super::canvas::Canvas;
use super::clef_change::{CLEF_TO_BARLINE, ClefPlace, NewClef};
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

use super::spacing::{Before, Cursor, WHOLE_BAR_GAP, shortest_playing};
use super::{AfterBarline, MIN_GAP, PlaceMap, THIN_BARLINE};

/// The least room after the last stem of a line under a beam that goes on in the next one, in
/// staff spaces
const BEAM_TO_LINE_END: f32 = 2.0;

/// How much nearer a barline is to a note with a stem than another note would be, in staff spaces
const STEM_TO_BARLINE: f32 = 0.18;
/// Between the room of a rest that fills a bar and a small clef after it
const REST_TO_CLEF: f32 = 0.5;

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

    /// Draws the notes and rests of one bar after what is in `front` of it, and the clefs that
    /// change after them; returns where its barline goes, and adds to `places` what is in it
    pub(super) fn bar(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        bar: Bar,
        front: Cursor,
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
        let mut cursor = front;
        // Where what is on each staff ends, with the room after it, for small clefs
        let mut staff_ends = vec![front.least; parts.len()];
        let mut bar_left = front.right;
        let mut first_column = front.usual;
        // A note of an earlier bar may go on in this one, until something starts here or up to its
        // end
        let end = bar.end.min(system.music_end);
        let only_rests = is_only_rests(parts, bar);
        let first_start = columns.first().map_or(end, |&start| start);
        if bar.start >= system.start && first_start > bar.start {
            let ticks = first_start - bar.start;
            let room = system.spacing.gap(ticks, ticks);
            cursor.move_by(system.stretch * room.max(MIN_GAP) * space);
        }
        for (index, &start) in columns.iter().enumerate() {
            let mut barline: Option<f32> = None;
            let mut own_barline: Option<Edge> = None;
            let mut signs_left = cursor.usual;
            let mut new_clefs: Vec<NewClef> = Vec::new();
            if start != system.start {
                // Those at the start of the bar were drawn before its barline, as the breath marks
                // below were
                let notes_end = cursor.least;
                if start != bar.start {
                    let x = cursor.least;
                    cursor.push(self.after_graces(
                        canvas,
                        system,
                        parts,
                        &mut written,
                        start,
                        x,
                    )?);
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
                    cursor.push(self.breaths(canvas, system, parts, start, cursor.least)?);
                }
                if cursor.least > notes_end {
                    staff_ends.fill(cursor.least);
                }
                new_clefs = self.clef_changes(system, parts, start)?;
                if start == bar.start || has_signs_at(system, parts, start) {
                    // What comes after them is in one row on all staves
                    let left = cursor.for_clef(cursor.least);
                    let clefs_end = self.draw_clefs(canvas, system, parts, &new_clefs, left)?;
                    new_clefs.clear();
                    if clefs_end > left {
                        signs_left = left;
                        cursor = cursor.past(Before::ClefChange, clefs_end);
                    }
                }
                if start == bar.start {
                    barline = places.edges.get(&start).map(|edge| edge.left);
                } else {
                    let left = match cursor.before {
                        Before::ClefChange => cursor.right + CLEF_TO_BARLINE * space,
                        _ => cursor.usual,
                    };
                    let looks = system.looks(StaffSign::BarLine, start);
                    if !system.has_barlines(&looks) {
                        // Nothing is there
                    } else if let Some(&sign) = system.repeat_signs.get(&start) {
                        barline = Some(left);
                        let right = self.repeat_sign(canvas, system, sign, &looks, left)?;
                        own_barline = Some(Edge { left, right });
                    } else if let Some(&own) = system.barlines.get(&start)
                        && own != Barline::Hidden
                    {
                        barline = Some(left);
                        let right = self.own_barline(canvas, system, own, &looks, left)?;
                        own_barline = Some(Edge { left, right });
                    }
                    if let Some(edge) = own_barline {
                        cursor = Cursor::after(Before::Barline, edge.right, space);
                    }
                }
                let key_left = cursor.for_key();
                let keys_end = self.key_changes(canvas, system, parts, start, key_left)?;
                if keys_end > key_left {
                    signs_left = signs_left.min(key_left);
                    cursor = cursor.past(Before::Key, keys_end);
                }
                if let Some(time) = system.time_with_passing_at(start) {
                    let left = cursor.for_time();
                    let times_end = self.time_signature(canvas, system, time, start, left)?;
                    if times_end > left {
                        places.times.insert(start, left);
                        signs_left = signs_left.min(left);
                        cursor = cursor.past(Before::Time, times_end);
                    }
                }
            }
            if cursor.before != Before::Note {
                staff_ends.fill(cursor.least);
            }
            let least = cursor.least;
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
                    room = room.max(part.column_after_syllables(&later.syllables, 0.0) - least);
                    if let Some(front) = later.verse_numbers {
                        room = room.max(part.lyrics_end + front - least);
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
                    let column = part.column_after_syllables(&layout.syllables, layout.x);
                    room = room.max(column - least);
                    // The sign of the middle pedal starts after the last one
                    if let Some(reach) = &layout.sostenuto {
                        room = room.max(part.pedal_end + reach.left - least);
                    }
                    // Names and grids of chords may be over other notes, but not over each other
                    for label in &layout.labels {
                        if let Some(end) = part.label_ends.get(&label.line) {
                            room = room.max(end + label.left - layout.x - least);
                        }
                    }
                    // The number of a verse too, which may be under a clef
                    if let Some(front) = layout.verse_numbers {
                        room = room.max(part.lyrics_end + front - least);
                    }
                }
            }
            let is_last = index == columns.len() - 1;
            let next = if is_last { bar.end } else { columns[index + 1] };
            let fills_bar = start == bar.start && is_last && !only_rests;
            if fills_bar && start != system.start {
                cursor.usual += WHOLE_BAR_GAP * space;
            }
            let mut x = cursor.usual.max(least + room);
            let mut clef_places: Vec<ClefPlace> = Vec::new();
            for clef in new_clefs {
                let (end, room) = (staff_ends[clef.staff], room_on(clef.staff, &layouts));
                let place = ClefPlace::new(clef, &cursor, end, room);
                x = x.max(place.column());
                clef_places.push(place);
            }
            self.draw_clefs_before(canvas, system, parts, &clef_places, x, &mut staff_ends)?;
            if start == bar.start {
                bar_left = cursor.right;
                first_column = x;
            }
            places
                .edges
                .entry(start)
                .or_insert(Edge { left: x, right: x });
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
            // Only up to the ends of the heads, without their dots and flags
            let mut heads_end = 0.0_f32;
            let mut has_stem = false;
            let mut marks_end = figures_end;
            for part in parts.iter_mut() {
                part.place_figures(start, x);
            }
            // Where the notes and rests at this place end, in all voices
            let mut column_right = x;
            let mut graces: Vec<(usize, ChangeBox)> = Vec::new();
            for ((index_of_part, part), layouts) in parts.iter_mut().enumerate().zip(layouts) {
                for layout in layouts.iter().flatten() {
                    part.sing(&layout.syllables, x + layout.x);
                }
                for (voice, layout) in part.voices.iter_mut().zip(layouts) {
                    let Some(layout) = layout else {
                        continue;
                    };
                    if let Some(hairpin_end) = layout.hairpin_end {
                        part.hairpin_end = part.hairpin_end.max(x + hairpin_end);
                    } else if let Some(grace) = &layout.grace {
                        let lines = system.lines_of(layout.placed.staff);
                        let signs = grace.small_signs(lines, x + layout.x);
                        if let Some(word_end) = self.small_word_end(system.lines, &signs)? {
                            part.hairpin_end = word_end;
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
                    let right = layout.x + width + turn * space;
                    advance = advance.max(right);
                    let staff_end = &mut staff_ends[layout.placed.staff];
                    let marks_right = layout.x + layout.marks_end;
                    *staff_end = staff_end.max(x + right.max(marks_right) + MIN_GAP * space);
                    heads_end = heads_end.max(self.spaced_width(&layout)? + turn * space);
                    has_stem |= !layout.heads.is_empty()
                        && layout.placed.event.length().duration.has_stem();
                    marks_end = marks_end.max(layout.x + layout.marks_end);
                }
            }
            for (staff, grace) in graces {
                parts[staff].graces.push(grace);
            }
            for (part, laters) in parts.iter_mut().zip(&laters) {
                for later in laters {
                    marks_end = marks_end.max(later.marks_end);
                    if let Some(hairpin_end) = later.hairpin_end {
                        part.hairpin_end = part.hairpin_end.max(x + hairpin_end);
                    }
                    part.lyrics_end = part.lyrics_end.max(x + later.lyrics_right);
                    part.sing(&later.syllables, x);
                    part.sung.extend(later.sung(x));
                    // They belong to the note that goes on, which is the last one of its voice
                    if later.has_dynamic()
                        && let Some(event) = part.voices[later.voice].boxes.last_mut()
                    {
                        event.signs_later.push(later.sign(x, column_right));
                    }
                }
            }
            let playing = shortest_playing(parts, start);
            let mut usual =
                heads_end + system.stretch * system.spacing.gap(next - start, playing) * space;
            if is_last && has_stem {
                usual -= STEM_TO_BARLINE * space;
            }
            for span in &system.hairpin_spans {
                usual = usual.max(span.share(start, next, system.spacing) * space);
            }
            // A line that is too wide has less of it
            let least_gap = MIN_GAP * system.stretch.min(1.0);
            let least = (advance + least_gap * space).max(marks_end + MIN_GAP * space);
            cursor = Cursor::after_note(x + advance, x + least, x + usual, space);
            // Other notes may stand over a hairpin or a word such as cresc., but what ends it may
            // not come too early
            for part in parts.iter() {
                if next == system.end || part.ends_hairpin_at(next) {
                    let words = self.loudness_reach(system.lines, part, next)?;
                    cursor.push(part.hairpin_end + words);
                }
                if next == system.end {
                    cursor.push(part.pedal_end);
                    for voice in &part.voices {
                        if let Some(note) = voice.beam.last() {
                            cursor.push(note.stem_x + BEAM_TO_LINE_END * space);
                        }
                    }
                    for end in part.label_ends.values().chain(part.syllable_ends.values()) {
                        cursor.push(*end);
                    }
                }
            }
        }
        let x = cursor.least;
        cursor.push(self.after_graces(canvas, system, parts, &mut written, end, x)?);
        if only_rests {
            let width = empty_bar_width(bar, system.spacing.shortest);
            cursor.push(bar_left + system.stretch * width * space);
        }
        let bar_right = cursor.usual;
        if !bar_rests.is_empty() {
            cursor.push(bar_right);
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
        let breaths_end = self.breaths(canvas, system, parts, end, cursor.least)?;
        if breaths_end > cursor.least {
            cursor.push(breaths_end);
            staff_ends.fill(cursor.least);
        }
        for rest in &bar_rests {
            let shortest = if only_rests {
                system.spacing.shortest
            } else {
                bar.end - bar.start
            };
            let width = system.stretch * empty_bar_width(bar, shortest) + REST_TO_CLEF;
            let staff_end = &mut staff_ends[rest.layout.placed.staff];
            *staff_end = staff_end.max(bar_left + width * space);
        }
        let clefs = self.clef_changes(system, parts, bar.end)?;
        let barline =
            self.draw_clefs_at_barline(canvas, system, parts, &clefs, cursor.usual, &staff_ends)?;
        // Those of all staves are in one line, also when only one has a clef after it
        let mut right = if breaths_end > bar_right {
            bar_right
        } else {
            barline
        };
        for part in parts.iter() {
            right = right.min(part.clef_left_at(bar.end).unwrap_or(right));
        }
        for rest in &bar_rests {
            let staff = rest.layout.placed.staff;
            let at = Spot {
                x: first_column,
                staff: system.staves[staff],
            };
            let voice = &mut parts[rest.part].voices[rest.voice];
            self.bar_rest(canvas, system, &rest.layout, at, (bar_left, right), voice)?;
        }
        Some(barline)
    }
}

/// A rest that fills a bar, until it is drawn
struct BarRest {
    part: usize,
    voice: usize,
    layout: Layout,
}

/// Whether a barline, a new key or a new time signature is inside a bar at this tick
fn has_signs_at(system: &System, parts: &[Part], tick: u32) -> bool {
    system.repeat_signs.contains_key(&tick)
        || system.barlines.contains_key(&tick)
        || system.time_with_passing_at(tick).is_some()
        || parts.iter().any(|part| part.key_at(tick).is_some())
}

/// How far the notes on this staff, with what is in front of them, reach to the left of the column
fn room_on(staff: usize, layouts: &[Vec<Option<Layout>>]) -> f32 {
    let mut room = 0.0_f32;
    for layout in layouts.iter().flatten().flatten() {
        if layout.placed.staff == staff {
            room = room.max(layout.room);
        }
    }
    room
}
