mod accidental;
mod after_grace;
mod again;
mod arpeggio;
mod articulation;
mod bar_rest;
mod barline;
mod beam;
mod bend;
mod breath;
mod cadenza;
mod canvas;
mod chord_name;
mod drawn_sign;
mod dynamic;
mod empty_staff;
mod ending;
mod event_box;
mod grace;
mod group;
mod head;
mod heading;
mod jump;
mod later;
mod layout;
mod line;
mod lyrics;
mod mark;
mod note;
mod other_pedal;
mod ottava;
mod outer_mark;
mod page;
mod parentheses;
mod part;
mod pedal;
mod place;
mod placed;
mod pluck;
mod repeat;
mod sign_look;
mod signature;
mod size;
mod slide;
mod slur;
mod system;
mod tempo;
mod text;
mod trill_head;
mod trill_line;
mod tuplet;
mod voice;
mod words_line;

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{
    Bar, Barline, Duration, Event, Score, StaffSign, TimeChange, drawn_events, split_by_bar,
};
use diana_rastral_spi::Rastral;

use crate::{Engraver, smufl};
use accidental::AccidentalMemory;
use bar_rest::join_rests;
use barline::{final_barline, own_barlines};
use cadenza::bar_parts;
use canvas::Canvas;
use chord_name::{ChordRow, with_chord_names};
use dynamic::SystemEnd;
use empty_staff::{EmptyStaffMap, StaffRole};
use ending::{Edge, endings};
use event_box::{ChangeBox, EventBox};
use grace::GraceGroup;
use group::GroupMap;
use heading::{NameColumn, count_bars, foot_words};
use later::LaterLayout;
use layout::Layout;
use line::{LineGroup, PlaceOnLines};
use lyrics::SungBox;
use note::Spot;
use other_pedal::PedalEndPair;
use outer_mark::MarkChoice;
pub use page::Paper;
use page::{Page, SystemStart, earlier_page_end};
use part::{
    Part, Voice, accidental_styles, are_keys_drawable, are_on_staves, line_breaks,
    most_other_voices, no_breaks, note_barlines, numeric_times, page_breaks, room_of_staves,
};
use place::{LastStaff, outline};
use placed::{Placed, ReadingGroup};
use repeat::{RepeatSign, repeat_signs};
use sign_look::{Look, LookMap};
use slur::{OpenSlur, SlurGroup};
use system::{System, columns};
use voice::make_room_for_visitors;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
/// At most; the music may ask for a new system earlier
const BARS_PER_SYSTEM: usize = 4;

/// Room after a column whose next column is a quarter later, in staff spaces;
/// twice as long until the next column adds half of this, and half as long takes half away
const QUARTER_GAP: f32 = 1.5;
/// The least room after a column, so sixteenths and shorter ones (where the halving
/// reaches nothing) stay apart
const MIN_GAP: f32 = 0.6;

/// A drawn score, or one page of it, and the size it should be shown at on the screen
pub struct Staff {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
    /// Where its music starts, in ticks after the first note: more than 0 only on later pages
    pub start: u32,
}

/// Room after a column, in staff spaces, for `ticks` until the next one
fn gap(ticks: u32) -> f32 {
    let quarters = ticks.max(1) as f32 / Duration::Quarter.ticks() as f32;
    (QUARTER_GAP * (1.0 + 0.5 * quarters.log2())).max(MIN_GAP)
}

/// Where some things of the system that is being drawn are, for what goes over them
struct PlaceMap {
    /// How high the clef and the key at the start of the top staff reach
    start_reach: f32,
    times: Vec<f32>,
    /// By its tick, every barline, and every column that has none in front of it
    edges: BTreeMap<u32, Edge>,
    /// Every column that has a barline or a repeat sign right in front of it
    after_barlines: Vec<AfterBarline>,
}

/// A column with a barline or a repeat sign right in front of it
struct AfterBarline {
    x: f32,
    barline: f32,
}

