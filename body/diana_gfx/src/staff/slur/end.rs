//! Where each slur starts and ends: at a head, a stem or beside it, and clear of what is in the way

use diana_music::Side;

use crate::staff::System;
use crate::staff::canvas::Curve;
use crate::staff::event_box::{ChangeBox, EventBox};
use crate::staff::line::LineGroup;
use crate::staff::outer_mark::fermata_reach;

use super::{BESIDE_STEM, CLEARANCE, FROM_BEFORE, FROM_HEAD, SlurNote, Span};

/// How much farther from its note than usual a slur can start or end when the music says so, in
/// staff spaces
const MOST_FARTHER: f32 = 4.0;

/// Where this slur starts and ends; `notes` are all in the system
pub(super) fn slur_ends(
    system: &System,
    events: &[EventBox],
    notes: &[SlurNote],
    span: &Span,
    end_x: f32,
) -> (SlurEnd, SlurEnd) {
    let (start, end) = usual_ends(system, events, notes, span, end_x);
    let Some((left, right)) = span.slur.ink.ends else {
        return (start, end);
    };
    let staff = notes[span.start.unwrap_or(0)].staff;
    let middle = system.staves[staff] + system.lines_of(staff).height() / 2.0;
    let space = system.lines.space;
    let toward = match span.slur.side {
        Side::Above => 1.0,
        Side::Below => -1.0,
    };
    (
        start.moved_to(middle + left as f32 / 100.0 * space, toward, space),
        end.moved_to(middle + right as f32 / 100.0 * space, toward, space),
    )
}

/// The same for a slur whose notes say where it is
fn usual_ends(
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
pub(super) fn in_the_way<'a>(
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
pub(super) struct SlurEnd {
    pub(super) x: f32,
    edge: f32,
    /// Whether it is right at one head of a chord, and `edge` is the middle of that head
    pub(super) is_at_head: bool,
}

impl SlurEnd {
    /// The height of the curve there, when `toward` is 1 above the notes and -1 below them
    pub(super) fn y(&self, toward: f32, space: f32) -> f32 {
        let away = if self.is_at_head {
            FROM_HEAD
        } else {
            CLEARANCE
        };
        self.edge + toward * away * space
    }

    /// As near to this height as it can be: not nearer to its note than usual, and not much farther
    /// away
    fn moved_to(self, y: f32, toward: f32, space: f32) -> SlurEnd {
        let farther = toward * (y - self.y(toward, space));
        SlurEnd {
            edge: self.edge + toward * farther.clamp(0.0, MOST_FARTHER * space),
            ..self
        }
    }
}

/// The start of the slur from this note, or of one from the system before, which starts at
/// `before_x`, as high as the `first` note here
pub(super) fn slur_start(
    start: Option<&SlurNote>,
    first: &SlurNote,
    before_x: f32,
    side: Side,
) -> SlurEnd {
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

pub(super) fn is_across(notes: &[SlurNote]) -> bool {
    notes.iter().any(|note| note.staff != notes[0].staff)
}

pub(super) fn is_from_small_to_next(joined: &[SlurNote]) -> bool {
    let last = joined.len() - 1;
    !joined[last].is_small() && joined[..last].iter().all(SlurNote::is_small)
}

/// Whether the slur that starts at this note does so at one note of a chord
pub(super) fn is_from_head(start: Option<&SlurNote>) -> bool {
    start.is_some_and(|note| note.start_head.is_some())
}

/// The start of a slur that ends at one note of a chord: at the head of this note, also where its
/// stem is on that side
pub(super) fn start_at_head(event: &EventBox, side: Side, space: f32) -> SlurEnd {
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
pub(super) fn end_at_head(event: &EventBox, side: Side, space: f32) -> SlurEnd {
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
pub(super) fn beside(joined: &[SlurNote], graces: &[Vec<ChangeBox>]) -> Vec<ChangeBox> {
    let mut beside: Vec<ChangeBox> = Vec::new();
    for (staff, graces) in graces.iter().enumerate() {
        if joined.iter().any(|event| event.staff == staff) {
            beside.extend(graces);
        }
    }
    beside
}

pub(super) fn reach(lines: LineGroup, joined: &[SlurNote], curve: &Curve) -> Vec<(SlurNote, f32)> {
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
