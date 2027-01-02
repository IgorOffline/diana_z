//! One line of music across all staves: its bars, where its staves are, and how it is drawn

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{AccidentalStyle, Bar, Barline, StaffSign, Time, TimeChange, TimeStyle};

use crate::Engraver;

use super::canvas::Canvas;
use super::dynamic::SystemEnd;
use super::empty_staff::{EmptyStaffMap, StaffRole};
use super::ending::{Edge, EndingSpan};
use super::event_box::ChangeBox;
use super::group::{GroupMap, StaffRange};
use super::hairpin_length::HairpinSpan;
use super::line::LineGroup;
use super::merge::MergeMap;
use super::outer_mark::MarkChoice;
use super::part::{Part, note_barlines, room_of_staves};
use super::place::{LowerStaff, outline};
use super::repeat::RepeatSign;
use super::sign_look::{Look, LookMap};
use super::spacing::{Before, Cursor, Spacing};
use super::{PlaceMap, THIN_BARLINE};

/// All in staff spaces: from the start of the staff to its clef
const CLEF_LEFT: f32 = 0.8;
/// From the signs at the start of a line to a repeat sign after them
const BEFORE_REPEAT: f32 = 1.0;
/// How far the staff goes on after the new key or time at the end of a line
const AFTER_LAST_SIGN: f32 = 0.8;

#[derive(Clone)]
pub(super) struct System {
    pub(super) index: usize,
    /// The one of its first bar: 1 for the first bar of the music that is not a pickup
    pub(super) bar_number: usize,
    /// For all systems, see [`numbers_after`](super::bar_number::numbers_after)
    pub(super) bar_numbers: BTreeMap<u32, usize>,
    /// Those of the staves that do not have a number of lines of their own; all have the same space
    pub(super) lines: LineGroup,
    pub(super) staff_lines: Vec<LineGroup>,
    /// Which staves are drawn as such, and which are only rows of signs or left out: these have no
    /// lines in `staff_lines`, and are at no edge of the `groups`
    pub(super) roles: Vec<StaffRole>,
    /// The height of each staff's bottom line, from the top staff down
    pub(super) staves: Vec<f32>,
    /// By the place of a staff, the one right under it, which has no row of signs over it; known
    /// once the staves have their heights
    pub(super) lower_staves: Vec<Option<LowerStaff>>,
    pub(super) groups: GroupMap,
    /// The lines and groups when no staff is left out
    pub(super) all_lines: Vec<LineGroup>,
    pub(super) all_groups: GroupMap,
    pub(super) empty_staves: EmptyStaffMap,
    pub(super) bars: Vec<Bar>,
    /// The tick its music starts at, after the start of its first bar when that is a pickup
    pub(super) start: u32,
    pub(super) end: u32,
    /// The tick after the last note or rest of the score, which may be inside the last bar
    pub(super) music_end: u32,
    /// Every time signature of the score where it starts
    pub(super) new_times: Vec<TimeChange>,
    /// Whether time signatures are only numbers, by the ticks from which on that holds
    pub(super) numeric_times: BTreeMap<u32, bool>,
    /// Those of single staves, from the top one down
    pub(super) time_styles: Vec<BTreeMap<u32, Option<TimeStyle>>>,
    /// The same for which notes have accidentals, for every staff
    pub(super) accidental_styles: Vec<BTreeMap<u32, AccidentalStyle>>,
    /// Which clefs, signatures, barlines and bar numbers are not drawn, in the whole score
    pub(super) looks: LookMap,
    pub(super) merges: MergeMap,
    /// Where a bar only goes on after a barline or line break in its cadenza, in the whole score
    pub(super) bars_go_on: BTreeSet<u32>,
    pub(super) repeat_signs: BTreeMap<u32, RepeatSign>,
    /// The barlines that the music asks for itself, by their ticks
    pub(super) barlines: BTreeMap<u32, Barline>,
    pub(super) endings: BTreeMap<u32, EndingSpan>,
    pub(super) is_last: bool,
    /// It is only drawn to see how much room each staff needs
    pub(super) is_trial: bool,
    /// The hairpins of the whole score that have a length of their own
    pub(super) hairpin_spans: Vec<HairpinSpan>,
    pub(super) spacing: Spacing,
    /// How many times as much room as usual its notes have after them, to fill a page
    pub(super) stretch: f32,
}

/// The bars of a line as they are drawn, and where they are from left to right
pub(super) struct BarRow {
    pub(super) places: PlaceMap,
    clef_reaches: Vec<(f32, f32)>,
    clefs_end: f32,
    /// Where the music starts after the signs at the start
    pub(super) music_left: f32,
    pub(super) end: f32,
    last_barline: f32,
    /// The same with a new key or time after that barline
    pub(super) lines_end: f32,
}

