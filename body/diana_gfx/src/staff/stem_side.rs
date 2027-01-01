//! Which way the stems of notes go when the music does not say so for each of them

use diana_music::{Event, Side, Sign};

use super::line::{Reading, staff_position};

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
