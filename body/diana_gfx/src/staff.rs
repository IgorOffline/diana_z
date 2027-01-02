mod accidental;
mod after_grace;
mod again;
mod around_notes;
mod arpeggio;
mod articulation;
mod bar;
mod bar_number;
mod bar_rest;
mod barline;
mod beam;
mod bend;
mod beside;
mod breath;
mod cadenza;
mod canvas;
mod chord_name;
mod clef_change;
mod drawn_sign;
mod dynamic;
mod empty_staff;
mod ending;
mod even_line;
mod event_box;
mod figure;
mod fret;
mod fret_diagram;
mod grace;
mod group;
mod hairpin_length;
mod hairpin_room;
mod hairpin_style;
mod head;
mod heading;
mod ink;
mod jump;
mod later;
mod layout;
mod line;
mod loudness_sign;
mod lyrics;
mod mark;
mod merge;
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
mod rest;
mod sign_look;
mod signature;
mod size;
mod slide;
mod slur;
mod spacing;
mod staff_lines;
mod stem_side;
mod system;
mod tempo;
mod text;
mod tie;
mod trill_head;
mod trill_line;
mod tuplet;
mod voice;
mod words_line;

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{Event, Score, StaffKind, TimeChange, drawn_events};
use diana_rastral_spi::Rastral;

use crate::Engraver;
use bar_number::{count_bars, numbers_after};
use bar_rest::{join_rests, usual_shortest};
use barline::own_barlines;
use cadenza::bar_parts;
use canvas::Canvas;
use chord_name::{ChordRow, with_chord_labels};
use empty_staff::{EmptyStaffMap, StaffRole};
use ending::{Edge, endings};
use even_line::{LineMap, LineWidths};
use figure::figure_rows;
use group::GroupMap;
use hairpin_length::HairpinSpan;
use heading::{NameColumn, foot_words};
use line::{LineGroup, PlaceOnLines};
use lyrics::lyrics_places;
use merge::MergeMap;
pub use page::Paper;
use page::{Page, SystemStart, earlier_page_end};
use part::{
    Part, Voice, accidental_styles, are_keys_drawable, are_on_staves, ends_under_music,
    line_breaks, most_other_voices, no_breaks, numeric_times, page_breaks, time_styles,
};
use place::LastStaff;
use placed::{Placed, ReadingGroup};
use repeat::{RepeatSign, repeat_signs};
use sign_look::LookMap;
use size::scale;
use spacing::Spacing;
use staff_lines::LineTurn;
use system::System;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
/// At most; the music may ask for a new system earlier
const BARS_PER_SYSTEM: usize = 4;

/// The least room between a note and what comes after it, in staff spaces
const MIN_GAP: f32 = 0.6;

/// A drawn score, or one page of it, and the size it should be shown at on the screen
pub struct Staff {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
    /// Where its music starts, in ticks after the first note: more than 0 only on later pages
    pub start: u32,
}

/// Where some things of the system that is being drawn are, for what goes over them
struct PlaceMap {
    /// How high the clef and the key at the start of the top staff reach
    start_reach: f32,
    key_reach: f32,
    /// Where the key at the start ends or, without one, the clef; 0 without both
    start: f32,
    start_barline: Option<Edge>,
    /// By its tick, where each time signature starts
    times: BTreeMap<u32, f32>,
    /// By its tick, every barline, and every column that has none in front of it
    edges: BTreeMap<u32, Edge>,
    after_barlines: Vec<AfterBarline>,
    /// Where the lines of staves stop and start again, from left to right
    line_turns: Vec<LineTurn>,
}

/// A column with a barline or a repeat sign right in front of it
struct AfterBarline {
    x: f32,
    barline: f32,
}

