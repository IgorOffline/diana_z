//! Slurs: curves over or under all the notes they join

use diana_music::{CurveStyle, Fermata, Grace, Side, Sign};

use super::System;
use super::canvas::{Canvas, Curve};
use super::event_box::{ChangeBox, EventBox, HeadSpot, SmallNote};
use super::line::LineGroup;
use super::outer_mark::fermata_reach;

/// All in staff spaces: how far a slur stays away from the notes
const CLEARANCE: f32 = 0.4;
/// The same from the middle of a head, for a slur at one note of a chord
const FROM_HEAD: f32 = 0.27;
/// How high it is in the middle: a bit more for every space it is long, up to MAX_HEIGHT,
/// or up to MAX_HEIGHT_OVER_NOTES when notes are in its way
const MIN_HEIGHT: f32 = 0.6;
const MIN_HEIGHT_AT_HEAD: f32 = 0.3;
const HEIGHT_PER_SPACE: f32 = 0.06;
const MAX_HEIGHT: f32 = 2.0;
const MAX_HEIGHT_OVER_NOTES: f32 = 3.0;
const BESIDE_STEM: f32 = 0.2;
/// How long each part of it is whose room is measured
const ROOM_STEP: f32 = 0.5;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// Whether this slur ends at one of these small notes
pub(super) fn ends_at_one_of(sign: Sign, grace: Option<&Grace>) -> bool {
    grace.is_some_and(|grace| {
        grace
            .notes
            .iter()
            .any(|note| note.slur_ends().contains(&sign))
    })
}

/// The notes that this slur can go over, from left to right, with the small ones in front of each
/// event and at its end
fn slur_notes(sign: Sign, events: &[EventBox]) -> Vec<SlurNote> {
    let mut notes: Vec<SlurNote> = Vec::new();
    for (index, event) in events.iter().enumerate() {
        for (place, small) in event.grace_notes.iter().enumerate() {
            notes.push(small_note(sign, index, event, small, Place::InFront(place)));
        }
        notes.push(SlurNote {
            index,
            place: Place::Main,
            stem_up: event.stem_up,
            is_side_free: false,
            staff: event.staff,
            voice_side: event.side,
            starts: start_of(sign, event),
            ends: event.slur_ends.contains(&sign),
            start_head: event.slur_heads.start(sign),
            end_head: event.slur_heads.end(sign),
            left: event.left,
            right: event.right,
            low: event.low,
            high: event.high,
            fermata: event.fermata,
        });
        for (place, small) in event.small_notes.iter().enumerate() {
            notes.push(small_note(sign, index, event, small, Place::AtEnd(place)));
        }
    }
    // Slurs that start at small notes are below, but phrasing slurs only when all stems go up
    if sign.is_phrase() {
        for index in 0..notes.len() {
            if notes[index].is_side_free
                && has_stem_down(&notes[index..])
                && let Some(start) = &mut notes[index].starts
            {
                start.side = Side::Above;
            }
        }
    }
    notes
}

fn start_of(sign: Sign, event: &EventBox) -> Option<OpenSlur> {
    event
        .slur_starts
        .iter()
        .find(|slur| slur.sign == sign)
        .copied()
}

/// Whether one of the notes up to the end of the slur that starts at the first one of these has its
/// stem down
fn has_stem_down(notes: &[SlurNote]) -> bool {
    for (index, note) in notes.iter().enumerate() {
        if note.stem_up == Some(false) {
            return true;
        }
        if index > 0 && note.ends {
            return false;
        }
    }
    false
}

/// One of the small notes of this event
fn small_note(
    sign: Sign,
    index: usize,
    event: &EventBox,
    small: &SmallNote,
    place: Place,
) -> SlurNote {
    let starts = small.event.slur_starts().contains(&sign);
    let side = small.event.side(sign).or(event.side);
    SlurNote {
        index,
        place,
        stem_up: Some(event.side != Some(Side::Below)),
        is_side_free: starts && side.is_none(),
        staff: event.staff,
        voice_side: event.side,
        starts: starts.then_some(OpenSlur {
            sign,
            side: side.unwrap_or(Side::Below),
            style: small.event.curve_style(sign),
            is_hidden: false,
        }),
        ends: small.event.slur_ends().contains(&sign),
        start_head: small.slur_heads.start(sign),
        end_head: small.slur_heads.end(sign),
        left: small.room.left,
        right: small.room.right,
        low: small.room.low,
        high: small.room.high,
        fermata: None,
    }
}

