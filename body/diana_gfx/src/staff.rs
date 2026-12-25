mod accidental;
mod articulation;
mod beam;
mod canvas;
mod dynamic;
mod ending;
mod event_box;
mod fermata;
mod layout;
mod line;
mod note;
mod placed;
mod repeat;
mod signature;
mod slur;
mod tempo;
mod triplet;

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{Bar, Clef, Duration, Hairpin, Key, Score, Time, TimeChange, split_by_bar};
use diana_rastral_spi::Rastral;

use crate::Engraver;
use accidental::BarAccidentals;
use beam::BeamedNote;
use canvas::Canvas;
use dynamic::SystemEnd;
use ending::{Edge, EndingSpan, endings};
use event_box::{ChangeBox, EventBox};
use layout::Layout;
use line::Lines;
use note::{Spot, TieStart};
use placed::{Placed, Side};
use repeat::{RepeatSign, repeat_signs};

const PX_PER_MM: f32 = 96.0 / 25.4;

const THIN_BARLINE: f32 = 0.18;
const THICK_BARLINE: f32 = 0.55;
const THIN_THICK_SEPARATION: f32 = 0.37;
const BARS_PER_SYSTEM: usize = 4;
const STAFF_DISTANCE: f32 = 9.0;
const SYSTEM_DISTANCE: f32 = 11.0;
/// At least this much between what is under one staff and what is over the next
const STAFF_CLEARANCE: f32 = 0.8;

const MAX_KEY_ACCIDENTALS: i32 = 7;

/// Room after a column whose next column is a quarter later, in staff spaces;
/// twice as long until the next column adds half of this, and half as long takes half away
const QUARTER_GAP: f32 = 1.5;
/// The least room after a column, so sixteenths and shorter ones (where the halving
/// reaches nothing) stay apart
const MIN_GAP: f32 = 0.6;

/// A drawn score, and the size it should be shown at on the screen
pub struct Staff {
    pub svg: String,
    pub width_px: f32,
    pub height_px: f32,
}

/// Room after a column, in staff spaces, for `ticks` until the next one
fn gap(ticks: u32) -> f32 {
    let quarters = ticks.max(1) as f32 / Duration::Quarter.ticks() as f32;
    (QUARTER_GAP * (1.0 + 0.5 * quarters.log2())).max(MIN_GAP)
}

/// One staff's music from start to end, and what is still open while it is drawn
#[derive(Clone)]
struct Part {
    /// The clef and the key that hold where the drawing is
    clef: Clef,
    key: Key,
    placed: Placed,
    /// Ties waiting for the notes they hold on to: more than one after a chord
    ties: Vec<TieStart>,
    /// The notes of a beamed group so far
    beam: Vec<BeamedNote>,
    /// The room each event of the system takes, for its triplets and slurs
    boxes: Vec<EventBox>,
    /// The room of the system's small clefs and changes of key
    changes: Vec<ChangeBox>,
    /// A slur that goes on in the next system
    slur: Option<Side>,
    /// A hairpin that goes on in the next system
    hairpin: Option<Hairpin>,
    /// How far the system that was drawn last reaches over the top line and under the bottom one
    over: f32,
    under: f32,
}

/// One line of music, across all staves
struct System {
    index: usize,
    lines: Lines,
    /// The height of each staff's bottom line, from the top staff down
    staves: Vec<f32>,
    bars: Vec<Bar>,
    /// The tick that its music starts at, which is later than the start of its first bar when
    /// that bar is a pickup
    start: u32,
    /// The tick after its last bar
    end: u32,
    /// The tick after the last note or rest of the score, which may be inside the last bar
    music_end: u32,
    /// Every time signature of the score where it starts
    new_times: Vec<TimeChange>,
    /// The repeat signs of the whole score, by their ticks
    repeat_signs: BTreeMap<u32, RepeatSign>,
    /// By their first ticks
    endings: BTreeMap<u32, EndingSpan>,
    /// The music ends here
    is_last: bool,
}

impl System {
    /// The time signature that starts at this tick; None when none does
    fn time_at(&self, tick: u32) -> Option<Time> {
        for new in &self.new_times {
            if new.position == tick {
                return Some(new.time);
            }
        }
        None
    }
}

/// Where some things of the system that is being drawn are, for what goes over them
struct Places {
    /// Every time signature
    times: Vec<f32>,
    /// By its tick, every barline, and every column that has none in front of it
    edges: BTreeMap<u32, Edge>,
}

/// The staff above the next one
struct LastStaff {
    y: f32,
    /// How far it reaches under its bottom line
    under: f32,
}