impl Engraver {
    /// The staves of a score, played together, each with its own clef and key; a clef may have a
    /// small 8 or 15 under or over it. Notes and chords that start at the same time stand in one
    /// column, with dots, ties and rests as written, four bars to a system, or fewer where the
    /// music asks for a new one, and the pickup in front. A note or rest that goes on over a
    /// barline is drawn once, before it; a rest for a whole bar is in the middle of it, and one
    /// that is a skip is not drawn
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
            spread: 1.0,
            scale: 1.0,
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
            let mut split = drawn_events(&staff.events);
            if let Some(strings) = staff.kind.string_count() {
                let is_full = matches!(staff.kind, StaffKind::FullTab(_));
                split = Event::for_tab(&split, strings, is_full);
            }
            let mut rows: Vec<ChordRow> = Vec::new();
            for (place, line) in score.chord_lines.iter().enumerate() {
                if line.staff == index {
                    split = with_chord_labels(&split, &line.events, place);
                    let is_under = line.is_under;
                    rows.push(ChordRow { place, is_under });
                }
            }
            chord_rows.push(rows);
            let place = PlaceOnLines::on(staff.kind, lines);
            readings.push(ReadingGroup::new(
                &split, staff.clef, staff.key, place, &meter,
            ));
            staff_lines.push(lines.of_kind(staff.kind).scaled(scale(staff.size)));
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
            for row in &chord_rows[index] {
                let chords = &score.chord_lines[row.place].events;
                placed.add_late_labels(chords, row.place, index, &readings[index], meter.start());
            }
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
                clef_change: None,
                hairpin_end: 0.0,
                pedal_end: 0.0,
                lyrics_end: 0.0,
                label_ends: BTreeMap::new(),
                syllable_ends: BTreeMap::new(),
                chord_lines: chord_rows[index].clone(),
                figure_rows: figure_rows(score, index, meter.start()),
                figure_columns: Vec::new(),
                verses_over: staff.verses_over,
                lyrics_places: lyrics_places(score, index),
                sung: Vec::new(),
                pedals_down: Vec::new(),
                over: 0.0,
                under: 0.0,
                staff_over: 0.0,
                staff_under: 0.0,
                outline: Vec::new(),
            });
        }
        if total == meter.start() {
            return None;
        }
        let line_breaks = line_breaks(&parts);
        let page_breaks = page_breaks(&parts);
        let (mut no_breaks, no_page_breaks) = no_breaks(&parts);
        let whole_bars = meter.bars(total);
        // Also a repeat sign inside a bar is a barline where a line can break
        let mut ends: BTreeSet<u32> = barlines.keys().copied().collect();
        ends.extend(repeat_signs(&parts, meter.start()).keys());
        let bars = bar_parts(&meter, &parts, &barlines, &ends, &line_breaks, total);
        let bars = join_rests(&mut parts, bars);
        no_breaks.extend(ends_under_music(&parts, &bars));
        let mut bars_go_on: BTreeSet<u32> = BTreeSet::new();
        let spacing = Spacing::new(usual_shortest(&parts, &bars), score.spacing);
        let hairpin_spans = HairpinSpan::all_of(&parts, spacing);
        for bar in &bars {
            if meter.bar_at(bar.start).start != bar.start {
                bars_go_on.insert(bar.start);
            }
        }
        let bar_numbers = numbers_after(&whole_bars, &meter);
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
        let time_styles = time_styles(&parts);
        let accidental_styles = accidental_styles(&parts, &groups);
        let looks = LookMap::of(&parts, score, meter.start());
        let merges = MergeMap::of(&parts);

        let names = NameColumn::of(score, meter.start());
        let mut sheets: Vec<Staff> = Vec::new();
        let mut canvas = Canvas::with_space(space);
        let mut last_staff: Option<LastStaff> = None;
        let mut page_start = 0;
        let mut first_bar = 0;
        let mut index = 0;
        // The systems of this page after its first one, each as it was before it was drawn: the
        // page can end before one of them where the music asks it to go on later
        let mut backs: Vec<SystemStart> = Vec::new();
        let mut page_starts: BTreeSet<u32> = BTreeSet::new();
        let mut even_lines = LineMap::new();
        while first_bar < bars.len() {
            let mut before: Option<SystemStart> = None;
            if page.is_some() && last_staff.is_some() {
                before = Some(SystemStart {
                    start: 0,
                    first_bar,
                    index,
                    canvas: canvas.clone(),
                    last_staff,
                    parts: parts.clone(),
                });
            }
            let mut end_bar = first_bar + BARS_PER_SYSTEM;
            if index == 0 && meter.pickup.is_some() {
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
                bar_numbers: bar_numbers.clone(),
                lines,
                staff_lines: staff_lines.clone(),
                roles: all_roles.clone(),
                staves: vec![0.0; parts.len()],
                lower_staves: vec![None; parts.len()],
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
                time_styles: time_styles.clone(),
                accidental_styles: accidental_styles.clone(),
                looks: looks.clone(),
                merges: merges.clone(),
                endings: endings.clone(),
                is_last: end_bar == bars.len(),
                is_trial: true,
                hairpin_spans: hairpin_spans.clone(),
                spacing,
                stretch: 1.0,
            };
            system.set_roles(all_roles.clone());
            let mut indent = 0.0;
            if let Some(page) = &page {
                // Up to the end or a forced new line, all lines are about equally full; the staves
                // of all systems start at the same place, even where some are left out
                if !even_lines.contains_key(&first_bar) {
                    let mut later = system.clone();
                    later.index += 1;
                    let widths = LineWidths {
                        first: page.width - self.indent(&system, &names)?,
                        later: page.width - self.indent(&later, &names)?,
                    };
                    even_lines = self.even_lines(&system, &parts, first_bar, widths, &no_breaks)?;
                }
                let end = *even_lines.get(&first_bar)?;
                system = system.with_bars(end - first_bar, &parts);
                indent = self.indent(&system, &names)?;
                system = self.filled(&system, &parts, page.width - indent, index == 0)?;
            } else {
                system.leave_out(&parts);
            }
            // Drawn once just to see how much room each staff needs, and then where it goes
            let mut trial = parts.clone();
            self.system(&mut Canvas::with_space(space), &system, &mut trial)?;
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
                    canvas = Canvas::with_space(space);
                    last_staff = None;
                    last = system.place_staves(&trial, None);
                }
            }
            system.is_trial = false;
            let mut drawn = Canvas::with_space(space);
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
            first_bar += system.bars.len();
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
}