impl System {
    pub(super) fn lines_of(&self, staff: usize) -> LineGroup {
        self.staff_lines[staff]
    }

    pub(super) fn top_line(&self, staff: usize) -> f32 {
        self.staves[staff] + self.lines_of(staff).height()
    }

    /// The height that the barlines of this staff go up to: the top line, or over one or two lines
    pub(super) fn barline_top(&self, staff: usize) -> f32 {
        self.top_line(staff) + self.lines_of(staff).beyond()
    }

    pub(super) fn barline_bottom(&self, staff: usize) -> f32 {
        self.staves[staff] - self.lines_of(staff).beyond()
    }

    /// The place of its top staff with lines among those of the score
    pub(super) fn top(&self) -> usize {
        for (staff, lines) in self.staff_lines.iter().enumerate() {
            if !lines.is_row() {
                return staff;
            }
        }
        0
    }

    pub(super) fn bottom(&self) -> usize {
        let mut bottom = 0;
        for (staff, lines) in self.staff_lines.iter().enumerate() {
            if !lines.is_row() {
                bottom = staff;
            }
        }
        bottom
    }

    pub(super) fn with_lines(&self, range: StaffRange) -> Vec<usize> {
        let mut staves: Vec<usize> = Vec::new();
        for staff in range.first..=range.last {
            if !self.lines_of(staff).is_row() {
                staves.push(staff);
            }
        }
        staves
    }

    /// From the first staff with lines in this range to the last one; None without any
    pub(super) fn without_rows(&self, range: StaffRange) -> Option<StaffRange> {
        let staves = self.with_lines(range);
        Some(StaffRange {
            first: *staves.first()?,
            last: *staves.last()?,
        })
    }

    pub(super) fn is_left_out(&self, staff: usize) -> bool {
        self.roles[staff] == StaffRole::LeftOut
    }

    pub(super) fn leave_out(&mut self, parts: &[Part]) {
        self.set_roles(self.empty_staves.roles(self, parts));
    }

    pub(super) fn set_roles(&mut self, roles: Vec<StaffRole>) {
        for (staff, &role) in roles.iter().enumerate() {
            let lines = self.all_lines[staff];
            self.staff_lines[staff] = match role {
                StaffRole::Staff => lines,
                _ => lines.without_lines(),
            };
        }
        self.roles = roles;
        self.groups = self.all_groups.without_rows(self);
    }

    /// Only the first ones of its bars, whose music is in `parts`
    pub(super) fn with_bars(&self, count: usize, parts: &[Part]) -> System {
        let mut shorter = self.clone();
        shorter.bars.truncate(count);
        shorter.end = shorter.bars[count - 1].end;
        shorter.is_last = self.is_last && count == self.bars.len();
        shorter.leave_out(parts);
        shorter
    }

    pub(super) fn time_at(&self, tick: u32) -> Option<Time> {
        for new in &self.new_times {
            if new.position == tick {
                return Some(new.time);
            }
        }
        None
    }

    /// The same, or the time signature from before for a staff that comes at this tick
    pub(super) fn time_with_passing_at(&self, tick: u32) -> Option<Time> {
        if !(0..self.staves.len()).any(|staff| self.looks.comes_at(staff, tick)) {
            return self.time_at(tick);
        }
        let mut before: Option<Time> = None;
        for new in &self.new_times {
            if new.position <= tick {
                before = Some(new.time);
            }
        }
        before
    }

    pub(super) fn accidental_style(&self, staff: usize, tick: u32) -> AccidentalStyle {
        match self.accidental_styles[staff].range(..=tick).next_back() {
            Some((_, &style)) => style,
            None => AccidentalStyle::Default,
        }
    }

    /// How this sign is drawn at this tick on each staff, from the top one down
    pub(super) fn looks(&self, sign: StaffSign, tick: u32) -> Vec<Look> {
        let mut looks: Vec<Look> = Vec::new();
        for staff in 0..self.staves.len() {
            looks.push(self.look(staff, sign, tick));
        }
        looks
    }

    /// The same on one staff; one without lines has none of these signs
    pub(super) fn look(&self, staff: usize, sign: StaffSign, tick: u32) -> Look {
        if self.lines_of(staff).is_row() {
            return Look::Omitted;
        }
        let has_lines = self.has_lines_from(staff, tick) || self.has_lines_until(staff, tick);
        if sign == StaffSign::BarLine && !has_lines {
            return Look::WithoutLines;
        }
        if sign != StaffSign::BarLine && !self.looks.is_there(staff, tick) {
            return Look::Omitted;
        }
        let starts_line = tick == self.start && self.index > 0;
        if sign == StaffSign::Clef
            && !starts_line
            && self.looks.at(staff, StaffSign::FirstClef, tick) == Look::Omitted
        {
            return Look::Omitted;
        }
        self.looks.at(staff, sign, tick)
    }