impl Engraver {
    /// The staves of a score, played together, each with its own clef and key; a clef may have a
    /// small 8 or 15 under or over it:
    /// notes and chords that start at the same time stand in one column,
    /// with dots, ties and rests as written, four bars to a system, or fewer where the music asks
    /// for a new one, and the pickup in front;
    /// a note or rest that crosses a barline, or the middle of an even bar it does not start,
    /// is cut there; a rest for a whole bar is in the middle of it, and one that is a skip is not
    /// drawn
    ///
    /// Each of its rules has a test of its own in test_platinum
    ///
    /// None when the staves do not share their time signatures and pickup, when a key needs
    /// triple sharps or flats, when there is no music, when a note is on a staff that is not in the
    /// score, or when the font has no such glyph
    pub fn score(&self, rastral: &Rastral, score: &Score) -> Option<Staff> {
        self.sheets(rastral, score, None)?.pop()
    }

    /// The same on pages of this size, one drawing for each: a system has as many bars as fit on
    /// it, spread out from one margin to the other, but the last system keeps its own width; a page
    /// has as many systems as fit on it, or fewer where the music asks for a new page, and at least
    /// one
    ///
    /// The title and the like are on the first page, and all others have their number at the top
    ///
    /// None also when the margins leave no room on the page
    pub fn pages(&self, rastral: &Rastral, score: &Score, paper: Paper) -> Option<Vec<Staff>> {
        self.sheets(rastral, score, Some(paper))
    }

