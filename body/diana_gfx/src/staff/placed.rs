//! Each part's events by the tick they start on, with their ties and beam groups

use std::collections::BTreeMap;
use std::ops::Range;
use std::slice;

use super::ink::Ink;
use diana_music::{
    Clef, Event, Key, Meter, Omission, Pitch, Side, Sign, beam_groups_from, beam_places,
};

use super::beam::BeamRole;
use super::line::{PlaceOnLines, Reading, staff_position};
use super::place::STAFF_DISTANCE;
use super::slur::{OpenSlur, SlurName, ends_at_one_of};

/// The beams of a group on two staves are between them when its nearest notes there are at least
/// this many staff positions apart
const LEAST_GAP: i32 = 14;

/// A part's events by the tick they start on, where 0 is the start of the first bar,
/// even when only the end of that bar is there, as a pickup
#[derive(Clone)]
pub(super) struct Placed {
    pub(super) events: BTreeMap<u32, PlacedEvent>,
    pub(super) end: u32,
}

impl Placed {
    pub(super) fn ended_at(&self, tick: u32) -> Option<&PlacedEvent> {
        let (start, placed) = self.events.range(..tick).next_back()?;
        (start + placed.event.ticks() == tick).then_some(placed)
    }
}

/// One event of a part, with what drawing it needs to know about its neighbors
#[derive(Clone)]
pub(super) struct PlacedEvent {
    pub(super) event: Event,
    /// The place in the score of the staff that it is on, which may be another one than its part's
    pub(super) staff: usize,
    pub(super) reading: Reading,
    /// The pitches that a tie holds on from the event before: they get no accidental again,
    /// except at the start of a line, and their ties end here
    pub(super) tied_in: Vec<Pitch>,
    pub(super) slur_starts: Vec<OpenSlur>,
    pub(super) beam: Option<BeamRole>,
    /// In one of several voices, the side that its stems and signs usually are on: above for the
    /// first and the third voice, and below for the second and the fourth
    pub(super) side: Option<Side>,
    /// The place of its voice in the part: 0 for the first one, or where there is only one
    pub(super) voice: usize,
    /// The verses of lyrics whose syllable is held over the event after it, also in the next system
    pub(super) held_after: Vec<usize>,
}

/// Neighboring events of one voice, and what is known about each of them
struct Run {
    voice: usize,
    start: u32,
    events: Vec<Event>,
    staves: Vec<usize>,
    /// How many staves with lines are over each of these
    places: Vec<usize>,
    readings: Vec<Reading>,
    sides: Vec<Option<Side>>,
}

impl Run {
    fn new(voice: usize, start: u32) -> Run {
        Run {
            voice,
            start,
            events: Vec::new(),
            staves: Vec::new(),
            places: Vec::new(),
            readings: Vec::new(),
            sides: Vec::new(),
        }
    }

    fn stem_up(&self, index: usize, role: Option<BeamRole>, middle: i32) -> bool {
        match role {
            Some(role) => role.stem_up,
            None => has_stems_up(
                slice::from_ref(&self.events[index]),
                slice::from_ref(&self.readings[index]),
                middle,
            ),
        }
    }

    /// The staff positions of its lowest and its highest note, counted from the top staff of the
    /// score as if all staves were as near to each other as they can be; a rest is at `middle`
    fn reach(&self, index: usize, middle: i32) -> (i32, i32) {
        let down = self.places[index] as i32 * (2.0 * STAFF_DISTANCE) as i32;
        let mut low = i32::MAX;
        let mut high = i32::MIN;
        for &pitch in self.events[index].pitches() {
            let position = staff_position(self.readings[index], pitch);
            low = low.min(position);
            high = high.max(position);
        }
        if self.events[index].is_rest() {
            (low, high) = (middle, middle);
        }
        (low - down, high - down)
    }
}