    pub(super) fn time_style(&self, staff: usize, tick: u32) -> TimeStyle {
        if let Some((_, &Some(style))) = self.time_styles[staff].range(..=tick).next_back() {
            return style;
        }
        match self.numeric_times.range(..=tick).next_back() {
            Some((_, true)) => TimeStyle::Numbers,
            _ => TimeStyle::Letters,
        }
    }
}

/// Every moment in the bar where some part starts a note or rest, or where there is a barline
/// or breath mark, figured bass, or small notes at the end of a note, or where a staff comes or
/// goes, before the music ends, in order
pub(super) fn columns(parts: &[Part], system: &System, bar: Bar) -> Vec<u32> {
    let mut starts: BTreeSet<u32> = BTreeSet::new();
    for part in parts {
        starts.extend(part.figure_ticks(bar.start, bar.end.min(system.music_end)));
        for voice in &part.voices {
            for (&start, placed) in voice.placed.events.range(bar.start..bar.end) {
                starts.insert(start);
                let end = start + placed.event.ticks();
                let has_more =
                    placed.event.breath().is_some() || placed.event.after_grace().is_some();
                if has_more && end < bar.end.min(system.music_end) {
                    starts.insert(end);
                }
                for later in placed.event.laters() {
                    if start + later.ticks < bar.end {
                        starts.insert(start + later.ticks);
                    }
                }
            }
        }
    }
    for tick in system.looks.passing_ticks() {
        if tick > bar.start && tick < bar.end.min(system.music_end) {
            starts.insert(tick);
        }
    }
    for &tick in system.barlines.keys() {
        if tick > bar.start && tick < bar.end.min(system.music_end) {
            starts.insert(tick);
        }
    }
    Vec::from_iter(starts)
}

