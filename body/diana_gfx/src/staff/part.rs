//! The music of each staff, and what is still open in it while it is drawn

use std::collections::{BTreeMap, BTreeSet};

use super::ink::Ink;
use diana_music::{
    AccidentalStyle, Bar, BreathMark, Clef, Event, Grace, Key, LyricsPlace, Omission, Pedal,
    TimeStyle,
};

use super::AfterBarline;
use super::accidental::AccidentalMemory;
use super::beam::BeamedNote;
use super::breath::Breath;
use super::chord_name::ChordRow;
use super::dynamic::OpenHairpin;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::figure::{FigureColumn, FigureRows};
use super::group::{GroupMap, StaffRange};
use super::line::{LineGroup, Reading};
use super::lyrics::{SungBox, SyllableReach};
use super::other_pedal::PedalMove;
use super::placed::{Placed, PlacedEvent, ReadingGroup};
use super::slide::SlideEnd;
use super::slur::OpenSlur;
use super::system::System;
use super::tie::TieStart;
use super::trill_line::OpenTrill;
use super::tuplet::TupletLook;
use super::words_line::OpenText;

/// Every letter with a double sharp or double flat; no sign is triple
const MAX_KEY_ACCIDENTALS: i32 = 14;

/// One voice of a staff from start to end, and what is still open while it is drawn
#[derive(Clone)]
pub(super) struct Voice {
    pub(super) placed: Placed,
    /// Ties waiting for the notes they hold on to: more than one after a chord
    pub(super) ties: Vec<TieStart>,
    /// Where a slide starts that waits for the note it goes to
    pub(super) slide: Option<SlideEnd>,
    pub(super) beam: Vec<BeamedNote>,
    /// Where the last beam has its ends, when the music says so, as it may go on in the next system
    pub(super) beam_ends: Option<(i32, i32)>,
    /// The room each event of the system takes, for its tuplets and slurs
    pub(super) boxes: Vec<EventBox>,
    /// The inner tuplet that goes on in the next system, and the outer one
    pub(super) tuplets: [Option<TupletLook>; 2],
    /// The slurs that go on in the next system
    pub(super) slurs: Vec<OpenSlur>,
    /// The same for a trill with a wavy line, and for words with a dashed one
    pub(super) trill_line: Option<OpenTrill>,
    pub(super) words_line: Option<OpenText>,
    pub(super) hairpin: Option<OpenHairpin>,
}

impl Voice {
    pub(super) fn new(placed: Placed) -> Voice {
        Voice {
            placed,
            ties: Vec::new(),
            slide: None,
            beam: Vec::new(),
            beam_ends: None,
            boxes: Vec::new(),
            tuplets: [None; 2],
            slurs: Vec::new(),
            trill_line: None,
            words_line: None,
            hairpin: None,
        }
    }

    /// Whether all of its events in this system are on staves without lines; one without events is
    /// on the staff of its part, at `own`
    pub(super) fn is_on_rows(&self, system: &System, own: usize) -> bool {
        if self.boxes.is_empty() {
            return system.lines_of(own).is_row();
        }
        let mut staves = self.boxes.iter().map(|each| each.staff);
        staves.all(|staff| system.lines_of(staff).is_row())
    }

    pub(super) fn is_left_out(&self, system: &System, own: usize) -> bool {
        if self.boxes.is_empty() {
            return system.is_left_out(own);
        }
        self.boxes.iter().all(|each| system.is_left_out(each.staff))
    }

    /// Adds what its events take to the room of the staves that they are on
    pub(super) fn add_to(&self, room: &mut [Vec<ChangeBox>]) {
        for event in &self.boxes {
            room[event.staff].extend(event.room());
        }
    }

    pub(super) fn ends_hairpin_from(&self, tick: u32) -> bool {
        match self.placed.events.range(tick..).next() {
            Some((_, placed)) => {
                placed.event.ends_hairpin() || ends_at_small_notes(placed.event.grace())
            }
            None => false,
        }
    }
}

