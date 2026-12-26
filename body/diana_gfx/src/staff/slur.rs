//! Slurs: curves over or under all the notes they join

use diana_music::{Event, Fermata, Side, Sign};

use super::System;
use super::canvas::{Canvas, Curve};
use super::event_box::{ChangeBox, EventBox};
use super::line::LineGroup;
use super::outer_mark::fermata_reach;

/// All in staff spaces: how far a slur stays away from the notes
const CLEARANCE: f32 = 0.4;
/// How high it is in the middle: a bit more for every space it is long, up to MAX_HEIGHT,
/// or up to MAX_HEIGHT_OVER_NOTES when notes are in its way
const MIN_HEIGHT: f32 = 0.6;
const HEIGHT_PER_SPACE: f32 = 0.06;
const MAX_HEIGHT: f32 = 2.0;
const MAX_HEIGHT_OVER_NOTES: f32 = 3.0;
/// From its end to a stem beside it
const BESIDE_STEM: f32 = 0.2;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// The two kinds of slurs: the longer ones are around the others
#[derive(Clone, Copy, PartialEq)]
pub(super) enum SlurKind {
    Slur,
    Phrase,
}

impl SlurKind {
    pub(super) fn sign(self) -> Sign {
        match self {
            SlurKind::Slur => Sign::Slur,
            SlurKind::Phrase => Sign::Phrase,
        }
    }

    pub(super) fn starts(self, event: &Event) -> bool {
        match self {
            SlurKind::Slur => event.starts_slur(),
            SlurKind::Phrase => event.starts_phrase(),
        }
    }

    pub(super) fn ends(self, event: &Event) -> bool {
        match self {
            SlurKind::Slur => event.ends_slur(),
            SlurKind::Phrase => event.ends_phrase(),
        }
    }

    /// The side of the one that starts at this event of the system
    fn side_at(self, event: &EventBox) -> Option<Side> {
        match self {
            SlurKind::Slur => event.slur,
            SlurKind::Phrase => event.phrase,
        }
    }

    fn ends_at(self, event: &EventBox) -> bool {
        match self {
            SlurKind::Slur => event.ends_slur,
            SlurKind::Phrase => event.ends_phrase,
        }
    }

    /// The notes that slurs of this kind go over, from left to right, with the small ones at the
    /// end of each event
    fn notes(self, events: &[EventBox]) -> Vec<SlurNote> {
        let mut notes: Vec<SlurNote> = Vec::new();
        for (index, event) in events.iter().enumerate() {
            notes.push(SlurNote {
                index,
                is_small: false,
                staff: event.staff,
                voice_side: event.side,
                starts: self.side_at(event),
                ends: self.ends_at(event),
                left: event.left,
                right: event.right,
                low: event.low,
                high: event.high,
                fermata: event.fermata,
            });
            for small in &event.small_notes {
                let starts = self == SlurKind::Slur && small.starts_slur;
                notes.push(SlurNote {
                    index,
                    is_small: true,
                    staff: event.staff,
                    voice_side: event.side,
                    starts: starts.then_some(event.side.unwrap_or(Side::Below)),
                    ends: self == SlurKind::Slur && small.ends_slur,
                    left: small.room.left,
                    right: small.room.right,
                    low: small.room.low,
                    high: small.room.high,
                    fermata: None,
                });
            }
        }
        notes
    }
}

/// An event, or one of the small notes at its end
#[derive(Clone)]
struct SlurNote {
    /// The place of the event in the system
    index: usize,
    is_small: bool,
    staff: usize,
    /// The side of its voice; None where it is the only one
    voice_side: Option<Side>,
    /// The side of the slur that starts here; None when none does
    starts: Option<Side>,
    ends: bool,
    left: f32,
    right: f32,
    low: f32,
    high: f32,
    fermata: Option<Fermata>,
}

impl SlurNote {
    fn center(&self) -> f32 {
        (self.left + self.right) / 2.0
    }

    /// How far it reaches on that side
    fn edge(&self, side: Side) -> f32 {
        match side {
            Side::Above => self.high,
            Side::Below => self.low,
        }
    }
}

/// Which slurs of a system are drawn
pub(super) struct SlurGroup {
    pub(super) kind: SlurKind,
    /// The one that comes from the system before
    pub(super) open: Option<Side>,
    /// Where the system ends
    pub(super) end_x: f32,
}