impl Placed {
    /// The part's events by start, with the beam groups diana_music finds and the way each
    /// group's stems go; `own_staff` is the place of its staff, `readings` say how the notes of
    /// every staff are written, `barlines` are the positions of those that the music asks for
    /// itself, and `middle` is the staff position of the middle line
    pub(super) fn new(
        part: &[Event],
        own_staff: usize,
        readings: &[ReadingGroup],
        meter: &Meter,
        barlines: &[u32],
        middle: i32,
    ) -> Placed {
        let sides = first_sides(part);
        let mut run = Run::new(0, meter.start());
        let mut position = meter.start();
        let mut staff = own_staff;
        for (event, &side) in part.iter().zip(&sides) {
            staff = event.staff().unwrap_or(staff);
            run.staves.push(staff);
            run.places.push(place_of(staff, readings));
            run.readings.push(readings[staff].at(position));
            run.sides.push(side);
            let sided = match side {
                Some(side) => with_signs_on(event, side),
                None => event.clone(),
            };
            run.events.push(readings[staff].in_key(position, sided));
            position += event.ticks();
        }
        let mut placed = Placed {
            events: BTreeMap::new(),
            end: meter.start(),
        };
        placed.add(&run, meter, barlines, middle);
        placed
    }

    /// What the voice at this place, from 1, plays wherever these events start it; beams and ties
    /// go on from one of them to another that starts where it ends, but only beams that the music
    /// asks for itself go on over a repeat sign
    pub(super) fn other(
        &self,
        voice: usize,
        own_staff: usize,
        readings: &[ReadingGroup],
        meter: &Meter,
        barlines: &[u32],
        middle: i32,
    ) -> Placed {
        let mut other = Placed {
            events: BTreeMap::new(),
            end: meter.start(),
        };
        let side = if voice % 2 == 0 {
            Side::Above
        } else {
            Side::Below
        };
        let mut run = Run::new(voice, meter.start());
        let mut run_end = meter.start();
        let mut barlines = barlines.to_vec();
        for (&start, placed) in &self.events {
            if placed.event.repeat_starts() > 0 {
                barlines.push(start);
            }
            if !placed.event.repeat_passes().is_empty() {
                barlines.push(start + placed.event.ticks());
            }
        }
        for (&start, placed) in &self.events {
            if let Some(events) = placed.event.other_voices().get(voice - 1) {
                if start != run_end {
                    other.add(&run, meter, &barlines, middle);
                    run = Run::new(voice, start);
                    run_end = start;
                }
                let mut staff = own_staff;
                for event in events {
                    staff = event.staff().unwrap_or(staff);
                    run.staves.push(staff);
                    run.places.push(place_of(staff, readings));
                    let own_side = if event.is_alone() { None } else { Some(side) };
                    let sided = match own_side {
                        Some(side) => with_signs_on(event, side),
                        None => event.clone(),
                    };
                    run.events.push(readings[staff].in_key(run_end, sided));
                    run.readings.push(readings[staff].at(run_end));
                    run_end += event.ticks();
                    run.sides.push(own_side);
                }
            }
        }
        other.add(&run, meter, &barlines, middle);
        other
    }

    /// Moves what the pedals do in another voice to the first one where both start something, so
    /// that the signs of the two are together
    pub(super) fn take_pedals(&mut self, other: &mut Placed) {
        for (start, placed) in &mut other.events {
            if let Some(first) = self.events.get_mut(start) {
                first.event.take_pedals(&mut placed.event);
            }
        }
    }

    fn add(&mut self, run: &Run, meter: &Meter, barlines: &[u32], middle: i32) {
        let roles = beam_roles(run, meter, barlines, middle);
        let slurs = slur_starts(run, &roles, middle);
        let mut position = run.start;
        for (index, event) in run.events.iter().enumerate() {
            let mut tied_in: Vec<Pitch> = Vec::new();
            let mut small_notes = event.grace();
            if index > 0 {
                let before = &run.events[index - 1];
                tied_in.extend(before.held_into(event));
                small_notes = small_notes.or(before.after_grace());
            }
            if let Some(last) = small_notes.and_then(|grace| grace.notes.last()) {
                tied_in.extend(last.held_into(event));
            }
            let placed = PlacedEvent {
                event: event.clone(),
                staff: run.staves[index],
                reading: run.readings[index],
                tied_in,
                slur_starts: slurs[index].clone(),
                beam: roles[index],
                side: run.sides[index],
                voice: run.voice,
                held_after: match run.events.get(index + 1) {
                    Some(next) => next.held_verses().to_vec(),
                    None => Vec::new(),
                },
            };
            self.events.insert(position, placed);
            position += event.ticks();
        }
        self.end = self.end.max(position);
    }
}

