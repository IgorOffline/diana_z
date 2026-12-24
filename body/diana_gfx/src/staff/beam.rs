//! Stems and beams for beamed groups of eighths and sixteenths

use super::canvas::Canvas;
use super::line::Lines;

/// Beamed notes are drawn as a notehead and a stem;
/// the stem leaves the head this far above or below its middle,
/// at its right edge going up and its left edge going down
pub(super) const STEM_THICKNESS: f32 = 0.12;
pub(super) const STEM_FROM_HEAD: f32 = 0.17;
/// The shortest stem of a beamed note, from its head to the outer edge of the beam
pub(super) const STEM_LENGTH: f32 = 3.5;
pub(super) const BEAM_THICKNESS: f32 = 0.5;
/// From the outer edge of one beam to the outer edge of the next one, further in
pub(super) const BEAM_DISTANCE: f32 = 0.75;
/// The most a beam rises or falls from its first note to its last
pub(super) const MAX_BEAM_SLANT: f32 = 1.0;

/// Stems for a beamed group and the beams that join them: the primary beam over every stem,
/// slanting with the first and last notes but never more than [`MAX_BEAM_SLANT`],
/// every stem at least [`STEM_LENGTH`] and reaching the middle line;
/// a second beam joins neighboring sixteenths,
/// and a lone sixteenth gets a short one pointing into the group
pub(super) fn beam_group(
    canvas: &mut Canvas,
    lines: &Lines,
    staff: f32,
    notes: &[BeamedNote],
    up: bool,
) {
    let (Some(first), Some(last)) = (notes.first(), notes.last()) else {
        return;
    };
    let space = lines.space;
    let toward = if up { 1.0 } else { -1.0 };
    let stem = STEM_THICKNESS * space;
    let reach = |note: &BeamedNote| note.stem_y + toward * STEM_LENGTH * space;
    let slant = (reach(last) - reach(first)).clamp(-MAX_BEAM_SLANT * space, MAX_BEAM_SLANT * space);
    let run = (last.stem_x - first.stem_x).max(f32::EPSILON);
    let line = |x: f32, lift: f32| reach(first) + lift + slant * (x - first.stem_x) / run;
    // Lift the whole beam until no stem is too short and every stem reaches the middle line
    let middle = staff + lines.height() / 2.0;
    let lift = notes
        .iter()
        .map(|note| {
            let at = line(note.stem_x, 0.0);
            (toward * (reach(note) - at)).max(toward * (middle - at))
        })
        .fold(0.0_f32, f32::max)
        * toward;

    for note in notes {
        let end = line(note.stem_x, lift);
        canvas.rect(
            note.stem_x,
            note.stem_y.min(end),
            stem,
            (end - note.stem_y).abs(),
        );
    }
    let band = |canvas: &mut Canvas, from_x: f32, to_x: f32, level: f32| {
        let inward = -toward * level * BEAM_DISTANCE * space;
        let edge = |x: f32| (x, line(x, lift) + inward);
        canvas.beam(edge(from_x), edge(to_x), toward * BEAM_THICKNESS * space);
    };
    band(canvas, first.stem_x, last.stem_x + stem, 0.0);

    // Each run of sixteenths shares one second beam; a run of one gets a short one,
    // pointing back at the end of the group and on into it elsewhere
    let partial = (last.stem_x - first.stem_x) / (notes.len() - 1).max(1) as f32 / 2.0;
    let mut index = 0;
    while index < notes.len() {
        if !notes[index].sixteenth {
            index += 1;
            continue;
        }
        let run_end = (index..notes.len())
            .find(|&after| !notes[after].sixteenth)
            .unwrap_or(notes.len());
        let (from, to) = (notes[index].stem_x, notes[run_end - 1].stem_x);
        if run_end - index > 1 {
            band(canvas, from, to + stem, 1.0);
        } else if run_end == notes.len() {
            band(canvas, from + stem - partial, from + stem, 1.0);
        } else {
            band(canvas, from, from + partial, 1.0);
        }
        index = run_end;
    }
}

/// A note's place in a beamed group
#[derive(Clone, Copy)]
pub(super) struct BeamRole {
    pub(super) stem_up: bool,
    /// The group ends here, so its stems and beams are drawn
    pub(super) last: bool,
}

/// Where a beamed note's stem begins, waiting for the rest of its group
#[derive(Clone, Copy)]
pub(super) struct BeamedNote {
    pub(super) stem_x: f32,
    pub(super) stem_y: f32,
    pub(super) sixteenth: bool,
}
