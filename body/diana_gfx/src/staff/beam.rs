//! Stems and beams for beamed groups of eighths and sixteenths

use super::canvas::Canvas;
use super::line::Lines;

/// Beamed notes are drawn as a notehead and a stem of their own, this thick in staff spaces
pub(super) const STEM_THICKNESS: f32 = 0.12;
/// How far above or below the middle of its head the stem starts,
/// at the head's right edge going up and its left edge going down
pub(super) const STEM_FROM_HEAD: f32 = 0.17;
/// The shortest stem of a beamed note, from its head to the outer edge of the beam,
/// and the usual one of a chord, from the head nearest its end
pub(super) const STEM_LENGTH: f32 = 3.5;
const BEAM_THICKNESS: f32 = 0.5;
/// From the outer edge of one beam to the outer edge of the next one, farther in
const BEAM_DISTANCE: f32 = 0.75;
/// The most a beam rises or falls from its first note to its last
const MAX_BEAM_SLANT: f32 = 1.0;

/// Stems for a beamed group and the beams that join them: the primary beam over every stem,
/// slanting with the first and last notes but never more than [`MAX_BEAM_SLANT`],
/// every stem at least [`STEM_LENGTH`] and reaching the middle line;
/// a second beam joins neighboring sixteenths,
/// and a lone sixteenth gets a short one, on the side that its role says;
/// returns the height each stem ends at
pub(super) fn beam_group(
    canvas: &mut Canvas,
    lines: Lines,
    staff: f32,
    notes: &[BeamedNote],
    up: bool,
) -> Vec<f32> {
    let mut ends: Vec<f32> = Vec::new();
    if notes.is_empty() {
        return ends;
    }
    let first = notes[0];
    let last = notes[notes.len() - 1];
    let stem = STEM_THICKNESS * lines.space;
    let middle = staff + lines.height() / 2.0;
    let beam = Beam::over(notes, up, lines.space, middle);

    for note in notes {
        let end = beam.y(note.stem_x);
        canvas.rect(
            note.stem_x,
            note.from_y.min(end),
            stem,
            (end - note.from_y).abs(),
        );
        ends.push(end);
    }
    beam.draw(canvas, first.stem_x, last.stem_x + stem, 0.0);

    // Each run of sixteenths shares one second beam, and a run of one gets a short one
    let partial = (last.stem_x - first.stem_x) / (notes.len() - 1).max(1) as f32 / 2.0;
    let mut index = 0;
    while index < notes.len() {
        if !notes[index].sixteenth {
            index += 1;
            continue;
        }
        let mut run_end = index;
        while run_end < notes.len() && notes[run_end].sixteenth {
            run_end += 1;
        }
        let from = notes[index].stem_x;
        let to = notes[run_end - 1].stem_x;
        if run_end - index > 1 {
            beam.draw(canvas, from, to + stem, 1.0);
        } else if notes[index].points_back {
            beam.draw(canvas, from + stem - partial, from + stem, 1.0);
        } else {
            beam.draw(canvas, from, from + partial, 1.0);
        }
        index = run_end;
    }
    ends
}

/// The slanting line that the stems of a group end on, which is the outer edge of its first beam
struct Beam {
    /// 1 when the stems go up, and -1 when they go down
    toward: f32,
    space: f32,
    start_x: f32,
    start_y: f32,
    lift: f32,
    /// How much it rises or falls over `run`, from the first stem to the last
    slant: f32,
    run: f32,
}

impl Beam {
    fn over(notes: &[BeamedNote], up: bool, space: f32, middle: f32) -> Beam {
        let first = notes[0];
        let last = notes[notes.len() - 1];
        let toward = if up { 1.0 } else { -1.0 };
        let stem_length = toward * STEM_LENGTH * space;
        let start_y = first.stem_y + stem_length;
        let rise = last.stem_y + stem_length - start_y;
        let mut beam = Beam {
            toward,
            space,
            start_x: first.stem_x,
            start_y,
            lift: 0.0,
            slant: rise.clamp(-MAX_BEAM_SLANT * space, MAX_BEAM_SLANT * space),
            run: (last.stem_x - first.stem_x).max(f32::EPSILON),
        };
        // Lift the whole beam until no stem is too short and every stem reaches the middle line
        let mut lift = 0.0_f32;
        for note in notes {
            let end = beam.y(note.stem_x);
            lift = lift
                .max(toward * (note.stem_y + stem_length - end))
                .max(toward * (middle - end));
        }
        beam.lift = lift * toward;
        beam
    }

    fn y(&self, x: f32) -> f32 {
        self.start_y + self.lift + self.slant * (x - self.start_x) / self.run
    }

    /// Level 0 is the beam at the ends of the stems, and level 1 the next one farther in
    fn draw(&self, canvas: &mut Canvas, from_x: f32, to_x: f32, level: f32) {
        let inward = -self.toward * level * BEAM_DISTANCE * self.space;
        canvas.beam(
            from_x,
            self.y(from_x) + inward,
            to_x,
            self.y(to_x) + inward,
            self.toward * BEAM_THICKNESS * self.space,
        );
    }
}

/// A note's place in a beamed group
#[derive(Clone, Copy)]
pub(super) struct BeamRole {
    pub(super) stem_up: bool,
    /// The group begins here
    pub(super) first: bool,
    /// The group ends here, so its stems and beams are drawn
    pub(super) last: bool,
    /// The short second beam of a lone sixteenth is before its stem, not after it
    pub(super) points_back: bool,
}

/// Where the stem of a beamed note or chord begins, waiting for the rest of its group
#[derive(Clone, Copy)]
pub(super) struct BeamedNote {
    pub(super) stem_x: f32,
    /// At the head farthest from the beam, where the stem begins
    pub(super) from_y: f32,
    /// At the head nearest to the beam, which is the same one unless it is a chord
    pub(super) stem_y: f32,
    pub(super) sixteenth: bool,
    /// See [`BeamRole::points_back`]
    pub(super) points_back: bool,
    /// The index of its box in the part, which reaches the end of the stem once the beam is drawn
    pub(super) event_box: usize,
}