impl LastStaff {
    /// Where the next staff goes: `distance` staff spaces down, or more when the two would touch
    fn next(&self, part: &Part, distance: f32, lines: Lines) -> f32 {
        let needed = self.under + part.over + lines.height() + STAFF_CLEARANCE * lines.space;
        self.y - needed.max(distance * lines.space)
    }
}

impl Engraver {
    /// The staves of a score, played together, each with its own clef and key:
    /// notes and chords that start at the same time stand in one column,
    /// with dots, ties and rests as written, four bars to a system, and the pickup in front;
    /// a note or rest that crosses a barline, or the middle of an even bar it does not start,
    /// is cut there
    ///
    /// Each system starts with the clef and the key signature, the first one also with the time
    /// signature, and so do later bars that change it; a note is given an accidental only where the
    /// key, or an earlier accidental in the same bar, does not already make it right; where the key
    /// changes, naturals cancel what only the old one has; where the clef changes, there is a small
    /// one, in front of the barline if there is one; at the end of a system all changes are already
    /// announced; repeat signs are in place of barlines, or between them
    ///
    /// Eighths and shorter notes are beamed together as the time signature groups them, all stems
    /// one way;
    /// a lone one keeps its flag;
    /// articulations are at the heads, where the stem is not;
    /// a slur is above its notes, or below them when all of their stems go up;
    /// a triplet has a 3 on the side of its stems, and a bracket unless it has a beam of its own;
    /// fermatas are over all of this, and dynamics and hairpins under it;
    /// the endings of a repeat have brackets over the top staff and its fermatas;
    /// tempo marks are over all of these;
    /// staves move apart when there is no room between them
    ///
    /// None when the staves do not share their time signatures and pickup, when a key has more than
    /// seven sharps or flats, when there is no music, or when the font has no such glyph
    pub fn score(&self, rastral: &Rastral, score: &Score) -> Option<Staff> {
        let meter = score.meter()?;
        if rastral.line_count < 2 {
            return None;
        }
        for staff in &score.staves {
            if !are_keys_drawable(staff) {
                return None;
            }
        }
        let space = self.staff_space();
        let mm_per_unit = rastral.staff_height_mm / ((rastral.line_count - 1) as f32 * space);
        let lines = Lines {
            space,
            thickness: rastral.line_thickness_mm / mm_per_unit,
            count: rastral.line_count,
        };

        let mut parts: Vec<Part> = Vec::new();
        let mut total = meter.start();
        for staff in &score.staves {
            // A note that runs over a barline, or over the middle of a bar, becomes tied notes
            let split = split_by_bar(&staff.events, &meter);
            let placed = Placed::new(&split, staff.clef, &meter, lines.middle_position());
            total = total.max(placed.end);
            parts.push(Part {
                clef: staff.clef,
                key: staff.key,
                placed,
                ties: Vec::new(),
                beam: Vec::new(),
                boxes: Vec::new(),
                changes: Vec::new(),
                slur: None,
                hairpin: None,
                over: 0.0,
                under: 0.0,
            });
        }
        if total == meter.start() {
            return None;
        }
        let bars = meter.bars(total);
        // The first time signature is new too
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
        let repeat_signs = repeat_signs(&parts, meter.start());
        let endings = endings(&parts);

        let mut canvas = Canvas::new();
        let mut last_staff: Option<LastStaff> = None;
        let mut first_bar = 0;
        let mut index = 0;
        while first_bar < bars.len() {
            let mut end_bar = first_bar + BARS_PER_SYSTEM;
            if index == 0 && meter.start() > 0 {
                // The pickup does not count as one of the bars of its system
                end_bar += 1;
            }
            end_bar = end_bar.min(bars.len());
            let mut system = System {
                index,
                lines,
                staves: vec![0.0; parts.len()],
                bars: bars[first_bar..end_bar].to_vec(),
                start: meter.start().max(bars[first_bar].start),
                end: bars[end_bar - 1].end,
                music_end: total,
                new_times: new_times.clone(),
                repeat_signs: repeat_signs.clone(),
                endings: endings.clone(),
                is_last: end_bar == bars.len(),
            };
            // Drawn once just to see how much room each staff needs, and then where it goes
            let mut trial = parts.clone();
            self.system(&mut Canvas::new(), &system, &mut trial)?;
            for (staff, part) in trial.iter().enumerate() {
                let distance = if staff == 0 {
                    SYSTEM_DISTANCE
                } else {
                    STAFF_DISTANCE
                };
                let y = match &last_staff {
                    Some(last) => last.next(part, distance, lines),
                    None => 0.0,
                };
                system.staves[staff] = y;
                last_staff = Some(LastStaff {
                    y,
                    under: part.under,
                });
            }
            self.system(&mut canvas, &system, &mut parts)?;
            first_bar = end_bar;
            index += 1;
        }

        Some(Staff {
            svg: canvas.svg(),
            width_px: canvas.width() * mm_per_unit * PX_PER_MM,
            height_px: canvas.height() * mm_per_unit * PX_PER_MM,
        })
    }