/// Which note of an event it is: a small one in front of it, itself, or a small one at its end
#[derive(Clone, Copy, PartialEq)]
enum Place {
    InFront(usize),
    Main,
    AtEnd(usize),
}

#[derive(Clone)]
struct SlurNote {
    index: usize,
    place: Place,
    /// None for a rest
    stem_up: Option<bool>,
    /// Whether nothing says which side the slur that starts here is on
    is_side_free: bool,
    staff: usize,
    /// The side of its voice; None where it is the only one
    voice_side: Option<Side>,
    /// The slur that starts here; None when none does
    starts: Option<OpenSlur>,
    ends: bool,
    /// The heads that they start and end at, inside a chord
    start_head: Option<HeadSpot>,
    end_head: Option<HeadSpot>,
    left: f32,
    right: f32,
    low: f32,
    high: f32,
    fermata: Option<Fermata>,
}

impl SlurNote {
    fn is_small(&self) -> bool {
        self.place != Place::Main
    }

    /// Makes the box of this note reach a slur, and that of its event too
    fn include(&self, events: &mut [EventBox], y: f32) {
        let event = &mut events[self.index];
        event.include(y);
        match self.place {
            Place::InFront(place) => event.grace_notes[place].room.include(y),
            Place::Main => {}
            Place::AtEnd(place) => event.small_notes[place].room.include(y),
        }
    }

    fn center(&self) -> f32 {
        (self.left + self.right) / 2.0
    }

    fn edge(&self, side: Side) -> f32 {
        match side {
            Side::Above => self.high,
            Side::Below => self.low,
        }
    }
}

/// A slur that has started: which side it is on, and how it is drawn, also in the next system
#[derive(Clone, Copy)]
pub(super) struct OpenSlur {
    /// Slur, Phrase, or one with a label
    pub(super) sign: Sign,
    pub(super) side: Side,
    pub(super) style: CurveStyle,
    /// It has its room, but is not drawn
    pub(super) is_hidden: bool,
}

pub(super) struct SlurGroup<'a> {
    /// Whether to draw the longer ones, around the others
    pub(super) is_phrase: bool,
    /// Those of both kinds that come from the system before
    pub(super) open: &'a [OpenSlur],
    pub(super) end_x: f32,
}

/// One slur in a system, with the places of the notes that it starts and ends at among all notes
/// and small notes
#[derive(Clone, Copy)]
struct Span {
    slur: OpenSlur,
    /// None when it comes from the system before
    start: Option<usize>,
    /// None when it goes on in the next system
    end: Option<usize>,
}

impl Span {
    fn is_over(&self, other: &Span) -> bool {
        self.starts_before_end_of(other) && other.starts_before_end_of(self)
    }

    fn starts_before_end_of(&self, other: &Span) -> bool {
        match (self.start, other.end) {
            (Some(start), Some(end)) => start < end,
            _ => true,
        }
    }

    /// How many notes it goes over, of `count` in the system
    fn length(&self, count: usize) -> usize {
        // One more on each side where it does not end here
        let start = self.start.map_or(0, |start| start + 1);
        let end = self.end.map_or(count + 1, |end| end + 1);
        end - start
    }
}