/// The same event of one of several voices, with its stem, slur, ties and all signs on the side of
/// that voice, unless the music says where they are; so are the fingers of a chord, which would be
/// on both sides of it otherwise, in the way of the other voices
pub(super) fn with_signs_on(event: &Event, side: Side) -> Event {
    let mut signs = vec![Sign::Slur, Sign::Tie, Sign::Fermata, Sign::Bow];
    signs.extend([Sign::Phrase, Sign::TrillLine, Sign::Accidental]);
    if !event.has_free_stem() {
        signs.push(Sign::Stem);
    }
    signs.extend(event.slur_starts());
    for &articulation in event.articulations() {
        signs.push(Sign::Articulation(articulation));
    }
    for index in 0..event.note_articulations().len() {
        signs.push(Sign::NoteArticulation(index));
    }
    for &technique in event.techniques() {
        if technique.own_side().is_none() {
            signs.push(Sign::Technique(technique));
        }
    }
    for index in 0..event.fingers().len() {
        signs.push(Sign::Finger(index));
    }
    for finger in event.note_fingers() {
        signs.push(Sign::NoteFinger(finger.note));
    }
    for string in event.note_strings() {
        signs.push(Sign::NoteString(string.note));
    }
    let mut event = event.clone();
    for sign in signs {
        if event.side(sign).is_none() {
            event = event.on_side(sign, side);
        }
    }
    event
}

/// For each event of a staff its side as the first of several voices; where it is in the only one
/// it has none, unless the music gives it one
fn first_sides(part: &[Event]) -> Vec<Option<Side>> {
    let mut sides: Vec<Option<Side>> = Vec::new();
    let mut position = 0;
    let mut voices_end = 0;
    for event in part {
        if !event.other_voices().is_empty() {
            voices_end = position + event.other_voices_ticks();
        }
        sides.push(if event.is_alone() {
            None
        } else if position < voices_end {
            Some(Side::Above)
        } else {
            event.voice_side()
        });
        position += event.ticks();
    }
    sides
}

/// How the notes of a staff are written: by the ticks they start at, its clefs and how many
/// octaves lower than they sound they are; what any of its voices changes is for the whole staff
#[derive(Clone)]
pub(super) struct ReadingGroup {
    clefs: BTreeMap<u32, Clef>,
    octaves: BTreeMap<u32, i32>,
    keys: BTreeMap<u32, Key>,
    place: PlaceOnLines,
}

impl ReadingGroup {
    /// `clef` and `key` are before all others
    pub(super) fn new(
        part: &[Event],
        clef: Clef,
        key: Key,
        place: PlaceOnLines,
        meter: &Meter,
    ) -> ReadingGroup {
        let mut readings = ReadingGroup {
            clefs: BTreeMap::new(),
            octaves: BTreeMap::new(),
            keys: BTreeMap::new(),
            place,
        };
        readings.clefs.insert(0, clef);
        readings.keys.insert(0, key);
        let mut position = meter.start();
        for event in part {
            readings.change(position, event);
            for voice in event.other_voices() {
                let mut voice_position = position;
                for each in voice {
                    readings.change(voice_position, each);
                    voice_position += each.ticks();
                }
            }
            position += event.ticks();
        }
        readings
    }

    fn change(&mut self, tick: u32, event: &Event) {
        if let Some(key) = event.key() {
            self.keys.insert(tick, key);
        }
        // Neither can be seen where only the rhythm counts
        if !matches!(self.place, PlaceOnLines::ByClef { .. }) {
            return;
        }
        if let Some(clef) = event.clef() {
            self.clefs.insert(tick, clef);
        }
        if let Some(octaves) = event.ottava() {
            self.octaves.insert(tick, octaves);
        }
    }