    /// One drawing for each page, or a single one without `paper`
    fn sheets(&self, rastral: &Rastral, score: &Score, paper: Option<Paper>) -> Option<Vec<Staff>> {
        let meter = score.meter()?;
        if rastral.line_count < 2 {
            return None;
        }
        for staff in &score.staves {
            if !are_keys_drawable(staff) || !are_on_staves(staff, score.staves.len()) {
                return None;
            }
        }
        let groups = GroupMap::of(score)?;
        let empty_staves = EmptyStaffMap::of(score);
        let all_roles = empty_staves.all_roles();
        if !all_roles.contains(&StaffRole::Staff) {
            return None;
        }
        let space = self.staff_space();
        let mm_per_unit = rastral.staff_height_mm / ((rastral.line_count - 1) as f32 * space);
        let lines = LineGroup {
            space,
            thickness: rastral.line_thickness_mm / mm_per_unit,
            count: rastral.line_count,
        };
        let page = match paper {
            Some(paper) => Some(Page::new(paper, mm_per_unit)?),
            None => None,
        };

        let barlines = own_barlines(score, &meter);
        let barline_ticks = Vec::from_iter(barlines.keys().copied());
        let mut music: Vec<Vec<Event>> = Vec::new();
        let mut readings: Vec<ReadingGroup> = Vec::new();
        let mut staff_lines: Vec<LineGroup> = Vec::new();
        let mut chord_rows: Vec<Vec<ChordRow>> = Vec::new();
        for (index, staff) in score.staves.iter().enumerate() {
            // A note that runs over a barline, or over the middle of a bar, becomes tied notes
            let mut split = drawn_events(&split_by_bar(&staff.events, &meter));
            let mut rows: Vec<ChordRow> = Vec::new();
            for (place, line) in score.chord_lines.iter().enumerate() {
                if line.staff == index {
                    split = with_chord_names(&split, &line.events, place);
                    let is_under = line.is_under;
                    rows.push(ChordRow { place, is_under });
                }
            }
            chord_rows.push(rows);
            let place = PlaceOnLines::on(staff.kind, lines);
            readings.push(ReadingGroup::new(&split, staff.clef, place, &meter));
            staff_lines.push(lines.of_kind(staff.kind));
            music.push(split);
        }
        let mut parts: Vec<Part> = Vec::new();
        let mut total = meter.start();
        for (index, staff) in score.staves.iter().enumerate() {
            let middle = staff_lines[index].middle_position();
            let mut placed = Placed::new(
                &music[index],
                index,
                &readings,
                &meter,
                &barline_ticks,
                middle,
            );
            let mut others: Vec<Voice> = Vec::new();
            for voice in 1..=most_other_voices(&music[index]) {
                let mut other =
                    placed.other(voice, index, &readings, &meter, &barline_ticks, middle);
                placed.take_pedals(&mut other);
                others.push(Voice::new(other));
            }
            total = total.max(placed.end);
            let mut voices = vec![Voice::new(placed)];
            voices.append(&mut others);
            parts.push(Part {
                readings: readings[index].clone(),
                clef: staff.clef,
                key: staff.key,
                voices,
                changes: Vec::new(),
                graces: Vec::new(),
                written: None,
                word_end: 0.0,
                pedal_end: 0.0,
                lyrics_end: 0.0,
                chord_lines: chord_rows[index].clone(),
                verses_over: staff.verses_over,
                sung: Vec::new(),
                is_sostenuto_down: false,
                over: 0.0,
                under: 0.0,
                outline: Vec::new(),
            });
        }
        if total == meter.start() {
            return None;
        }
        let line_breaks = line_breaks(&parts);
        let page_breaks = page_breaks(&parts);
        let (no_breaks, no_page_breaks) = no_breaks(&parts);
        let whole_bars = meter.bars(total);
        let bars = bar_parts(&meter, &parts, &barlines, &line_breaks, total);
        let bars = join_rests(&mut parts, bars);
        let mut bars_go_on: BTreeSet<u32> = BTreeSet::new();
        for bar in &bars {
            if meter.bar_at(bar.start).start != bar.start {
                bars_go_on.insert(bar.start);
            }
        }
        let mut new_times = vec![TimeChange {
            position: meter.start(),
            time: meter.time,
            is_written: true,
        }];
        for change in &meter.changes {
            if change.is_written {
                new_times.push(*change);
            }
        }
        let mut repeat_signs = repeat_signs(&parts, meter.start());
        // Those that the music asks for itself, also at its very start, join those of its repeats
        for (&tick, barline) in &barlines {
            if let Some((ends, starts)) = barline.repeats() {
                let sign = repeat_signs.entry(tick).or_insert(RepeatSign {
                    ends: false,
                    starts: false,
                });
                sign.ends |= ends;
                sign.starts |= starts;
            }
        }
        let endings = endings(&parts);
        let numeric_times = numeric_times(&parts);
        let accidental_styles = accidental_styles(&parts, &groups);
        let looks = LookMap::of(&parts);

        let names = NameColumn::of(score, meter.start());
        let mut sheets: Vec<Staff> = Vec::new();
        let mut canvas = Canvas::new();
        let mut last_staff: Option<LastStaff> = None;
        let mut page_start = 0;
        let mut first_bar = 0;
        let mut last_count = BARS_PER_SYSTEM;
        let mut index = 0;
        // The systems of this page after its first one, each as it was before it was drawn: the
        // page can end before one of them where the music asks it to go on later
        let mut backs: Vec<SystemStart> = Vec::new();
        // Where a page must start for that
        let mut page_starts: BTreeSet<u32> = BTreeSet::new();
        while first_bar < bars.len() {
            let mut before: Option<SystemStart> = None;
            if page.is_some() && last_staff.is_some() {
                before = Some(SystemStart {
                    start: 0,
                    first_bar,
                    index,
                    last_count,
                    canvas: canvas.clone(),
                    last_staff,
                    parts: parts.clone(),
                });
            }
            let mut end_bar = first_bar + BARS_PER_SYSTEM;
            if index == 0 && meter.start() > 0 {
                end_bar += 1;
            }
            if page.is_some() {
                end_bar = bars.len();
            }
            end_bar = end_bar.min(bars.len());
            while end_bar < bars.len() && no_breaks.contains(&bars[end_bar - 1].end) {
                end_bar += 1;
            }
            for (index, bar) in bars[first_bar..end_bar].iter().enumerate() {
                if line_breaks.contains(&bar.end) {
                    end_bar = first_bar + index + 1;
                    break;
                }
            }
            let bars_before = whole_bars.partition_point(|bar| bar.end <= bars[first_bar].start);
            let mut system = System {
                index,
                bar_number: 1 + count_bars(&whole_bars[..bars_before], &meter),
                lines,
                staff_lines: staff_lines.clone(),
                roles: all_roles.clone(),
                staves: vec![0.0; parts.len()],
                groups: groups.clone(),
                all_lines: staff_lines.clone(),
                all_groups: groups.clone(),
                empty_staves: empty_staves.clone(),
                bars: bars[first_bar..end_bar].to_vec(),
                start: meter.start().max(bars[first_bar].start),
                end: bars[end_bar - 1].end,
                music_end: total,
                new_times: new_times.clone(),
                bars_go_on: bars_go_on.clone(),
                repeat_signs: repeat_signs.clone(),
                barlines: barlines.clone(),
                numeric_times: numeric_times.clone(),
                accidental_styles: accidental_styles.clone(),
                looks: looks.clone(),
                endings: endings.clone(),
                is_last: end_bar == bars.len(),
                is_trial: true,
                stretch: 1.0,
            };
            system.set_roles(all_roles.clone());
            let mut indent = 0.0;
            if let Some(page) = &page {
                // The staves of all systems start at the same place, also where some are left out
                indent = self.indent(&system, &names)?;
                system = self.fit(&system, &parts, page.width - indent, last_count, &no_breaks)?;
            } else {
                system.leave_out(&parts);
            }
            // Drawn once just to see how much room each staff needs, and then where it goes
            let mut trial = parts.clone();
            self.system(&mut Canvas::new(), &system, &mut trial)?;
            let mut last = system.place_staves(&trial, last_staff.as_ref());
            if let Some(page) = &page
                && last_staff.is_some()
            {
                let height = canvas.top() - (last.y - last.under);
                let foot = foot_words(&score.heading, sheets.is_empty(), system.is_last);
                let foot_height = self.foot_height(&foot, space)?;
                let start = system.bars[0].start;
                let is_full = height + foot_height > page.height;
                let is_asked = page_breaks.contains(&start) || page_starts.contains(&start);
                if is_full
                    && !is_asked
                    && no_page_breaks.contains(&start)
                    && let Some(back) = earlier_page_end(&mut backs, &no_page_breaks)
                {
                    page_starts.insert(back.start);
                    first_bar = back.first_bar;
                    index = back.index;
                    last_count = back.last_count;
                    canvas = back.canvas;
                    last_staff = back.last_staff;
                    parts = back.parts;
                    continue;
                }
                if !is_full
                    && !is_asked
                    && let Some(before) = before
                {
                    backs.push(SystemStart { start, ..before });
                }
                if is_full || is_asked {
                    backs.clear();
                    let foot = foot_words(&score.heading, sheets.is_empty(), false);
                    self.page_foot(&mut canvas, page, &foot, space)?;
                    sheets.push(page.sheet(&canvas, page_start, self.px_per_mm));
                    page_start = system.start - meter.start();
                    canvas = Canvas::new();
                    last_staff = None;
                    last = system.place_staves(&trial, None);
                }
            }
            system.is_trial = false;
            let mut drawn = Canvas::new();
            self.system(&mut drawn, &system, &mut parts)?;
            self.bar_number(&mut drawn, &system)?;
            let left = self.group_signs(&mut drawn, &system)?;
            self.names(&mut drawn, &system, &names, left)?;
            canvas.add(drawn, indent);
            if let Some(page) = &page
                && last_staff.is_none()
            {
                if sheets.is_empty() {
                    self.heading(&mut canvas, &score.heading, space, page.width)?;
                } else {
                    let number = sheets.len() + 1;
                    self.page_number(&mut canvas, number, &score.heading, space, page.width)?;
                }
            }
            last_staff = Some(last);
            last_count = system.bars.len();
            first_bar += last_count;
            index += 1;
        }

        let foot = foot_words(&score.heading, sheets.is_empty(), true);
        if let Some(page) = &page {
            self.page_foot(&mut canvas, page, &foot, space)?;
            sheets.push(page.sheet(&canvas, page_start, self.px_per_mm));
        } else {
            let right = canvas.right();
            let bottom = canvas.bottom();
            self.heading(&mut canvas, &score.heading, space, right)?;
            self.foot(&mut canvas, &foot, bottom, space, right)?;
            sheets.push(Staff {
                svg: canvas.svg(),
                width_px: canvas.width() * mm_per_unit * self.px_per_mm,
                height_px: canvas.height() * mm_per_unit * self.px_per_mm,
                start: 0,
            });
        }
        Some(sheets)
    }