/// Draws every slur of this kind over these events, which are those of one voice in the system,
/// and over the grace notes and breath marks between them, which `graces` has for each staff;
/// `around` has what the other voice takes too, for all slurs but those on its side, which are
/// between the two; makes the boxes reach the slurs, and returns those that go on in the next
/// system
///
/// Where some overlap, the longer ones go around the shorter ones
pub(super) fn slurs(
    canvas: &mut Canvas,
    system: &System,
    events: &mut [EventBox],
    graces: &[Vec<ChangeBox>],
    around: &[Vec<ChangeBox>],
    slurs: SlurGroup,
) -> Vec<OpenSlur> {
    let mut signs: Vec<Sign> = Vec::new();
    for sign in signs_in(events, slurs.open) {
        if sign.is_phrase() == slurs.is_phrase && !signs.contains(&sign) {
            signs.push(sign);
        }
    }
    let mut left: Vec<Span> = Vec::new();
    for sign in signs {
        left.extend(spans(sign, &slur_notes(sign, events), slurs.open));
    }
    let mut open: Vec<OpenSlur> = Vec::new();
    for span in &left {
        if span.end.is_none() {
            open.push(span.slur);
        }
    }
    if events.is_empty() {
        return open;
    }
    while !left.is_empty() {
        let mut later: Vec<Span> = Vec::new();
        // The boxes reach these only after all of them, so that none gets out of the way of the
        // one next to it
        let mut reached: Vec<(SlurNote, f32)> = Vec::new();
        let mut curves: Vec<(Vec<SlurNote>, Curve)> = Vec::new();
        for (index, span) in left.iter().enumerate() {
            let notes = slur_notes(span.slur.sign, events);
            if is_around_another(index, &left, notes.len()) {
                later.push(*span);
                continue;
            }
            let joined = &notes[span.start.unwrap_or(0)..=span.end.unwrap_or(notes.len() - 1)];
            let side = span.slur.side;
            let beside = beside(joined, in_the_way(&joined[0], side, graces, around));
            let (start, end) = slur_ends(system, events, &notes, span, slurs.end_x);
            let space = system.lines.space;
            let curve = slur(canvas, space, joined, &beside, span.slur, start, end);
            if !(system.is_trial && is_across(joined)) {
                reached.extend(reach(system.lines, joined, &curve));
                curves.push((joined.to_vec(), curve));
            }
        }
        for (note, y) in reached {
            note.include(events, y);
        }
        for (joined, curve) in &curves {
            add_room(events, joined, curve, system.lines.space);
        }
        left = later;
    }
    open
}

/// Adds what this slur takes to the room of the events nearest to each part of it, for words, for
/// dynamics that come while a note goes on, and for whatever else is between two notes
fn add_room(events: &mut [EventBox], joined: &[SlurNote], curve: &Curve, space: f32) {
    let run = curve.to_x - curve.from_x;
    let count = (run / (ROOM_STEP * space)).ceil().max(1.0) as u32;
    let mut left = curve.from_x;
    for step in 1..=count {
        let right = curve.from_x + run * step as f32 / count as f32;
        let mut room = ChangeBox {
            left,
            right,
            low: curve.y(left),
            high: curve.y(left),
        };
        room.include(curve.y(right));
        let index = nearest(joined, (left + right) / 2.0);
        events[index].room_between.push(room);
        left = right;
    }
}

/// The event that is nearest to `x`, by its index among all events
fn nearest(joined: &[SlurNote], x: f32) -> usize {
    let mut nearest = &joined[0];
    for note in joined {
        if (note.center() - x).abs() < (nearest.center() - x).abs() {
            nearest = note;
        }
    }
    nearest.index
}

/// Those that start, end or go on here, some more than once
fn signs_in(events: &[EventBox], open: &[OpenSlur]) -> Vec<Sign> {
    let mut signs: Vec<Sign> = Vec::new();
    for slur in open {
        signs.push(slur.sign);
    }
    for event in events {
        for small in &event.grace_notes {
            signs.extend(small.event.slur_starts());
        }
        for slur in &event.slur_starts {
            signs.push(slur.sign);
        }
        for small in &event.small_notes {
            signs.extend(small.event.slur_starts());
        }
    }
    signs
}

/// Where the slurs with this sign start and end, from left to right
fn spans(sign: Sign, notes: &[SlurNote], open: &[OpenSlur]) -> Vec<Span> {
    let mut spans: Vec<Span> = Vec::new();
    let mut last: Option<Span> = None;
    for &slur in open {
        if slur.sign == sign {
            last = Some(Span {
                slur,
                start: None,
                end: None,
            });
        }
    }
    for (index, note) in notes.iter().enumerate() {
        if note.ends
            && let Some(mut span) = last.take()
        {
            span.end = Some(index);
            spans.push(span);
        }
        if let Some(slur) = note.starts {
            last = Some(Span {
                slur,
                start: Some(index),
                end: None,
            });
        }
    }
    spans.extend(last);
    spans
}

/// Whether one of these goes over notes of another one that is shorter, or that starts later when
/// both are as long, so that it has to wait until the other one is drawn
fn is_around_another(index: usize, spans: &[Span], count: usize) -> bool {
    let span = &spans[index];
    for (place, other) in spans.iter().enumerate() {
        if place == index || !span.is_over(other) {
            continue;
        }
        let more = span.length(count).cmp(&other.length(count));
        let order = more
            .then(other.start.cmp(&span.start))
            .then(place.cmp(&index));
        if order.is_gt() {
            return true;
        }
    }
    false
}