    /// Draws one line of music; None when the font is missing a glyph
    fn system(&self, canvas: &mut Canvas, system: &System, parts: &mut [Part]) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        // A change at the start was announced in the system before, so here is only what is new
        for part in parts.iter_mut() {
            part.clef = part.clef_at(system.start);
            part.key = part.key_at(system.start).unwrap_or(part.key);
        }
        let mut x = self.clefs(canvas, system, parts, 0.5 * space)? + space;
        x = self.key_signatures(canvas, system, parts, x)?;
        let mut places = Places {
            times: Vec::new(),
            edges: BTreeMap::new(),
        };
        if let Some(time) = system.time_at(system.start) {
            places.times.push(x);
            x = self.time_signature(canvas, system, time, x)?;
        }
        if let Some(sign) = system.repeat_signs.get(&system.start)
            && sign.starts
        {
            // Where it ends something too, that was at the end of the system before
            let start = RepeatSign {
                ends: false,
                starts: true,
            };
            x = self.repeat_sign(canvas, system, start, x)? + 0.5 * space;
        }
        x += 0.5 * space;

        let mut end = x;
        for (index, &bar) in system.bars.iter().enumerate() {
            x = self.bar(canvas, system, parts, bar, x, &mut places)?;
            end = self.barline(canvas, system, bar, index == system.bars.len() - 1, x)?;
            let edge = Edge {
                left: x,
                right: end,
            };
            places.edges.insert(bar.end, edge);
            // The music may end before its last bar does
            places.edges.entry(system.music_end).or_insert(edge);
            x = end + space;
        }
        let mut changes_end = self.key_changes(canvas, system, parts, system.end, x)?;
        if let Some(time) = system.time_at(system.end) {
            changes_end = self.time_signature(canvas, system, time, changes_end)?;
        }
        // The staff lines go on under them
        let lines_end = if changes_end > x { changes_end } else { end };

        // The slurs go around the triplets' 3s, and the fermatas and dynamics around both
        for (staff, part) in parts.iter_mut().enumerate() {
            let y = system.staves[staff];
            self.triplets(canvas, lines, y, &mut part.boxes)?;
            part.slur = slur::slurs(canvas, lines, &mut part.boxes, part.slur, end);
            self.fermatas(canvas, lines, y, &mut part.boxes, &part.changes)?;
            let next = part.placed.events.range(system.end..).next();
            let system_end = SystemEnd {
                x: end,
                ends_hairpin: next.is_some_and(|(_, placed)| placed.event.ends_hairpin()),
            };
            part.hairpin =
                self.dynamics(canvas, lines, y, &mut part.boxes, part.hairpin, system_end)?;
            part.over = 0.0;
            part.under = 0.0;
            for event in &part.boxes {
                part.over = part.over.max(event.high - y - lines.height());
                part.under = part.under.max(y - event.low);
            }
            for change in &part.changes {
                part.over = part.over.max(change.high - y - lines.height());
                part.under = part.under.max(y - change.low);
            }
        }
        // Over all of that, and under the tempo marks
        self.ending_brackets(canvas, system, &mut parts[0], &places.edges, end)?;
        let top = system.staves[0];
        let reach = self.tempos(canvas, lines, top, parts, &places.times)?;
        parts[0].over = parts[0].over.max(reach - top - lines.height());
        for part in parts.iter_mut() {
            part.boxes.clear();
            part.changes.clear();
        }