fn ends_at_small_notes(grace: Option<&Grace>) -> bool {
    grace.is_some_and(Grace::ends_hairpin)
}

/// Where a small clef is
#[derive(Clone, Copy)]
pub(super) struct ClefChange {
    pub(super) tick: u32,
    pub(super) left: f32,
}

#[derive(Clone)]
pub(super) struct Part {
    pub(super) readings: ReadingGroup,
    pub(super) clef: Clef,
    pub(super) key: Key,
    /// The first one has all of the staff's music except what the others have, which have gaps
    /// where the staff has fewer voices
    pub(super) voices: Vec<Voice>,
    /// The room of the system's small clefs, changes of key and words
    pub(super) changes: Vec<ChangeBox>,
    /// The room of the grace notes and breath marks on this staff, which slurs go around
    pub(super) graces: Vec<ChangeBox>,
    /// The last small clef on this staff in the system
    pub(super) clef_change: Option<ClefChange>,
    /// What the bar has so far, for one that goes on
    pub(super) written: Option<AccidentalMemory>,
    /// How far the last hairpin reaches at least in this system, or its word; 0 without one
    pub(super) hairpin_end: f32,
    pub(super) pedal_end: f32,
    /// Where the syllables end, for the number of a verse after them
    pub(super) lyrics_end: f32,
    /// Where the last name or grid of each line of chords ends, by the place of the line
    pub(super) label_ends: BTreeMap<usize, f32>,
    /// Where the last syllable of each verse ends, with the gap after it
    pub(super) syllable_ends: BTreeMap<usize, f32>,
    /// From the top down
    pub(super) chord_lines: Vec<ChordRow>,
    /// The same for figured bass, and where each of its stacks is in this system
    pub(super) figure_rows: Vec<FigureRows>,
    pub(super) figure_columns: Vec<FigureColumn>,
    pub(super) verses_over: usize,
    /// The verses under it that are not as near to it as they can be
    pub(super) lyrics_places: Vec<LyricsPlace>,
    /// The syllables of the system that come while a note goes on, or at a rest for a whole bar
    pub(super) sung: Vec<SungBox>,
    /// Those with a line that are down where the next system starts
    pub(super) pedals_down: Vec<Pedal>,
    /// How far the system that was drawn last reaches over the top line and under the bottom one
    pub(super) over: f32,
    pub(super) under: f32,
    /// The same without its lyrics, chord names and figured bass
    pub(super) staff_over: f32,
    pub(super) staff_under: f32,
    /// All on the staff in that system, from its bottom line; empty for an empty row
    pub(super) outline: Vec<ChangeBox>,
}

/// Tells every event that has a barline right in front of it where that is
pub(super) fn note_barlines(parts: &mut [Part], after_barlines: &[AfterBarline]) {
    for part in parts {
        for voice in &mut part.voices {
            for event in &mut voice.boxes {
                for after in after_barlines {
                    if (event.column_x() - after.x).abs() < 1.0 {
                        event.barline_before = Some(after.barline);
                    }
                }
            }
        }
    }
}

impl Part {
    /// Takes out what one line of music left here for the signs around its notes
    pub(super) fn forget_drawn(&mut self) {
        for voice in &mut self.voices {
            voice.boxes.clear();
        }
        self.changes.clear();
        self.sung.clear();
        self.figure_columns.clear();
    }

    /// How far down and up all goes that is at the staff whose bottom line is at `staff`, or in
    /// `room`, in this system up to `end`
    pub(super) fn reach(
        &self,
        lines: LineGroup,
        staff: f32,
        room: &[ChangeBox],
        end: f32,
    ) -> (f32, f32) {
        let mut high = (staff + lines.height()).max(highest(&[], room, 0.0, end));
        let mut low = staff.min(lowest(&[], room, 0.0, end));
        for voice in &self.voices {
            high = high.max(highest(&voice.boxes, &[], 0.0, end));
            low = low.min(lowest(&voice.boxes, &[], 0.0, end));
        }
        (low, high)
    }

    /// How its notes are written where it is drawn now
    pub(super) fn reading(&self) -> Reading {
        Reading {
            clef: self.clef,
            ..self.readings.at(0)
        }
    }