    /// The same event of this staff, which starts at this tick, with the tonic of its key
    fn in_key(&self, tick: u32, mut event: Event) -> Event {
        let (_, key) = self.keys.range(..=tick).next_back().unwrap();
        event.set_tonic(key.letter);
        event
    }

    pub(super) fn at(&self, tick: u32) -> Reading {
        let octaves = match self.octaves.range(..=tick).next_back() {
            Some((_, &octaves)) => octaves,
            None => 0,
        };
        Reading {
            clef: *self.clefs.range(..=tick).next_back().unwrap().1,
            octaves,
            place: self.place,
        }
    }

    pub(super) fn octaves_go_on(&self, tick: u32) -> bool {
        self.at(tick).octaves != 0 && !self.octaves.contains_key(&tick)
    }
}

/// How many staves with lines are over this one
fn place_of(staff: usize, readings: &[ReadingGroup]) -> usize {
    let mut place = 0;
    for reading in &readings[..staff] {
        if reading.place != PlaceOnLines::Nowhere {
            place += 1;
        }
    }
    place
}

fn beam_roles(run: &Run, meter: &Meter, barlines: &[u32], middle: i32) -> Vec<Option<BeamRole>> {
    let part = &run.events;
    let mut roles: Vec<Option<BeamRole>> = Vec::new();
    let groups = beam_groups_from(part, run.start, meter, barlines);
    let places = beam_places(part, run.start, &groups, meter);
    for (group, places) in groups.iter().zip(places) {
        roles.resize(group.start, None);
        let notes = group.start..group.end;
        let most_go_up = has_stems_up(&part[notes.clone()], &run.readings[notes.clone()], middle);
        let gap = gap_between_staves(run, notes);
        for index in group.start..group.end {
            let stem_up = match (part[index].side(Sign::Stem), gap) {
                (Some(side), _) => side == Side::Above,
                (None, Some(gap)) => run.reach(index, middle).0 < gap,
                (None, None) => most_go_up,
            };
            let first = index == group.start;
            let last = index == group.end - 1;
            roles.push(Some(BeamRole {
                stem_up,
                first,
                last,
                place: places[index - group.start],
            }));
        }
    }
    roles.resize(part.len(), None);
    roles
}

/// The middle of the gap that the beams of this group go into, in staff positions of the top
/// staff; None when all of it is on one staff, when its notes are too near to each other, or when
/// the music itself has a stem that goes away from the gap
fn gap_between_staves(run: &Run, group: Range<usize>) -> Option<i32> {
    let mut is_across = false;
    let mut reaches: Vec<(i32, i32)> = Vec::new();
    for index in group.clone() {
        is_across |= run.staves[index] != run.staves[group.start];
        if !run.events[index].is_rest() {
            reaches.push(run.reach(index, 0));
        }
    }
    if !is_across {
        return None;
    }
    reaches.sort();
    let mut widest = LEAST_GAP - 1;
    let mut middle: Option<i32> = None;
    let mut high = reaches[0].1;
    for (next_low, next_high) in reaches {
        if next_low - high > widest {
            widest = next_low - high;
            middle = Some((next_low + high) / 2);
        }
        high = high.max(next_high);
    }
    let gap = middle?;
    for index in group {
        let goes_in = run.reach(index, 0).0 < gap;
        if let Some(side) = run.events[index].side(Sign::Stem)
            && goes_in != (side == Side::Above)
        {
            return None;
        }
    }
    Some(gap)
}