        if system.staves.len() > 1 {
            lines.barline(canvas, 0.0, &system.staves, THIN_BARLINE);
        }
        for &staff in &system.staves {
            for line in 0..lines.count {
                canvas.line(0.0, lines_end, staff + line as f32 * space, lines.thickness);
            }
        }
        Some(())
    }

    /// Draws what ends this bar at `x`, across all staves: a barline, a repeat sign, or the two
    /// lines at the end of the music; returns where it ends
    fn barline(
        &self,
        canvas: &mut Canvas,
        system: &System,
        bar: Bar,
        ends_system: bool,
        x: f32,
    ) -> Option<f32> {
        let lines = system.lines;
        let ends_music = system.is_last && ends_system;
        let tick = if ends_music {
            system.music_end
        } else {
            bar.end
        };
        if let Some(&sign) = system.repeat_signs.get(&tick) {
            // A repeat that starts after the last bar has its sign in the next system
            let sign = RepeatSign {
                ends: sign.ends,
                starts: sign.starts && !ends_system,
            };
            if sign.ends || sign.starts {
                return self.repeat_sign(canvas, system, sign, x);
            }
        }
        let end = lines.barline(canvas, x, &system.staves, THIN_BARLINE);
        if ends_music {
            let x = end + THIN_THICK_SEPARATION * lines.space;
            return Some(lines.barline(canvas, x, &system.staves, THICK_BARLINE));
        }
        Some(end)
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
        places: &mut Places,
    ) -> Option<f32> {
        let space = system.lines.space;
        let columns = columns(parts, bar);
        let mut written: Vec<BarAccidentals> = Vec::new();
        for part in parts.iter() {
            written.push(BarAccidentals::new(part.key));
        }

        let mut x = x;
        for (index, &start) in columns.iter().enumerate() {
            if start != system.start {
                for (part, written) in parts.iter().zip(&mut written) {
                    if let Some(key) = part.key_at(start) {
                        written.change_key(key);
                    }
                    if part.clef_at(start) != part.clef {
                        written.change_clef();
                    }
                }
                x = self.clef_changes(canvas, system, parts, start, x)?;
                // At the start of the bar it is there already, in place of the barline
                if let Some(&sign) = system.repeat_signs.get(&start)
                    && start != bar.start
                {
                    x = self.repeat_sign(canvas, system, sign, x)? + space;
                }
                x = self.key_changes(canvas, system, parts, start, x)?;
                if let Some(time) = system.time_at(start) {
                    places.times.push(x);
                    x = self.time_signature(canvas, system, time, x)?;
                }
            }
            places
                .edges
                .entry(start)
                .or_insert(Edge { left: x, right: x });
            // Room in front of the column for the accidentals, which are not in it
            let mut room = 0.0_f32;
            let mut layouts: Vec<Option<Layout>> = Vec::new();
            for (part, written) in parts.iter().zip(&mut written) {
                let mut layout: Option<Layout> = None;
                if let Some(placed) = part.placed.events.get(&start) {
                    let ready = self.layout(system.lines, placed.clone(), written)?;
                    room = room.max(ready.room);
                    layout = Some(ready);
                }
                layouts.push(layout);
            }
            x += room;

            let mut advance = 0.0_f32;
            let mut marks_end = 0.0_f32;
            for (staff, part) in parts.iter_mut().enumerate() {
                if let Some(layout) = &layouts[staff] {
                    let at = Spot {
                        x,
                        staff: system.staves[staff],
                    };
                    let width = self.event(canvas, system, layout, at, part)?;
                    advance = advance.max(width);
                    marks_end = marks_end.max(layout.marks_end);
                }
            }
            let is_last = index == columns.len() - 1;
            let next = if is_last { bar.end } else { columns[index + 1] };
            // Most often there is room enough for the dynamics and fermatas already
            let least = marks_end + MIN_GAP * space;
            x += (advance + gap(next - start) * space).max(least);
        }
        // Those of the next bar are in front of the barline
        self.clef_changes(canvas, system, parts, bar.end, x - 0.5 * space)
    }
}

impl Part {
    /// The key that starts at this tick; None when none does
    fn key_at(&self, tick: u32) -> Option<Key> {
        self.placed.events.get(&tick)?.event.key()
    }

    /// The clef of what starts at this tick; when nothing does, it stays as it is
    fn clef_at(&self, tick: u32) -> Clef {
        match self.placed.events.get(&tick) {
            Some(placed) => placed.clef,
            None => self.clef,
        }
    }
}

/// Whether no key of the staff needs double sharps or double flats
fn are_keys_drawable(staff: &diana_music::Staff) -> bool {
    for event in &staff.events {
        if let Some(key) = event.key()
            && key.fifths().abs() > MAX_KEY_ACCIDENTALS
        {
            return false;
        }
    }
    staff.key.fifths().abs() <= MAX_KEY_ACCIDENTALS
}

/// Every moment in the bar where some part starts a note or rest, in order
fn columns(parts: &[Part], bar: Bar) -> Vec<u32> {
    let mut starts: BTreeSet<u32> = BTreeSet::new();
    for part in parts {
        for (&start, _) in part.placed.events.range(bar.start..bar.end) {
            starts.insert(start);
        }
    }
    Vec::from_iter(starts)
}