    /// Whether only the rhythm counts: it has no clef, key or accidentals
    pub(super) fn is_rhythmic(&self) -> bool {
        self.readings.at(0).is_rhythmic()
    }

    /// Whether it has a key and accidentals
    pub(super) fn has_pitches(&self) -> bool {
        self.readings.at(0).has_pitches()
    }

    /// The key that starts at this tick, in any voice; None when none does
    pub(super) fn key_at(&self, tick: u32) -> Option<Key> {
        if !self.has_pitches() {
            return None;
        }
        for voice in &self.voices {
            if let Some(placed) = voice.placed.events.get(&tick)
                && placed.event.key().is_some()
            {
                return placed.event.key();
            }
        }
        None
    }

    /// The last key that starts at this tick or before it; None when that of the staff still holds
    pub(super) fn key_up_to(&self, tick: u32) -> Option<Key> {
        if !self.has_pitches() {
            return None;
        }
        let mut last: Option<(u32, Key)> = None;
        for voice in &self.voices {
            for (&start, placed) in voice.placed.events.range(..=tick).rev() {
                if last.is_some_and(|(latest, _)| start <= latest) {
                    break;
                }
                if let Some(key) = placed.event.key() {
                    last = Some((start, key));
                    break;
                }
            }
        }
        last.map(|(_, key)| key)
    }

    pub(super) fn ends_hairpin_at(&self, tick: u32) -> bool {
        for voice in &self.voices {
            if let Some(placed) = voice.placed.events.get(&tick)
                && (placed.event.ends_hairpin() || ends_at_small_notes(placed.event.grace()))
            {
                return true;
            }
            if let Some(later) = voice.later_at(tick)
                && later.marks.ends_hairpin()
            {
                return true;
            }
            if let Some(placed) = voice.placed.ended_at(tick)
                && ends_at_small_notes(placed.event.after_grace())
            {
                return true;
            }
        }
        false
    }

    /// What this pedal does next, from this tick on; None when it does nothing
    pub(super) fn pedal_from(&self, pedal: Pedal, tick: u32) -> Option<PedalMove> {
        let mut next: Option<(u32, PedalMove)> = None;
        for voice in &self.voices {
            for (&start, placed) in voice.placed.events.range(tick..) {
                if let Some(moves) = PedalMove::of(&placed.event, pedal) {
                    if next.is_none_or(|(before, _)| start < before) {
                        next = Some((start, moves));
                    }
                    break;
                }
            }
        }
        next.map(|(_, moves)| moves)
    }

    pub(super) fn breaths_at(&self, tick: u32) -> Vec<Breath> {
        let mut breaths: Vec<Breath> = Vec::new();
        for voice in &self.voices {
            if let Some(placed) = voice.placed.ended_at(tick)
                && let Some(breath) = placed.event.breath()
            {
                // One is as large as what comes after it, and a caesura is for everyone
                let next = voice.placed.events.get(&tick).unwrap_or(placed);
                let is_comma = breath == BreathMark::Comma;
                if is_comma && placed.event.omits(Omission::BreathingSign) {
                    continue;
                }
                breaths.push(Breath {
                    staff: placed.staff,
                    mark: breath,
                    size: if is_comma { next.event.size() } else { 0 },
                    ink: if is_comma {
                        Ink::of(&placed.event, Omission::BreathingSign)
                    } else {
                        Ink::PLAIN
                    },
                });
            }
        }
        breaths
    }

    /// How far to the right these syllables need the column where they are, in which their note is
    /// at `note_x`; they may be under other notes, but not under those of the same verse
    pub(super) fn column_after_syllables(&self, syllables: &[SyllableReach], note_x: f32) -> f32 {
        let mut column = 0.0_f32;
        for syllable in syllables {
            let end = self
                .syllable_ends
                .get(&syllable.verse)
                .map_or(0.0, |&end| end);
            column = column.max(end + syllable.left - note_x);
        }
        column
    }