/// Where this slur starts and ends; `notes` are all in the system
fn slur_ends(
    system: &System,
    events: &[EventBox],
    notes: &[SlurNote],
    span: &Span,
    end_x: f32,
) -> (SlurEnd, SlurEnd) {
    let space = system.lines.space;
    let side = span.slur.side;
    let first = span.start.unwrap_or(0);
    let start_note = span.start.map(|start| &notes[start]);
    let before_x = notes[0].left - FROM_BEFORE * space;
    let start = slur_start(start_note, &notes[first], before_x, side);
    let Some(last) = span.end else {
        let end = SlurEnd {
            x: end_x,
            edge: notes[notes.len() - 1].edge(side),
            is_at_head: false,
        };
        return (start, end);
    };
    let note = &notes[last];
    if let Some(head) = note.end_head {
        let end = SlurEnd {
            x: head.left,
            edge: head.y,
            is_at_head: true,
        };
        return match start_note {
            Some(note) if note.start_head.is_none() && !note.is_small() => {
                (start_at_head(&events[note.index], side, space), end)
            }
            _ => (start, end),
        };
    }
    let is_close =
        is_from_small_to_next(&notes[first..=last]) || is_from_head(start_note) && !note.is_small();
    let end = if is_close {
        end_at_head(&events[note.index], side, space)
    } else {
        SlurEnd {
            x: note.center(),
            edge: note.edge(side),
            is_at_head: false,
        }
    };
    (start, end)
}

/// Which of the two a slur on this side, from this event, has to stay away from
fn in_the_way<'a>(
    first: &SlurNote,
    side: Side,
    graces: &'a [Vec<ChangeBox>],
    around: &'a [Vec<ChangeBox>],
) -> &'a [Vec<ChangeBox>] {
    match first.voice_side {
        Some(own_side) if own_side != side => graces,
        _ => around,
    }
}

/// Where a slur starts or ends, and how far the note there reaches on its side
struct SlurEnd {
    x: f32,
    edge: f32,
    /// Whether it is right at one head of a chord, and `edge` is the middle of that head
    is_at_head: bool,
}

impl SlurEnd {
    /// The height of the curve there, when `toward` is 1 above the notes and -1 below them
    fn y(&self, toward: f32, space: f32) -> f32 {
        let away = if self.is_at_head {
            FROM_HEAD
        } else {
            CLEARANCE
        };
        self.edge + toward * away * space
    }
}

/// The start of the slur from this note, or of one from the system before, which starts at
/// `before_x`, as high as the `first` note here
fn slur_start(start: Option<&SlurNote>, first: &SlurNote, before_x: f32, side: Side) -> SlurEnd {
    let Some(note) = start else {
        return SlurEnd {
            x: before_x,
            edge: first.edge(side),
            is_at_head: false,
        };
    };
    match note.start_head {
        Some(head) => SlurEnd {
            x: head.right,
            edge: head.y,
            is_at_head: true,
        },
        None => SlurEnd {
            x: note.center(),
            edge: note.edge(side),
            is_at_head: false,
        },
    }
}

fn is_across(notes: &[SlurNote]) -> bool {
    notes.iter().any(|note| note.staff != notes[0].staff)
}

fn is_from_small_to_next(joined: &[SlurNote]) -> bool {
    let last = joined.len() - 1;
    !joined[last].is_small() && joined[..last].iter().all(SlurNote::is_small)
}

/// Whether the slur that starts at this note does so at one note of a chord
fn is_from_head(start: Option<&SlurNote>) -> bool {
    start.is_some_and(|note| note.start_head.is_some())
}

/// The start of a slur that ends at one note of a chord: at the head of this note, also where its
/// stem is on that side
fn start_at_head(event: &EventBox, side: Side, space: f32) -> SlurEnd {
    let x = if side == Side::Above && event.stem_up == Some(true) {
        event.right + BESIDE_STEM * space
    } else {
        event.center()
    };
    SlurEnd {
        x,
        edge: match side {
            Side::Above => event.heads_high,
            Side::Below => event.heads_low,
        },
        is_at_head: false,
    }
}

