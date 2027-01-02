//! Each part's events by the tick they start on, with their ties and beam groups

use std::collections::BTreeMap;
use std::ops::Range;
use std::slice;

use super::ink::Ink;
use diana_music::{
    Clef, Duration, Event, Key, Length, Meter, Omission, Pitch, Side, Sign, beam_groups_from,
    beam_places,
};

use super::beam::{BeamRole, beams_between};
use super::line::{PlaceOnLines, Reading, staff_position};
use super::place::STAFF_DISTANCE;
use super::slur::{OpenSlur, SlurName, ends_at_one_of};
use super::stem_side::has_stems_up;

/// The beams of a group are between its high notes and its low ones when these are at least this
/// many staff positions apart, and this many more for each beam after the first
const LEAST_GAP: i32 = 14;
const GAP_PER_BEAM: i32 = 2;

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
    pub(super) sides_beyond_slurs: Vec<Side>,
    pub(super) beam: Option<BeamRole>,
    /// In one of several voices, the side that its stems and signs usually are on: above for the
    /// first and the third voice, and below for the second and the fourth
    pub(super) side: Option<Side>,
    /// The place of its voice in the part: 0 for the first one, or where there is only one
    pub(super) voice: usize,
    /// The verses of lyrics whose syllable is held over the event after it, also in the next system
    pub(super) held_after: Vec<usize>,
}

impl PlacedEvent {
    /// Silence of so many ticks in the first voice
    fn skip(ticks: u32, staff: usize, reading: Reading) -> PlacedEvent {
        PlacedEvent {
            event: Event::skip(Length::new(Duration::Quarter, 0).lasting(ticks)),
            staff,
            reading,
            tied_in: Vec::new(),
            slur_starts: Vec::new(),
            sides_beyond_slurs: Vec::new(),
            beam: None,
            side: None,
            voice: 0,
            held_after: Vec::new(),
        }
    }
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
        // Beams may be open at the end of the music, which is the end of this voice
        if let Some(last) = run.events.pop() {
            run.events.push(last.with_voice_end());
        }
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
                    let own_side = if event.is_alone() {
                        None
                    } else {
                        event.voice_side().or(Some(side))
                    };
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

    /// Adds the names or grids of the chords that start after the music of this staff has ended,
    /// each at a skip; `end` stays where the music ends
    pub(super) fn add_late_labels(
        &mut self,
        chords: &[Event],
        line: usize,
        staff: usize,
        readings: &ReadingGroup,
        start: u32,
    ) {
        let mut position = start;
        for chord in chords {
            if position >= self.end
                && let Some(label) = chord.chord_label()
            {
                let placed = self.events.entry(position).or_insert_with(|| {
                    PlacedEvent::skip(chord.ticks(), staff, readings.at(position))
                });
                placed.event = placed
                    .event
                    .clone()
                    .with_chord_label_in(line, label.clone());
            }
            position += chord.ticks();
        }
    }

    fn add(&mut self, run: &Run, meter: &Meter, barlines: &[u32], middle: i32) {
        let roles = beam_roles(run, meter, barlines, middle);
        let slurs = slur_starts(run, &roles, middle);
        let slur_sides = sides_of_slurs(run, &slurs);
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
                sides_beyond_slurs: if event.has_scripts_outside_slurs() {
                    slur_sides[index].clone()
                } else {
                    Vec::new()
                },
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
    let mut signs = vec![Sign::Slur, Sign::Fermata, Sign::Bow];
    signs.extend([Sign::Phrase, Sign::TrillLine, Sign::Accidental]);
    if !event.has_free_stem() {
        signs.push(Sign::Stem);
    }
    if !event.has_free_ties() {
        signs.push(Sign::Tie);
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
            event.voice_side().or(Some(Side::Above))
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
    /// How far their brackets are from the notes, where the music says so
    octaves_padding: BTreeMap<u32, Option<u32>>,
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
            octaves_padding: BTreeMap::new(),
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
            self.octaves_padding.insert(tick, event.ottava_padding());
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
        let octaves_padding = match self.octaves_padding.range(..=tick).next_back() {
            Some((_, &padding)) => padding,
            None => None,
        };
        Reading {
            clef: *self.clefs.range(..=tick).next_back().unwrap().1,
            octaves,
            octaves_padding,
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
        let stems_up = stems_of_group(run, notes, middle);
        for index in group.start..group.end {
            let stem_up = stems_up[index - group.start];
            let first = index == group.start;
            let last = index == group.end - 1;
            let place = places[index - group.start];
            let mut beams_before = 0;
            if !first {
                let place_before = places[index - group.start - 1];
                beams_before = beams_between(&part[index - 1], &part[index], place_before);
            }
            let mut beams_after = 0;
            if !last {
                beams_after = beams_between(&part[index], &part[index + 1], place);
            }
            roles.push(Some(BeamRole {
                stem_up,
                first,
                last,
                beams_before,
                beams_after,
                place,
                turns_after: stem_up
                    && !last
                    && !stems_up[index + 1 - group.start]
                    && !part[index].is_rest()
                    && !part[index + 1].is_rest(),
            }));
        }
    }
    roles.resize(part.len(), None);
    roles
}

/// For each event of a beamed group, whether its stem goes up
fn stems_of_group(run: &Run, group: Range<usize>, middle: i32) -> Vec<bool> {
    let events = &run.events[group.clone()];
    let most_go_up = has_stems_up(events, &run.readings[group.clone()], middle);
    let gap = gap_for_beams(run, group.clone());
    let mut stems_up: Vec<bool> = Vec::new();
    for (index, event) in group.zip(events) {
        stems_up.push(match (event.side(Sign::Stem), gap) {
            (Some(side), _) => side == Side::Above,
            (None, Some(gap)) => run.reach(index, middle).0 < gap,
            (None, None) => most_go_up,
        });
    }
    stems_up
}

/// The middle of the gap that the beams of this group go into, in staff positions of the top
/// staff; None when its notes are too near to each other, or when the music itself has a stem that
/// goes away from the gap
fn gap_for_beams(run: &Run, group: Range<usize>) -> Option<i32> {
    let mut beams = 1;
    let mut reaches: Vec<(i32, i32)> = Vec::new();
    for index in group.clone() {
        beams = beams.max(run.events[index].length().duration.beams() as i32);
        if !run.events[index].is_rest() {
            reaches.push(run.reach(index, 0));
        }
    }
    reaches.sort();
    let mut widest = LEAST_GAP + (beams - 1) * GAP_PER_BEAM - 1;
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

/// For each event the sides where slurs go over it, start or end
fn sides_of_slurs(run: &Run, starts: &[Vec<OpenSlur>]) -> Vec<Vec<Side>> {
    let mut all: Vec<Vec<Side>> = Vec::new();
    let mut open: Vec<(Sign, Side)> = Vec::new();
    for (index, event) in run.events.iter().enumerate() {
        open.retain(|(sign, _)| !ends_at_one_of(*sign, event.grace()));
        let mut here = open.clone();
        open.retain(|(sign, _)| !event.slur_ends().contains(sign));
        for slur in &starts[index] {
            here.push((slur.name.sign, slur.side));
            open.push((slur.name.sign, slur.side));
        }
        open.retain(|(sign, _)| !ends_at_one_of(*sign, event.after_grace()));
        all.push(here.iter().map(|(_, side)| *side).collect());
    }
    all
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