    /// Keeps these, whose note is at `x`
    pub(super) fn sing(&mut self, syllables: &[SyllableReach], x: f32) {
        for syllable in syllables {
            self.syllable_ends
                .insert(syllable.verse, x + syllable.right);
        }
    }

    pub(super) fn clef_at(&self, tick: u32) -> Clef {
        self.readings.at(tick).clef
    }

    /// Where the small clef for this tick starts; None when the clef does not change there
    pub(super) fn clef_left_at(&self, tick: u32) -> Option<f32> {
        match self.clef_change {
            Some(change) if change.tick == tick => Some(change.left),
            _ => None,
        }
    }
}

/// How many voices the staff has next to the first one where it has the most of them
pub(super) fn most_other_voices(events: &[Event]) -> usize {
    let mut most = 0;
    for event in events {
        most = most.max(event.other_voices().len());
    }
    most
}

/// Whether no key of the staff needs triple sharps or triple flats, such as D double sharp major
pub(super) fn are_keys_drawable(staff: &diana_music::Staff) -> bool {
    let mut keys = vec![staff.key];
    for event in &staff.events {
        keys.extend(event.key());
        for each in event.other_voices().iter().flatten() {
            keys.extend(each.key());
        }
    }
    for key in keys {
        if key.fifths().abs() > MAX_KEY_ACCIDENTALS {
            return false;
        }
    }
    true
}

/// Whether a score with this many staves has all of those that the notes of this one are on
pub(super) fn are_on_staves(staff: &diana_music::Staff, count: usize) -> bool {
    for event in &staff.events {
        for each in [event]
            .into_iter()
            .chain(event.other_voices().iter().flatten())
        {
            if each.staff().is_some_and(|staff| staff >= count) {
                return false;
            }
        }
    }
    true
}

/// What is on each staff of the system so far, whichever part it is from
pub(super) fn room_of_staves(parts: &mut [Part]) -> Vec<Vec<ChangeBox>> {
    let mut room: Vec<Vec<ChangeBox>> = Vec::new();
    for part in parts.iter_mut() {
        let mut own = std::mem::take(&mut part.changes);
        own.append(&mut part.graces);
        room.push(own);
    }
    for part in parts.iter() {
        for voice in &part.voices {
            voice.add_to(&mut room);
        }
    }
    room
}

/// Every tick where the music asks for a new system: whichever staff says so, it is for all of them
pub(super) fn line_breaks(parts: &[Part]) -> BTreeSet<u32> {
    let mut breaks: BTreeSet<u32> = BTreeSet::new();
    for part in parts {
        for voice in &part.voices {
            for (&start, placed) in &voice.placed.events {
                if placed.event.has_line_break() {
                    breaks.insert(start + placed.event.ticks());
                }
            }
        }
    }
    breaks
}

/// The same for the ticks where the music asks for a new page; each of them is a line break too
pub(super) fn page_breaks(parts: &[Part]) -> BTreeSet<u32> {
    let mut breaks: BTreeSet<u32> = BTreeSet::new();
    for (start, placed) in all_events(parts) {
        if placed.event.has_page_break() {
            breaks.insert(start + placed.event.ticks());
        }
    }
    breaks
}

/// The ticks where the music asks that the line go on, and where it asks that the page go on
pub(super) fn no_breaks(parts: &[Part]) -> (BTreeSet<u32>, BTreeSet<u32>) {
    let mut lines: BTreeSet<u32> = BTreeSet::new();
    let mut pages: BTreeSet<u32> = BTreeSet::new();
    for (start, placed) in all_events(parts) {
        let end = start + placed.event.ticks();
        if placed.event.has_no_break() {
            lines.insert(end);
        }
        if placed.event.has_no_page_break() {
            pages.insert(end);
        }
    }
    (lines, pages)
}