    /// Draws one line of music; returns where its staves end, and None when the font is missing a
    /// glyph
    fn system(&self, canvas: &mut Canvas, system: &System, parts: &mut [Part]) -> Option<f32> {
        let lines = system.lines;
        let space = lines.space;
        // A change at the start was announced in the system before, so here is only what is new
        for part in parts.iter_mut() {
            part.clef = part.clef_at(system.start);
            part.key = part.key_at(system.start).unwrap_or(part.key);
            part.word_end = 0.0;
            part.pedal_end = 0.0;
            part.lyrics_end = 0.0;
        }
        // How far the clef of each staff reaches over and under it; taken now, as the clefs may
        // change in this system before the over and under of the parts are set
        let mut clef_reaches: Vec<(f32, f32)> = Vec::new();
        for (staff, part) in parts.iter().enumerate() {
            let is_omitted = system.look(staff, StaffSign::Clef, system.start) == Look::Omitted;
            clef_reaches.push(if part.is_rhythmic() || is_omitted {
                (system.staves[staff], system.top_line(staff))
            } else {
                self.clef_reach(system, part.reading(), false, staff)?
            });
        }
        let top_staff = system.top();
        let mut x = self.clefs(canvas, system, parts, 0.5 * space)?;
        let clefs_end = x;
        x = self.key_signatures(canvas, system, parts, x)?;
        let mut places = PlaceMap {
            start_reach: self.start_reach(system, &parts[top_staff])?,
            times: Vec::new(),
            edges: BTreeMap::new(),
            after_barlines: Vec::new(),
        };
        if let Some(time) = system.time_at(system.start) {
            let left = x;
            x = self.time_signature(canvas, system, time, system.start, left)?;
            if x > left {
                places.times.push(left);
            }
        }
        if let Some(sign) = system.repeat_signs.get(&system.start)
            && sign.starts
        {
            // Where it ends something too, that was at the end of the system before
            let start = RepeatSign {
                ends: false,
                starts: true,
            };
            let looks = system.looks(StaffSign::BarLine, system.start);
            if system.has_barlines(&looks) {
                x = self.repeat_sign(canvas, system, start, &looks, x)? + 0.5 * space;
            }
        }
        x += 0.5 * space;

        let mut end = x;
        let mut last_barline = x;
        for (index, &bar) in system.bars.iter().enumerate() {
            x = self.bar(canvas, system, parts, bar, x, &mut places)?;
            end = self.barline(canvas, system, bar, index == system.bars.len() - 1, x)?;
            self.two_bar_signs(canvas, system, parts, bar, (x + end) / 2.0)?;
            let edge = Edge {
                left: x,
                right: end,
            };
            places.edges.insert(bar.end, edge);
            last_barline = edge.left;
            // The music may end before its last bar does
            places.edges.entry(system.music_end).or_insert(edge);
            x = end + space;
        }
        let mut changes_end = self.key_changes(canvas, system, parts, system.end, x)?;
        if let Some(time) = system.time_at(system.end) {
            changes_end = self.time_signature(canvas, system, time, system.end, changes_end)?;
        }
        let lines_end = if changes_end > x { changes_end } else { end };

        // The tuplets' numbers go around the articulations, the slurs around both, and the fingers,
        // fermatas and other signs, and the dynamics, around all of these; words are around all of
        // them
        note_barlines(parts, &places.after_barlines);
        self.marks_at_notes(canvas, system, parts, end)?;
        // What is at the rests of a staff that is left out, but for its lyrics, is only drawn to
        // know what goes on after them
        let mut unseen = Canvas::new();
        let mut room = room_of_staves(parts);
        for (index, part) in parts.iter_mut().enumerate() {
            // Those of the last voice first, so that those of the first one stay away from them
            for voice in part.voices.iter_mut().rev() {
                let canvas = if voice.is_left_out(system, index) {
                    &mut unseen
                } else {
                    &mut *canvas
                };
                let boxes = &voice.boxes;
                voice.trill_line = self.trill_lines(
                    canvas,
                    system,
                    boxes,
                    &mut room,
                    voice.trill_line,
                    last_barline,
                )?;
                self.voice_marks(canvas, system, voice, &room, MarkChoice::Beyond)?;
                voice.add_to(&mut room);
            }
        }
        for (index, part) in parts.iter_mut().enumerate() {
            for voice in &mut part.voices {
                let canvas = if voice.is_left_out(system, index) {
                    &mut unseen
                } else {
                    &mut *canvas
                };
                let system_end = SystemEnd {
                    x: end,
                    barline: last_barline,
                    ends_hairpin: voice.ends_hairpin_from(system.end),
                };
                let boxes = &mut voice.boxes;
                voice.hairpin =
                    self.dynamics(canvas, system, &mut room, boxes, voice.hairpin, system_end)?;
                voice.add_to(&mut room);
            }
        }
        for (index, part) in parts.iter_mut().enumerate() {
            for voice in &mut part.voices {
                let canvas = if voice.is_left_out(system, index) {
                    &mut unseen
                } else {
                    &mut *canvas
                };
                let open = voice.words_line.take();
                voice.words_line =
                    self.words_lines(canvas, system, &voice.boxes, &mut room, open, end)?;
            }
        }
        for (staff, room) in room.iter_mut().enumerate() {
            let is_left_out = system.is_left_out(staff);
            let canvas = if is_left_out {
                &mut unseen
            } else {
                &mut *canvas
            };
            self.words_and_pedals(canvas, system, parts, staff, room, end)?;
            if is_left_out {
                room.clear();
            }
        }
        self.jump_words(canvas, system, parts, &places, &mut room[system.bottom()])?;
        for (staff, room) in room.iter_mut().enumerate() {
            let y = system.staves[staff];
            let lines = system.lines_of(staff);
            self.lyrics(canvas, lines, y, &parts[staff], room, end)?;
            self.chord_names(canvas, lines, y, &parts[staff], room, end)?;
        }
        for (staff, (part, room)) in parts.iter_mut().zip(room).enumerate() {
            let y = system.staves[staff];
            let (low, high) = clef_reaches[staff];
            let lines = system.lines_of(staff);
            let top = system.top_line(staff);
            part.over = high - top;
            part.under = y - low;
            if lines.is_row() {
                (part.over, part.under) = (f32::NEG_INFINITY, f32::NEG_INFINITY);
            }
            // The other signs at the start are as high as on five lines, also where there are fewer
            let beyond = lines.signs_beyond();
            if beyond > 0.0 {
                part.over = part.over.max(beyond);
                part.under = part.under.max(beyond);
            }
            for each in &room {
                // A skip in a row takes no room
                if lines.is_row() && each.high <= each.low {
                    continue;
                }
                part.over = part.over.max(each.high - top);
                part.under = part.under.max(y - each.low);
            }
            part.changes = room;
        }
        // Over all of that, then what players jump by with the tempo marks in between, and the
        // rehearsal marks at the very top
        self.ending_brackets(canvas, system, &mut parts[top_staff], &places.edges, end)?;
        let top = system.staves[top_staff];
        let mut reach = self.barline_words(canvas, system, parts, &places)?;
        let top_lines = system.lines_of(top_staff);
        reach = reach.max(self.tempos(canvas, top_lines, top, parts, top_staff, &places.times)?);
        reach = reach.max(self.jump_signs(canvas, system, parts, &places)?);
        reach = reach.max(self.marks(canvas, system, parts, &places)?);
        let top_part = &mut parts[top_staff];
        top_part.over = top_part.over.max(reach - system.top_line(top_staff));
        for (staff, part) in parts.iter_mut().enumerate() {
            let y = system.staves[staff];
            part.outline = outline(&part.changes, y);
            let lines = system.lines_of(staff);
            if !lines.is_row() {
                let (low, high) = clef_reaches[staff];
                part.outline.push(ChangeBox {
                    left: 0.0,
                    right: lines_end,
                    low: 0.0,
                    high: lines.height(),
                });
                part.outline.push(ChangeBox {
                    left: 0.0,
                    right: clefs_end,
                    low: low - y,
                    high: high - y,
                });
            }
            for voice in &mut part.voices {
                voice.boxes.clear();
            }
            part.changes.clear();
            part.sung.clear();
        }

        let bottom_staff = system.bottom();
        if bottom_staff > top_staff {
            let heights = (system.staves[bottom_staff], system.top_line(top_staff));
            lines.barline(canvas, 0.0, heights, THIN_BARLINE);
        }
        for (index, &staff) in system.staves.iter().enumerate() {
            for line in 0..system.lines_of(index).count {
                canvas.line(0.0, lines_end, staff + line as f32 * space, lines.thickness);
            }
        }
        Some(lines_end)
    }