fn slur_starts(run: &Run, roles: &[Option<BeamRole>], middle: i32) -> Vec<Vec<OpenSlur>> {
    let mut signs: Vec<Sign> = Vec::new();
    for event in &run.events {
        for sign in event.slur_starts() {
            if !signs.contains(&sign) {
                signs.push(sign);
            }
        }
    }
    let mut starts: Vec<Vec<OpenSlur>> = vec![Vec::new(); run.events.len()];
    for sign in signs {
        for (index, side) in slur_sides(run, roles, middle, sign).iter().enumerate() {
            if let &Some(side) = side {
                let event = &run.events[index];
                let kind = if sign.is_phrase() {
                    Omission::PhrasingSlur
                } else {
                    Omission::Slur
                };
                for name in SlurName::all_at(event, sign) {
                    starts[index].push(OpenSlur {
                        name,
                        side: name.own_side(event).unwrap_or(side),
                        style: event.curve_style(sign),
                        ink: Ink::of(event, kind),
                    });
                }
            }
        }
    }
    starts
}

/// For each event the side of this slur when it starts there, or None when it does not: below when
/// all of its notes have their stems up, and above otherwise, unless the music says where it is
fn slur_sides(run: &Run, roles: &[Option<BeamRole>], middle: i32, sign: Sign) -> Vec<Option<Side>> {
    let part = &run.events;
    let mut sides: Vec<Option<Side>> = vec![None; part.len()];
    let mut start: Option<usize> = None;
    let mut side = Side::Below;
    for (index, event) in part.iter().enumerate() {
        if ends_at_one_of(sign, event.grace()) {
            start = None;
        }
        let stem_up = run.stem_up(index, roles[index], middle);
        let own_side = if event.is_rest() || stem_up {
            Side::Below
        } else {
            Side::Above
        };
        if own_side == Side::Above {
            side = Side::Above;
        }
        if let Some(start) = start {
            sides[start] = Some(part[start].side(sign).unwrap_or(side));
        }
        if event.slur_ends().contains(&sign) {
            start = None;
        }
        if event.slur_starts().contains(&sign) {
            start = Some(index);
            side = own_side;
            sides[index] = Some(event.side(sign).unwrap_or(side));
        }
        // One that starts at a small note has its side from there
        if ends_at_one_of(sign, event.after_grace()) {
            start = None;
        }
    }
    sides
}

/// Whether the stems of a beamed group, or of one note or chord, go up: the note farthest from the
/// middle line decides, so that the stems stay on the staff
///
/// When it is as far above as another one is below, most stems go where they would without a beam;
/// a rest under the beam counts as one that goes down. When that is equal too, the side whose
/// notes are farther away in all decides, and at last they go down, as for a note on the middle
/// line; `readings` says how the notes of each event are written
///
/// When the music says where some of the stems go, only the last three count, for the others
///
/// Where only the rhythm counts all notes are on the middle, and there the stems go up
pub(super) fn has_stems_up(events: &[Event], readings: &[Reading], middle: i32) -> bool {
    let mut up = StemSide::default();
    let mut down = StemSide::default();
    let mut is_set = false;
    let mut is_rhythmic = false;
    for (event, &reading) in events.iter().zip(readings) {
        if event.is_skip() {
            continue;
        }
        let mut below = 0;
        let mut above = 0;
        is_rhythmic |= reading.is_rhythmic();
        for &pitch in event.pitches() {
            let step = staff_position(reading, pitch) - middle;
            below = below.max(-step);
            above = above.max(step);
        }
        up.farthest = up.farthest.max(below);
        down.farthest = down.farthest.max(above);
        let goes_up = match event.side(Sign::Stem) {
            Some(side) => side == Side::Above,
            None => below > above || reading.is_rhythmic(),
        };
        is_set |= event.side(Sign::Stem).is_some();
        if goes_up {
            up.stems += 1;
            up.distance += below;
        } else {
            down.stems += 1;
            down.distance += above;
        }
    }
    if is_set {
        up.farthest = 0;
        down.farthest = 0;
    }
    up > down || is_rhythmic && up == down
}

/// What speaks for stems up or for stems down, the most important first
#[derive(Default, PartialEq, PartialOrd)]
struct StemSide {
    /// How far the farthest note is on the other side of the middle line
    farthest: i32,
    /// How many notes and chords would have such a stem without a beam
    stems: i32,
    /// How far the farthest notes of those are from the middle line, together
    distance: i32,
}