/// The ends of bars that a note, a rest or a beam goes on over, so that a line only ends there when
/// the music asks for that
pub(super) fn ends_under_music(parts: &[Part], bars: &[Bar]) -> BTreeSet<u32> {
    let mut ends: BTreeSet<u32> = BTreeSet::new();
    for (start, placed) in all_events(parts) {
        let event = &placed.event;
        let end = start + event.ticks();
        if placed.beam.is_some_and(|role| !role.last) {
            ends.insert(end);
        }
        if event.is_skip() || event.fills_bar() || event.again_sign().is_some() {
            continue;
        }
        let first = bars.partition_point(|bar| bar.end <= start);
        for bar in &bars[first..] {
            if bar.end >= end {
                break;
            }
            ends.insert(bar.end);
        }
    }
    ends
}

/// The events of every voice of these parts with the ticks they start at, one voice after another
pub(super) fn all_events(parts: &[Part]) -> Vec<(u32, &PlacedEvent)> {
    let mut all: Vec<(u32, &PlacedEvent)> = Vec::new();
    for part in parts {
        for voice in &part.voices {
            for (&start, placed) in &voice.placed.events {
                all.push((start, placed));
            }
        }
    }
    all
}

/// Which notes have accidentals, for every staff by the tick from which each style holds; a style
/// for pianos is for all staves of its piano, except those that have had another one of their own
pub(super) fn accidental_styles(
    parts: &[Part],
    groups: &GroupMap,
) -> Vec<BTreeMap<u32, AccidentalStyle>> {
    let own = own_accidental_styles(parts);
    let mut all: Vec<BTreeMap<u32, AccidentalStyle>> = Vec::new();
    for (staff, own) in own.iter().enumerate() {
        let mut styles: BTreeMap<u32, AccidentalStyle> = BTreeMap::new();
        for (&start, &style) in own {
            if !is_for_pianos(style) {
                styles.insert(start, style);
            }
        }
        let first_own = styles.keys().next().copied().unwrap_or(u32::MAX);
        let piano = groups.piano_of(staff).unwrap_or(StaffRange {
            first: staff,
            last: staff,
        });
        for other in &own_accidental_styles(&parts[piano.first..=piano.last]) {
            for (&start, &style) in other {
                if is_for_pianos(style) && start < first_own {
                    styles.insert(start, style);
                }
            }
        }
        all.push(styles);
    }
    all
}

fn is_for_pianos(style: AccidentalStyle) -> bool {
    matches!(
        style,
        AccidentalStyle::Piano | AccidentalStyle::PianoCautionary
    )
}

/// The same with only what the music says in each staff
fn own_accidental_styles(parts: &[Part]) -> Vec<BTreeMap<u32, AccidentalStyle>> {
    let mut all: Vec<BTreeMap<u32, AccidentalStyle>> = Vec::new();
    for part in parts {
        let mut styles: BTreeMap<u32, AccidentalStyle> = BTreeMap::new();
        for voice in &part.voices {
            for (&start, placed) in &voice.placed.events {
                if let Some(style) = placed.event.accidental_style() {
                    styles.insert(start, style);
                }
            }
        }
        all.push(styles);
    }
    all
}

/// Whether time signatures are only numbers, by the ticks from which on that holds; where two
/// staves do not agree, the lower one decides
pub(super) fn numeric_times(parts: &[Part]) -> BTreeMap<u32, bool> {
    let mut numeric: BTreeMap<u32, bool> = BTreeMap::new();
    for (start, placed) in all_events(parts) {
        if let Some(is_numeric) = placed.event.numeric_times() {
            numeric.insert(start, is_numeric);
        }
    }
    numeric
}

/// The style of the time signatures of each staff that has its own, by the tick it starts at
pub(super) fn time_styles(parts: &[Part]) -> Vec<BTreeMap<u32, Option<TimeStyle>>> {
    let mut all: Vec<BTreeMap<u32, Option<TimeStyle>>> = Vec::new();
    for part in parts {
        let mut styles: BTreeMap<u32, Option<TimeStyle>> = BTreeMap::new();
        for voice in &part.voices {
            for (&start, placed) in &voice.placed.events {
                if let Some(style) = placed.event.staff_time_style() {
                    styles.insert(start, style);
                }
            }
        }
        all.push(styles);
    }
    all
}
