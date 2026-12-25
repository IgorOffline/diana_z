//! Slurs: curves over or under all the notes they join

use super::canvas::{Canvas, Curve};
use super::event_box::EventBox;
use super::fermata::FERMATA_REACH;
use super::line::Lines;
use super::placed::Side;

/// All in staff spaces: how far a slur stays away from the notes
const CLEARANCE: f32 = 0.4;
/// How high it is in the middle: a bit more for every space it is long, up to MAX_HEIGHT,
/// or up to MAX_HEIGHT_OVER_NOTES when notes are in its way
const MIN_HEIGHT: f32 = 0.6;
const HEIGHT_PER_SPACE: f32 = 0.06;
const MAX_HEIGHT: f32 = 2.0;
const MAX_HEIGHT_OVER_NOTES: f32 = 3.0;
/// How far it reaches out in front of the first note, when it comes from the system before
const FROM_BEFORE: f32 = 1.2;

/// Draws every slur over these events, which are those of one system;
/// `open` is the slur that comes from the system before, and `end_x` is where the system ends;
/// makes the boxes reach the slurs, and returns the one that goes on in the next system
pub(super) fn slurs(
    canvas: &mut Canvas,
    lines: Lines,
    events: &mut [EventBox],
    open: Option<Side>,
    end_x: f32,
) -> Option<Side> {
    if events.is_empty() {
        return open;
    }
    let mut open = open;
    // The boxes reach them only at the end, so that no slur gets out of the way of another
    let mut reached: Vec<(usize, f32)> = Vec::new();
    let mut first = 0;
    let mut from_x = events[0].left - FROM_BEFORE * lines.space;
    for (index, event) in events.iter().enumerate() {
        if let Some(side) = open
            && event.ends_slur
        {
            let joined = &events[first..=index];
            let curve = slur(canvas, lines.space, joined, side, from_x, event.center());
            reached.extend(reach(lines, joined, first, &curve));
            open = None;
        }
        if event.slur.is_some() {
            open = event.slur;
            first = index;
            from_x = event.center();
        }
    }
    if let Some(side) = open {
        let joined = &events[first..];
        let curve = slur(canvas, lines.space, joined, side, from_x, end_x);
        reached.extend(reach(lines, joined, first, &curve));
    }
    for (index, y) in reached {
        events[index].include(y);
    }
    open
}

/// Where the slur is at each of the events it joins, with their indexes, which start at `first`
fn reach(lines: Lines, joined: &[EventBox], first: usize, curve: &Curve) -> Vec<(usize, f32)> {
    let mut heights: Vec<(usize, f32)> = Vec::new();
    for (index, event) in joined.iter().enumerate() {
        let mut left = event.left;
        let mut right = event.right;
        if event.has_fermata {
            // The slur has to be under all of it
            left = event.center() - FERMATA_REACH * lines.space;
            right = event.center() + FERMATA_REACH * lines.space;
        }
        for x in [left, event.center(), right] {
            heights.push((first + index, curve.y(x)));
        }
    }
    heights
}

/// One slur, from the first of these events to the last: higher in the middle when that clears
/// the events between them, and farther away from all of them when that is not enough
fn slur(
    canvas: &mut Canvas,
    space: f32,
    events: &[EventBox],
    side: Side,
    from_x: f32,
    to_x: f32,
) -> Curve {
    let toward = match side {
        Side::Above => 1.0,
        Side::Below => -1.0,
    };
    let from_y = edge(&events[0], side) + toward * CLEARANCE * space;
    let to_y = edge(&events[events.len() - 1], side) + toward * CLEARANCE * space;
    let run = (to_x - from_x).max(f32::EPSILON);

    // How far each place in the way is above the straight line between the ends,
    // and which part of the height the curve has there: all of it in the middle
    let mut obstacles: Vec<(f32, f32)> = Vec::new();
    for event in &events[1..events.len().max(2) - 1] {
        for x in [event.left, event.center(), event.right] {
            let t = ((x - from_x) / run).clamp(0.0, 1.0);
            let line = from_y + t * (to_y - from_y);
            let above_line = toward * (edge(event, side) - line) + CLEARANCE * space;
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
    let curve = Curve {
        from_x,
        from_y: from_y + away,
        to_x,
        to_y: to_y + away,
        height: toward * height,
    };
    canvas.slur(&curve, space);
    curve
}

/// How far the event reaches on that side
fn edge(event: &EventBox, side: Side) -> f32 {
    match side {
        Side::Above => event.high,
        Side::Below => event.low,
    }
}