    /// Draws what is next to the notes of all staves: the articulations at the stems, the numbers
    /// of tuplets, and the slurs; `end` is where the system ends
    fn marks_at_notes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        end: f32,
    ) -> Option<()> {
        let mut graces: Vec<Vec<ChangeBox>> = Vec::new();
        for part in parts.iter() {
            graces.push(part.graces.clone());
        }
        let mut around = graces.clone();
        let mut unseen = Canvas::new();
        for (index, part) in parts.iter_mut().enumerate() {
            for voice in &mut part.voices {
                self.voice_marks(canvas, system, voice, &graces, MarkChoice::AtStem)?;
            }
            // The first voice is last, as only its slurs can go on around all of them
            for voice in part.voices.iter_mut().rev() {
                // A row has no tuplets, and a staff that is left out no slurs either
                let is_row = voice.is_on_rows(system, index);
                let canvas = if is_row { &mut unseen } else { &mut *canvas };
                let boxes = &mut voice.boxes;
                self.tuplets(canvas, system, boxes)?;
                let mut open: Vec<OpenSlur> = Vec::new();
                for is_phrase in [false, true] {
                    let slurs = SlurGroup {
                        is_phrase,
                        open: &voice.slurs,
                        end_x: end,
                    };
                    open.extend(slur::slurs(canvas, system, boxes, &graces, &around, slurs));
                }
                voice.slurs = open;
                voice.add_to(&mut around);
            }
        }
        Some(())
    }

    /// Draws these marks of one voice, on whichever staves it is; `around` is what is on each staff
    fn voice_marks(
        &self,
        canvas: &mut Canvas,
        system: &System,
        voice: &mut Voice,
        around: &[Vec<ChangeBox>],
        which: MarkChoice,
    ) -> Option<()> {
        voice.boxes.sort_by_key(|each| each.staff);
        for boxes in voice
            .boxes
            .chunk_by_mut(|one, other| one.staff == other.staff)
        {
            let staff = boxes[0].staff;
            if system.is_left_out(staff) {
                continue;
            }
            let y = system.staves[staff];
            self.outer_marks(
                canvas,
                system.lines_of(staff),
                y,
                boxes,
                &around[staff],
                which,
            )?;
        }
        voice
            .boxes
            .sort_by(|one, other| one.column.total_cmp(&other.column));
        Some(())
    }

    /// Draws the octave signs, the words and the pedals of one staff, and adds them to its `room`;
    /// `end` is where the system ends
    fn words_and_pedals(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
        staff: usize,
        room: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let lines = system.lines_of(staff);
        let y = system.staves[staff];
        let mut voices: Vec<Vec<EventBox>> = Vec::new();
        for part in parts.iter() {
            for voice in &part.voices {
                let mut boxes = voice.boxes.clone();
                boxes.retain(|each| each.staff == staff);
                voices.push(boxes);
            }
        }
        let mut all = voices.concat();
        all.sort_by(|one, other| one.column.total_cmp(&other.column));
        let part = &mut parts[staff];
        let next = part.voices[0].placed.events.range(system.end..).next();
        let goes_on = next.is_some_and(|(&start, _)| part.readings.octaves_go_on(start));
        let open_end = goes_on.then_some(end);
        self.ottavas(canvas, lines, y, &all, room, open_end)?;
        for boxes in &voices {
            // Those of each voice are beyond those of the one before it
            self.texts(canvas, lines, y, boxes, room)?;
        }
        self.pedals(canvas, lines, y, &all, room)?;
        self.soft_pedal(canvas, lines, y, &all, room, end)?;
        let ends = PedalEndPair {
            is_down: part.is_sostenuto_down,
            end,
            ends_music: system.is_last,
            next: part.sostenuto_from(system.end),
        };
        part.is_sostenuto_down = self.sostenuto_pedal(canvas, lines, y, &all, room, ends)?;
        Some(())
    }

    /// Draws what ends this bar at `x`, on every staff: a barline, a repeat sign, what the
    /// music asks for, or the two lines at its end; returns where it ends
    fn barline(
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
            let sign = RepeatSign {
                ends: sign.ends,
                starts: sign.starts && !ends_system,
            };
            if sign.ends || sign.starts {
                return self.repeat_sign(canvas, system, sign, &looks, x);
            }
        }
        if let Some(&barline) = system.barlines.get(&tick) {
            return self.own_barline(canvas, system, barline, &looks, x);
        }
        if ends_music {
            return Some(final_barline(canvas, system, &looks, x));
        }
        if system.bars_go_on.contains(&tick) {
            return Some(x);
        }
        Some(system.barline(canvas, &looks, x, THIN_BARLINE))
    }

    /// Draws the notes and rests of one bar from `x`, and the clefs that change after them;
    /// returns where its barline goes, and adds to `places` what is in it
    fn bar(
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
        for (index, &start) in columns.iter().enumerate() {
            let mut barline: Option<f32> = None;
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
                        x = self.repeat_sign(canvas, system, sign, &looks, x)? + space;
                    } else if let Some(&own) = system.barlines.get(&start)
                        && own != Barline::Hidden
                    {
                        barline = Some(left);
                        x = self.own_barline(canvas, system, own, &looks, x)? + space;
                    }
                }
                x = self.key_changes(canvas, system, parts, start, x)?;
                if let Some(time) = system.time_at(start) {
                    let left = x;
                    x = self.time_signature(canvas, system, time, start, left)?;
                    if x > left {
                        places.times.push(left);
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
            for (part, layouts) in parts.iter().zip(&layouts) {
                for layout in layouts.iter().flatten() {
                    room = room.max(layout.room);
                    // The sign of the middle pedal starts after the last one
                    if let Some(reach) = &layout.sostenuto {
                        room = room.max(part.pedal_end + reach.left - x);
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

            let mut advance = 0.0_f32;
            let mut marks_end = 0.0_f32;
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
                    if layout.placed.event.fills_bar() {
                        let head = self.width(smufl::NOTEHEAD_BLACK)?;
                        part.sung.extend(SungBox::of(&layout.placed.event, x, head));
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
                    advance = advance.max(layout.x + width);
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
            let least = marks_end + MIN_GAP * space;
            x += (advance + system.stretch * gap(next - start) * space).max(least);
            // Other notes may stand over a word such as cresc., but not what ends it
            for part in parts.iter() {
                if next == system.end || part.ends_hairpin_at(next) {
                    x = x.max(part.word_end + MIN_GAP * space);
                }
                if next == system.end {
                    x = x.max(part.pedal_end);
                }
            }
        }
        let end = bar.end.min(system.music_end);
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