/// Draws every slur of this kind over these events, which are those of one voice in the system,
/// and over the grace notes and breath marks between them, which `graces` has for each staff;
/// `around` has what the other voice takes too, for all slurs but those on its side, which are
/// between the two; makes the boxes reach the slurs, and returns the one that goes on in the next
/// system
pub(super) fn slurs(
    canvas: &mut Canvas,
    system: &System,
    events: &mut [EventBox],
    graces: &[Vec<ChangeBox>],
    around: &[Vec<ChangeBox>],
    slurs: SlurGroup,
) -> Option<Side> {
    if events.is_empty() {
        return slurs.open;
    }
    let kind = slurs.kind;
    let lines = system.lines;
    let mut open = slurs.open;
    // The boxes reach them only at the end, so that no slur gets out of the way of another
    let mut reached: Vec<(usize, f32)> = Vec::new();
    let notes = kind.notes(events);
    let mut first = 0;
    let mut from_x = notes[0].left - FROM_BEFORE * lines.space;
    for (index, note) in notes.iter().enumerate() {
        if let Some(side) = open
            && note.ends
        {
            let joined = &notes[first..=index];
            let end = if is_from_small_to_next(joined) {
                end_at_head(&events[note.index], side, lines.space)
            } else {
                SlurEnd {
                    x: note.center(),
                    edge: note.edge(side),
                }
            };
            let curve = slur(
                canvas,
                lines.space,
                joined,
                &beside(joined, in_the_way(&joined[0], side, graces, around)),
                side,
                from_x,
                end,
            );
            // How far the staves are apart does not depend on what goes from one to another
            if !(system.is_trial && is_across(joined)) {
                reached.extend(reach(lines, joined, &curve));
            }
            open = None;
        }
        if note.starts.is_some() {
            open = note.starts;
            first = index;
            from_x = note.center();
        }
    }
    if let Some(side) = open {
        let joined = &notes[first..];
        let graces = beside(joined, in_the_way(&joined[0], side, graces, around));
        let curve = slur(
            canvas,
            lines.space,
            joined,
            &graces,
            side,
            from_x,
            SlurEnd {
                x: slurs.end_x,
                edge: joined[joined.len() - 1].edge(side),
            },
        );
        if !(system.is_trial && is_across(joined)) {
            reached.extend(reach(lines, joined, &curve));
        }
    }
    for (index, y) in reached {
        events[index].include(y);
    }
    open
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

/// Where a slur ends, and how far the note there reaches on its side
struct SlurEnd {
    x: f32,
    edge: f32,
}

/// Whether some of these notes are on another staff than the others
fn is_across(notes: &[SlurNote]) -> bool {
    notes.iter().any(|note| note.staff != notes[0].staff)
}

/// Whether a slur over these goes from a small note to the note right after it
fn is_from_small_to_next(joined: &[SlurNote]) -> bool {
    let last = &joined[joined.len() - 1];
    joined[0].is_small && !last.is_small && joined[0].index + 1 == last.index
}

/// The end of such a slur, at the head of this note, also where its stem is on that side
fn end_at_head(event: &EventBox, side: Side, space: f32) -> SlurEnd {
    match side {
        Side::Above => SlurEnd {
            x: event.center(),
            edge: event.heads_high,
        },
        // A stem that goes down starts at the left edge of its head
        Side::Below if event.stem_up == Some(false) => SlurEnd {
            x: event.left - BESIDE_STEM * space,
            edge: event.heads_low,
        },
        Side::Below => SlurEnd {
            x: event.center(),
            edge: event.heads_low,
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

/// Where the slur is at each of the notes it joins, with the indices of their events
fn reach(lines: LineGroup, joined: &[SlurNote], curve: &Curve) -> Vec<(usize, f32)> {
    let mut heights: Vec<(usize, f32)> = Vec::new();
    for event in joined {
        let mut left = event.left;
        let mut right = event.right;
        if let Some(fermata) = event.fermata {
            // The slur has to be under all of it
            let reach = fermata_reach(fermata) * lines.space;
            left = event.center() - reach;
            right = event.center() + reach;
        }
        for x in [left, event.center(), right] {
            heights.push((event.index, curve.y(x)));
        }
    }
    heights
}

/// One slur, from the first of these events to the last: higher in the middle when that clears
/// the events between them, and farther away from all of them when that is not enough
fn slur(
    canvas: &mut Canvas,
    space: f32,
    events: &[SlurNote],
    graces: &[ChangeBox],
    side: Side,
    from_x: f32,
    end: SlurEnd,
) -> Curve {
    let to_x = end.x;
    let toward = match side {
        Side::Above => 1.0,
        Side::Below => -1.0,
    };
    let from_y = events[0].edge(side) + toward * CLEARANCE * space;
    let to_y = end.edge + toward * CLEARANCE * space;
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

    let mut height = (MIN_HEIGHT * space + HEIGHT_PER_SPACE * run).min(MAX_HEIGHT * space);
    for &(above_line, part) in &obstacles {
        if part > 0.0 {
            height = height.max((above_line / part).min(MAX_HEIGHT_OVER_NOTES * space));
        }
    }
    let mut lift = 0.0_f32;
    for &(above_line, part) in &obstacles {
        lift = lift.max(above_line - part * height);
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
    canvas.slur(&curve, space);
    curve
}