/// The end of such a slur, at the head of this note, also where its stem is on that side
fn end_at_head(event: &EventBox, side: Side, space: f32) -> SlurEnd {
    match side {
        Side::Above => SlurEnd {
            x: event.center(),
            edge: event.heads_high,
            is_at_head: false,
        },
        Side::Below if event.stem_up == Some(false) => SlurEnd {
            x: event.left - BESIDE_STEM * space,
            edge: event.heads_low,
            is_at_head: false,
        },
        Side::Below => SlurEnd {
            x: event.center(),
            edge: event.heads_low,
            is_at_head: false,
        },
    }
}

/// What the staves of these events have between them
fn beside(joined: &[SlurNote], graces: &[Vec<ChangeBox>]) -> Vec<ChangeBox> {
    let mut beside: Vec<ChangeBox> = Vec::new();
    for (staff, graces) in graces.iter().enumerate() {
        if joined.iter().any(|event| event.staff == staff) {
            beside.extend(graces);
        }
    }
    beside
}

/// Where the slur is at each of the notes it joins, with these notes
fn reach(lines: LineGroup, joined: &[SlurNote], curve: &Curve) -> Vec<(SlurNote, f32)> {
    let mut heights: Vec<(SlurNote, f32)> = Vec::new();
    for event in joined {
        let mut left = event.left;
        let mut right = event.right;
        if let Some(fermata) = event.fermata {
            let reach = fermata_reach(fermata) * lines.space;
            left = event.center() - reach;
            right = event.center() + reach;
        }
        for x in [left, event.center(), right] {
            heights.push((event.clone(), curve.y(x)));
        }
    }
    heights
}

/// One slur, from the first of these events to the last: higher in the middle when that clears
/// the events between them, and farther away from all of them when that is not enough; but one at
/// a head inside a chord stays there
fn slur(
    canvas: &mut Canvas,
    space: f32,
    events: &[SlurNote],
    graces: &[ChangeBox],
    open_slur: OpenSlur,
    start: SlurEnd,
    end: SlurEnd,
) -> Curve {
    let side = open_slur.side;
    let from_x = start.x;
    let to_x = end.x;
    let is_at_head = start.is_at_head || end.is_at_head;
    let toward = match side {
        Side::Above => 1.0,
        Side::Below => -1.0,
    };
    let from_y = start.y(toward, space);
    let to_y = end.y(toward, space);
    let run = (to_x - from_x).max(f32::EPSILON);

    // How far each place in the way is above the straight line between the ends,
    // and which part of the height the curve has there: all of it in the middle
    let mut obstacles: Vec<(f32, f32)> = Vec::new();
    for event in &events[1..events.len().max(2) - 1] {
        for x in [event.left, event.center(), event.right] {
            let t = ((x - from_x) / run).clamp(0.0, 1.0);
            let line = from_y + t * (to_y - from_y);
            let above_line = toward * (event.edge(side) - line) + CLEARANCE * space;
            obstacles.push((above_line, 4.0 * t * (1.0 - t)));
        }
    }
    for grace in graces {
        if grace.left < from_x || grace.right > to_x {
            continue;
        }
        let edge = match side {
            Side::Above => grace.high,
            Side::Below => grace.low,
        };
        for x in [grace.left, grace.right] {
            let t = (x - from_x) / run;
            let line = from_y + t * (to_y - from_y);
            let above_line = toward * (edge - line) + CLEARANCE * space;
            obstacles.push((above_line, 4.0 * t * (1.0 - t)));
        }
    }

    let (min_height, max_height) = if is_at_head {
        (MIN_HEIGHT_AT_HEAD, MAX_HEIGHT)
    } else {
        (MIN_HEIGHT, MAX_HEIGHT_OVER_NOTES)
    };
    let mut height = (min_height * space + HEIGHT_PER_SPACE * run).min(MAX_HEIGHT * space);
    for &(above_line, part) in &obstacles {
        if part > 0.0 {
            height = height.max((above_line / part).min(max_height * space));
        }
    }
    let mut lift = 0.0_f32;
    if !is_at_head {
        for &(above_line, part) in &obstacles {
            lift = lift.max(above_line - part * height);
        }
    }
    let away = toward * lift;
    let mut curve = Curve {
        from_x,
        from_y: from_y + away,
        to_x,
        to_y: to_y + away,
        height: toward * height,
    };
    curve.height *= curve.steepness();
    canvas.hide(open_slur.is_hidden);
    canvas.slur(&curve, space, open_slur.style);
    canvas.hide(false);
    curve
}