impl Engraver {
    /// Draws the signs at the start of a line and its bars, but nothing that goes around the notes
    pub(super) fn bar_row(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
    ) -> Option<BarRow> {
        let lines = system.lines;
        let space = lines.space;
        // A change at the start was announced in the system before, so here is only what is new
        for part in parts.iter_mut() {
            part.clef = part.clef_at(system.start);
            part.key = part.key_up_to(system.start).unwrap_or(part.key);
            part.hairpin_end = 0.0;
            part.pedal_end = 0.0;
            part.lyrics_end = 0.0;
            part.label_ends.clear();
            part.syllable_ends.clear();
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
        let mut x = self.clefs(canvas, system, parts, CLEF_LEFT * space)?;
        let mut front = Cursor::after(Before::Nothing, 0.0, space);
        if x > CLEF_LEFT * space {
            front = Cursor::after(Before::Clef, x, space);
        }
        let clefs_end = front.right;
        x = front.for_key();
        let keys_end = self.key_signatures(canvas, system, parts, x)?;
        if keys_end > x {
            front = Cursor::after(Before::Key, keys_end, space);
        }
        let mut places = PlaceMap {
            start_reach: self.start_reach(system, &parts[top_staff], true)?,
            key_reach: self.start_reach(system, &parts[top_staff], false)?,
            start: front.right,
            start_barline: None,
            times: BTreeMap::new(),
            edges: BTreeMap::new(),
            after_barlines: Vec::new(),
            line_turns: Vec::new(),
        };
        if let Some(time) = system.time_with_passing_at(system.start) {
            let left = front.for_time();
            let end = self.time_signature(canvas, system, time, system.start, left)?;
            if end > left {
                places.times.insert(system.start, left);
                front = Cursor::after(Before::Time, end, space);
            }
        }
        if let Some(sign) = system.repeat_signs.get(&system.start)
            && let Some(start) = sign.at_line_start()
        {
            let looks = system.looks(StaffSign::BarLine, system.start);
            if system.has_barlines(&looks) {
                let left = front.right + BEFORE_REPEAT * space;
                let right = self.repeat_sign(canvas, system, start, &looks, left)?;
                places.start_barline = Some(Edge { left, right });
                front = Cursor::after(Before::Barline, right, space);
            }
        }

        let music_left = front.usual;
        let mut end = music_left;
        let mut last_barline = music_left;
        for (index, &bar) in system.bars.iter().enumerate() {
            x = self.bar(canvas, system, parts, bar, front, &mut places)?;
            end = self.barline(canvas, system, bar, index == system.bars.len() - 1, x)?;
            self.two_bar_signs(canvas, system, parts, bar, (x + end) / 2.0)?;
            let edge = Edge {
                left: x,
                right: end,
            };
            places.edges.insert(bar.end, edge);
            let turns = system.turns_at_barline(parts, bar, edge);
            places.line_turns.extend(turns);
            last_barline = edge.left;
            // The music may end before its last bar does
            places.edges.entry(system.music_end).or_insert(edge);
            front = Cursor::after(Before::Barline, end, space);
        }
        x = front.for_key();
        let keys_end = self.key_changes(canvas, system, parts, system.end, x)?;
        if keys_end > x {
            front = Cursor::after(Before::Key, keys_end, space);
        }
        if let Some(time) = system.time_at(system.end) {
            x = front.for_time();
            let times_end = self.time_signature(canvas, system, time, system.end, x)?;
            if times_end > x {
                front = Cursor::after(Before::Time, times_end, space);
            }
        }
        let lines_end = if front.right > end {
            front.right + AFTER_LAST_SIGN * space
        } else {
            end
        };
        Some(BarRow {
            places,
            clef_reaches,
            clefs_end,
            music_left,
            end,
            last_barline,
            lines_end,
        })
    }

    /// Draws one line of music; returns where its staves end, and None when the font lacks a glyph
    pub(super) fn system(
        &self,
        canvas: &mut Canvas,
        system: &System,
        parts: &mut [Part],
    ) -> Option<f32> {
        let lines = system.lines;
        let BarRow {
            places,
            clef_reaches,
            clefs_end,
            music_left,
            end,
            last_barline,
            lines_end,
        } = self.bar_row(canvas, system, parts)?;
        let top_staff = system.top();
        // The tuplets' numbers go around the articulations, the slurs around both, the fingers,
        // fermatas and other signs around all of these, then the dynamics, and then words
        note_barlines(parts, &places.after_barlines);
        self.marks_at_notes(canvas, system, parts, end)?;
        // What is at the rests of a staff that is left out, except its lyrics, is only drawn to
        // find out what goes on after them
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
        self.inner_bar_numbers(canvas, system, &places, &mut room[top_staff])?;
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
                voice.hairpin = self.dynamics(
                    canvas,
                    system,
                    &mut room,
                    boxes,
                    voice.hairpin.clone(),
                    system_end,
                )?;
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
            let reach = reach(room, system, staff, clef_reaches[staff]);
            (parts[staff].staff_over, parts[staff].staff_under) = reach;
            self.lyrics(canvas, system, (staff, &parts[staff]), room, end)?;
            self.figures(
                canvas,
                system,
                (staff, &parts[staff]),
                room,
                (music_left, end),
            )?;
            self.chord_names(canvas, lines, y, &parts[staff], room, end)?;
        }
        self.marks_under(canvas, system, parts, &places, &mut room[system.bottom()])?;
        for (staff, (part, room)) in parts.iter_mut().zip(room).enumerate() {
            (part.over, part.under) = reach(&room, system, staff, clef_reaches[staff]);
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
            part.forget_drawn();
        }

        if let Some(range) = system.with_lines_at_start(StaffRange {
            first: 0,
            last: parts.len() - 1,
        }) && range.has_sign()
        {
            let heights = (system.staves[range.last], system.top_line(range.first));
            lines.barline(canvas, 0.0, heights, THIN_BARLINE);
        }
        system.staff_lines(canvas, &places.line_turns, end, lines_end);
        Some(lines_end)
    }
}

/// How far all of this room of a staff, with the clef that is `clef` low and high, reaches over its
/// top line and under its bottom one
fn reach(room: &[ChangeBox], system: &System, staff: usize, clef: (f32, f32)) -> (f32, f32) {
    let y = system.staves[staff];
    let (low, high) = clef;
    let lines = system.lines_of(staff);
    let top = system.top_line(staff);
    let mut over = high - top;
    let mut under = y - low;
    if lines.is_row() {
        (over, under) = (f32::NEG_INFINITY, f32::NEG_INFINITY);
    }
    // The other signs at the start are as high as on five lines, also where there are fewer
    let beyond = lines.signs_beyond();
    if beyond > 0.0 {
        over = over.max(beyond);
        under = under.max(beyond);
    }
    for each in room {
        // A skip in a row takes no room
        if lines.is_row() && each.high <= each.low {
            continue;
        }
        over = over.max(each.high - top);
        under = under.max(y - each.low);
    }
    (over, under)
}
