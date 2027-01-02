//! Stems and beams for beamed groups of eighths and shorter notes

use super::ink::Ink;
use diana_music::{BeamPlace, Duration, Event};

use super::canvas::Canvas;
use super::line::LineGroup;

/// Beamed notes are drawn as a notehead and a stem of their own, this thick in staff spaces
pub(super) const STEM_THICKNESS: f32 = 0.12;
/// How far above or below the middle of its head the stem starts,
/// at the head's right edge going up and its left edge going down
pub(super) const STEM_FROM_HEAD: f32 = 0.17;
/// How long a stem is with up to two beams or flags, see [`stem_length`]
pub(super) const STEM_LENGTH: f32 = 3.5;
/// From one of two stems to the other
const DOUBLE_STEM: f32 = 0.5;
const BEAM_THICKNESS: f32 = 0.5;
/// From the outer edge of one beam to the outer edge of the next one, farther in
const BEAM_DISTANCE: f32 = 0.75;
/// Between a rest and the beams over it
const REST_CLEARANCE: f32 = 0.3;
/// From the middle of the nearest head to the lines of a tremolo, at least
pub(super) const TREMOLO_FROM_HEAD: f32 = 0.8;
const TREMOLO_GAP: f32 = 0.2;
/// Between a stem or head and the beams of a tremolo that do not touch it
const TREMOLO_BEAM_GAP: f32 = 0.6;
/// From the middle of the head of a whole note to the nearest beam of its tremolo, at least
const BEAM_FROM_WHOLE_NOTE: f32 = 1.2;
/// From the middle of the nearest head to the innermost beam, at least
const BEAM_FROM_HEAD: f32 = 0.8;
/// Between a stem that goes up and the next one under the same beam when that goes down: they would
/// be this much nearer to each other than others, as both are between the two heads
const ROOM_WHERE_STEMS_TURN: f32 = 1.2;
/// How much longer a stem with a flag is when it has a tremolo
const FLAG_ROOM: f32 = 0.75;
/// From the nearest head to the innermost beam where the music says how long stems are, at least;
/// for one beam and for two
const FREE_STEMS: [f32; 2] = [2.0, 1.5];
/// As many as the shortest note has
const MOST_BEAMS: usize = 8;
/// How many beams or flags have room on a stem of [`STEM_LENGTH`]
const BEAMS_ON_STEM: u32 = 2;
/// The most a beam rises or falls from its first note to its last
const MAX_BEAM_SLANT: f32 = 1.0;
const MAX_SLANT_BETWEEN_STAVES: f32 = 2.0;
const MAX_SLANT_THROUGH_NOTES: f32 = 11.0;
/// How long the stems of a beam through its notes are, if they can be
const STEM_TO_STEEP_BEAM: f32 = 3.0;
/// How much more it matters when such a stem is too short than when it is too long
const SHORT_STEM_WEIGHT: f32 = 4.0;
/// How many times the line of such a beam is moved nearer to the best one
const BEAM_STEPS: u32 = 20;

/// How much longer a stem is to have room for so many beams or flags: none up to a sixteenth's two,
/// and then as much for each as the beams are apart; in staff spaces
pub(super) fn extra_stem(beams: u32) -> f32 {
    beams.saturating_sub(BEAMS_ON_STEM) as f32 * BEAM_DISTANCE
}

/// The shortest stem of a beamed note, from the head nearest its end to the outer edge of the beam;
/// longer when so many lines of a tremolo need more room; in staff spaces
pub(super) fn stem_length(beams: u32, tremolo_lines: u32) -> f32 {
    let length = STEM_LENGTH + extra_stem(beams);
    if tremolo_lines == 0 {
        return length;
    }
    length.max(TREMOLO_FROM_HEAD + tremolo_lines as f32 * BEAM_DISTANCE + tremolo_from_end(beams))
}

/// The usual stem of a note or chord without a beam: its flags, if it has any, hang down beside it,
/// so a tremolo needs even more room; in staff spaces
pub(super) fn own_stem_length(flags: u32, tremolo_lines: u32) -> f32 {
    let length = stem_length(flags, tremolo_lines);
    if flags > 0 && tremolo_lines > 0 {
        length + FLAG_ROOM
    } else {
        length
    }
}

pub(super) fn stem_scale(event: &Event) -> f32 {
    event.stem_length() as f32 / 100.0
}

/// How much of the end of a stem its beams or flags and the gap after them take, so that a tremolo
/// stays clear of them
pub(super) fn tremolo_from_end(beams: u32) -> f32 {
    beams as f32 * BEAM_DISTANCE + TREMOLO_GAP
}

#[derive(Clone, Copy)]
pub(super) struct BeamSize {
    /// How long a staff space is for its beams and the lengths of its stems
    pub(super) space: f32,
    /// The same for how thick its stems are, which stays as on other staves on a smaller staff
    pub(super) stem_space: f32,
}

impl BeamSize {
    /// One with everything in the same spaces
    pub(super) fn all(space: f32) -> BeamSize {
        BeamSize {
            space,
            stem_space: space,
        }
    }

    /// That of notes as large as others on these lines
    pub(super) fn on(lines: LineGroup) -> BeamSize {
        BeamSize {
            space: lines.scale * lines.space,
            stem_space: lines.space,
        }
    }

    fn stem(self) -> f32 {
        STEM_THICKNESS * self.stem_space
    }
}

/// Stems for a beamed group and the beams that join them: the primary beam over every stem,
/// slanting with the first and last notes but never more than [`MAX_BEAM_SLANT`],
/// every stem at least [`stem_length`] and reaching the middle line, which is at `middle`;
/// where the stems go both ways, the beams are between the notes instead, or through them;
/// a second beam joins neighboring sixteenths, a third one thirty-seconds and so on,
/// and a note whose neighbors have fewer gets short ones, on the side that its role says;
/// at a cut the beams that go on there reach up to it;
/// `fixed` is where the middle of the first beam is at its two ends, when the music says so;
/// returns the height each stem ends at
pub(super) fn beam_group(
    canvas: &mut Canvas,
    size: BeamSize,
    middle: f32,
    notes: &[BeamedNote],
    cuts: BeamCutPair,
    fixed: Option<(f32, f32)>,
) -> Vec<f32> {
    let mut ends: Vec<f32> = Vec::new();
    if notes.is_empty() {
        return ends;
    }
    let notes = &with_most_beams(notes);
    let first = notes[0];
    let last = notes[notes.len() - 1];
    let stem = size.stem();
    let mut goes_both_ways = false;
    for note in notes.iter().filter(|note| !note.is_rest) {
        goes_both_ways |= note.stem_up != played_ends(notes).0.stem_up;
    }
    let from = cuts.before.map_or(first.stem_x, |cut| cut.x);
    let to = cuts.after.map_or(last.stem_x + stem, |cut| cut.x);
    let beam = if let Some(ends) = fixed {
        let goes_up = goes_both_ways || played_ends(notes).0.stem_up;
        Beam::fixed(goes_up, size, (from, to), ends)
    } else if goes_both_ways {
        Beam::between(notes, size)
    } else {
        Beam::over(notes, size, middle)
    };

    for note in notes {
        let end = beam.stem_end(note);
        ends.push(end);
        if !note.has_stem || note.omits_stem {
            continue;
        }
        canvas.dip(note.stem_ink);
        draw_stem(canvas, note, end, size.stem_space);
    }
    // The beams of notes that can be seen are whole, but the first stem has its beams with it when
    // only that is hidden
    let hides_first = match notes.iter().find(|note| !note.is_rest) {
        Some(note) => note.stem_ink.is_hidden && !note.is_hidden,
        None => false,
    };
    let hides_all = notes.iter().any(|note| note.is_hidden)
        && notes.iter().all(|note| note.is_hidden || note.is_rest);
    canvas.dip(first.beam_ink.hidden_if(hides_first || hides_all));
    if first.joined_beams < first.beams {
        tremolo_beams(canvas, &beam, first, last, cuts);
        canvas.hide(false);
        return ends;
    }
    beam.draw(canvas, from, to, 0);

    for level in 1..Duration::TwoHundredFiftySixth.beams() {
        inner_beams(canvas, &beam, notes, level, cuts);
    }
    canvas.hide(false);
    ends
}

/// The same notes, where a stem whose length the music says is as long as that of the one with the
/// most beams on its side
fn with_most_beams(notes: &[BeamedNote]) -> Vec<BeamedNote> {
    let mut all = notes.to_vec();
    for note in &mut all {
        let Some(asked) = &mut note.asked_stem else {
            continue;
        };
        for other in notes {
            if other.stem_up == note.stem_up && !other.is_rest {
                asked.beams = asked.beams.max(other.beams);
            }
        }
    }
    all
}

/// The stem of this note up to `end`, or its two stems side by side
pub(super) fn draw_stem(canvas: &mut Canvas, note: &BeamedNote, end: f32, space: f32) {
    let low = note.from_y.min(end);
    let height = (end - note.from_y).abs();
    let thickness = STEM_THICKNESS * space;
    if !note.is_double {
        canvas.rect(note.stem_x, low, thickness, height);
        return;
    }
    let aside = DOUBLE_STEM / 2.0 * space;
    canvas.rect(note.stem_x - aside, low, thickness, height);
    canvas.rect(note.stem_x + aside, low, thickness, height);
}

/// The beams of a tremolo between two notes: those that do not join the stems leave a gap there
fn tremolo_beams(
    canvas: &mut Canvas,
    beam: &Beam,
    first: BeamedNote,
    last: BeamedNote,
    cuts: BeamCutPair,
) {
    let stem = beam.size.stem();
    let from = cuts.before.map_or(first.stem_x, |cut| cut.x);
    let to = cuts.after.map_or(last.stem_x + stem, |cut| cut.x);
    let gap = match first.beam_gap {
        // A whole note has no stem, and half of it is enough beside its head
        Some(gap) if !first.has_stem && !first.omits_stem => gap / 2.0 * beam.size.space,
        Some(gap) => gap * beam.size.space,
        None => (TREMOLO_BEAM_GAP * beam.size.space).min((to - from) / 4.0),
    };
    let gap_before = if cuts.before.is_some() { 0.0 } else { gap };
    let gap_after = if cuts.after.is_some() { 0.0 } else { gap };
    for level in 0..first.beams {
        if level < first.joined_beams {
            beam.draw(canvas, from, to, level);
        } else {
            // Gaps that are too wide for their stems leave a short beam between them
            let start = from + gap_before;
            let end = to - gap_after;
            beam.draw(canvas, start.min(end), start.max(end), level);
        }
    }
}

/// The beams of one level, see [`Beam::draw`]: each run of notes with more beams than `level`
/// shares one, unless fewer go on inside of it, and a run of a single note gets a short one;
/// rests as short as that are part of a run, but at its ends only when it goes on to the end of the
/// group with them
fn inner_beams(
    canvas: &mut Canvas,
    beam: &Beam,
    notes: &[BeamedNote],
    level: u32,
    cuts: BeamCutPair,
) {
    let stem = beam.size.stem();
    let first_x = cuts.before.map_or(notes[0].stem_x, |cut| cut.x);
    let last_x = cuts
        .after
        .map_or(notes[notes.len() - 1].stem_x, |cut| cut.x);
    let gaps = notes.len() - 1 + cuts.count();
    let short = (last_x - first_x) / gaps.max(1) as f32 / 2.0;
    let mut index = 0;
    while index < notes.len() {
        if notes[index].beams <= level {
            index += 1;
            continue;
        }
        let mut run_end = index + 1;
        while run_end < notes.len()
            && notes[run_end].beams > level
            && notes[run_end - 1].place.most_after > level
        {
            run_end += 1;
        }
        let next = run_end;
        let before = cuts.before.filter(|cut| index == 0 && cut.beams > level);
        let after = cuts
            .after
            .filter(|cut| run_end == notes.len() && cut.beams > level);
        let is_only_rests = notes[index..run_end].iter().all(|note| note.is_rest);
        let keeps_first = before.is_some() || index == 0 && !is_only_rests;
        let keeps_last = after.is_some() || run_end == notes.len() && !is_only_rests;
        while index < run_end && notes[index].is_rest && !keeps_first {
            index += 1;
        }
        while index < run_end && notes[run_end - 1].is_rest && !keeps_last {
            run_end -= 1;
        }
        if index == run_end {
            index = next;
            continue;
        }
        let from = before.map_or(notes[index].stem_x, |cut| cut.x);
        let to = after.map_or(notes[run_end - 1].stem_x + stem, |cut| cut.x);
        if run_end - index > 1 || before.is_some() || after.is_some() {
            beam.draw(canvas, from, to, level);
        } else if notes[index].place.points_back {
            beam.draw(canvas, from + stem - short, from + stem, level);
        } else {
            beam.draw(canvas, from, from + short, level);
        }
        index = next;
    }
}

/// The first and the last note, which say how the beam goes; rests only when there are no others
fn played_ends(notes: &[BeamedNote]) -> (BeamedNote, BeamedNote) {
    let first = notes.iter().find(|note| !note.is_rest);
    let last = notes.iter().rfind(|note| !note.is_rest);
    (
        *first.unwrap_or(&notes[0]),
        *last.unwrap_or(&notes[notes.len() - 1]),
    )
}

/// The slanting line that the stems of a group end on, which is the outer edge of its first beam
struct Beam {
    /// 1 when the stems go up, and -1 when they go down
    toward: f32,
    size: BeamSize,
    start_x: f32,
    start_y: f32,
    lift: f32,
    /// How much it rises or falls over `run`, from the first stem to the last; it goes on like that
    /// to a rest before or after them
    slant: f32,
    run: f32,
}

impl Beam {
    /// One that goes from one of these places to the other, whatever its notes are
    fn fixed(
        goes_up: bool,
        size: BeamSize,
        (from, to): (f32, f32),
        (left, right): (f32, f32),
    ) -> Beam {
        let toward = if goes_up { 1.0 } else { -1.0 };
        Beam {
            toward,
            size,
            start_x: from,
            start_y: left + toward * BEAM_THICKNESS / 2.0 * size.space,
            lift: 0.0,
            slant: right - left,
            run: (to - from).max(f32::EPSILON),
        }
    }

    fn over(notes: &[BeamedNote], size: BeamSize, middle: f32) -> Beam {
        let space = size.space;
        let (first, last) = played_ends(notes);
        let toward = if first.stem_up { 1.0 } else { -1.0 };
        let mut rise = last.stem_y - first.stem_y;
        if first.asked_stem.is_some() || last.asked_stem.is_some() {
            rise += toward * (last.usual_length() - first.usual_length()) * space;
        }
        let mut beam = Beam {
            toward,
            size,
            start_x: first.stem_x,
            start_y: first.stem_y + toward * first.usual_length() * space,
            lift: 0.0,
            slant: rise.clamp(-MAX_BEAM_SLANT * space, MAX_BEAM_SLANT * space),
            run: (last.stem_x - first.stem_x).max(f32::EPSILON),
        };
        let mut lift = 0.0_f32;
        for note in notes.iter().filter(|note| !note.is_placed) {
            let end = beam.y(note.stem_x);
            let shortest_end = note.stem_y + toward * note.least_length() * space;
            lift = lift
                .max(toward * (shortest_end - end))
                .max(toward * (middle - end));
        }
        beam.lift = lift * toward;
        beam
    }

    /// One with stems from both sides: about as far from its notes as other beams are, if there is
    /// room for all of their stems, and otherwise through its notes
    fn between(notes: &[BeamedNote], size: BeamSize) -> Beam {
        let space = size.space;
        let (first, last) = played_ends(notes);
        let most = MAX_SLANT_BETWEEN_STAVES * space;
        let mut beam = Beam {
            toward: 1.0,
            size,
            start_x: first.stem_x,
            start_y: 0.0,
            lift: 0.0,
            slant: (last.from_y - first.from_y).clamp(-most, most),
            run: (last.stem_x - first.stem_x).max(f32::EPSILON),
        };
        let mut lowest = f32::NEG_INFINITY;
        let mut highest = f32::INFINITY;
        let mut total = 0.0;
        let mut count = 0;
        for note in notes.iter().filter(|note| !note.is_placed) {
            count += 1;
            let toward = if note.stem_up { 1.0 } else { -1.0 };
            let wanted = note.stem_y + toward * note.least_length() * space;
            let lift = wanted - beam.stem_end(note);
            if note.stem_up {
                lowest = lowest.max(lift);
            } else {
                highest = highest.min(lift);
            }
            total += lift;
        }
        if lowest > highest {
            return Beam::through(notes, beam);
        }
        beam.lift = (total / count as f32).clamp(lowest, highest);
        beam
    }

    /// One whose notes are too near to each other for stems from both sides: as steep as it has to
    /// be for most of them to have a usual length, at the cost of those in the middle
    fn through(notes: &[BeamedNote], mut beam: Beam) -> Beam {
        beam.start_y = 0.0;
        beam.slant = 0.0;
        for step in 0..BEAM_STEPS {
            let mut sum = BeamSum::default();
            for note in notes.iter().filter(|note| !note.is_rest) {
                let toward = if note.stem_up { 1.0 } else { -1.0 };
                let inner_beams = note.beams.saturating_sub(1) as f32;
                let half_beams = (BEAM_THICKNESS + inner_beams * BEAM_DISTANCE) / 2.0;
                let wanted =
                    note.stem_y + toward * (STEM_TO_STEEP_BEAM + half_beams) * beam.size.space;
                let missing = toward * (wanted - beam.stem_end(note));
                let is_short = step > 0 && missing > 0.0;
                let weight = if is_short { SHORT_STEM_WEIGHT } else { 1.0 };
                let end_to_line = beam.y(note.stem_x) - beam.stem_end(note);
                sum.add(note.stem_x - beam.start_x, wanted + end_to_line, weight);
            }
            let most = MAX_SLANT_THROUGH_NOTES * beam.size.space;
            beam.slant = (sum.slope() * beam.run).clamp(-most, most);
            beam.start_y = sum.start(beam.slant / beam.run);
        }
        beam
    }

    /// Where the stem of this note ends: at the outer edge of the first beam, but when it comes
    /// from the other side, at that of its last one
    fn stem_end(&self, note: &BeamedNote) -> f32 {
        let end = self.y(note.stem_x);
        if note.stem_up == (self.toward > 0.0) {
            return end;
        }
        let inner_beams = note.beams.saturating_sub(1) as f32;
        end - self.toward * (inner_beams * BEAM_DISTANCE + BEAM_THICKNESS) * self.size.space
    }

    fn y(&self, x: f32) -> f32 {
        self.start_y + self.lift + self.slant * (x - self.start_x) / self.run
    }

    /// Level 0 is the beam at the ends of the stems, and level 1 the next one farther in
    fn draw(&self, canvas: &mut Canvas, from_x: f32, to_x: f32, level: u32) {
        let inward = -self.toward * level as f32 * BEAM_DISTANCE * self.size.space;
        canvas.beam(
            from_x,
            self.y(from_x) + inward,
            to_x,
            self.y(to_x) + inward,
            self.toward * BEAM_THICKNESS * self.size.space,
        );
    }
}

/// The places that a beam should go through, added up to find the line that is nearest to them
#[derive(Default)]
struct BeamSum {
    weight: f32,
    x: f32,
    y: f32,
    xx: f32,
    xy: f32,
}

impl BeamSum {
    /// One of them that counts as much as `weight`
    fn add(&mut self, x: f32, y: f32, weight: f32) {
        self.weight += weight;
        self.x += weight * x;
        self.y += weight * y;
        self.xx += weight * x * x;
        self.xy += weight * x * y;
    }

    fn slope(&self) -> f32 {
        let spread = self.weight * self.xx - self.x * self.x;
        (self.weight * self.xy - self.x * self.y) / spread.max(f32::EPSILON)
    }

    /// Where a line with this slope is at x = 0
    fn start(&self, slope: f32) -> f32 {
        (self.y - slope * self.x) / self.weight.max(f32::EPSILON)
    }
}

/// How many beams it has in a group, which for a tremolo between two notes are those of that
fn beams_of(event: &Event) -> u32 {
    match (event.tremolo_place(), event.tremolo()) {
        (Some(_), Some(each)) => each.beams(),
        _ => event.length().duration.beams(),
    }
}

/// How many beams go on from this event of a group to the `next` one; `place` is that of the first
pub(super) fn beams_between(event: &Event, next: &Event, place: BeamPlace) -> u32 {
    beams_of(event).min(beams_of(next)).min(place.most_after)
}

/// Where a line ends under a group, or starts under it
#[derive(Clone, Copy)]
pub(super) struct BeamCut {
    pub(super) x: f32,
    pub(super) beams: u32,
}

/// Those at the two ends of what one line has of a group, if it does not have all of it
#[derive(Clone, Copy)]
pub(super) struct BeamCutPair {
    pub(super) before: Option<BeamCut>,
    pub(super) after: Option<BeamCut>,
}

impl BeamCutPair {
    pub(super) const NONE: BeamCutPair = BeamCutPair {
        before: None,
        after: None,
    };

    fn count(&self) -> usize {
        usize::from(self.before.is_some()) + usize::from(self.after.is_some())
    }
}

#[derive(Clone, Copy)]
pub(super) struct BeamRole {
    pub(super) stem_up: bool,
    pub(super) first: bool,
    /// The group ends here, so its stems and beams are drawn
    pub(super) last: bool,
    /// How many beams go on to it from the note before, and from it to the next one
    pub(super) beams_before: u32,
    pub(super) beams_after: u32,
    pub(super) place: BeamPlace,
    /// Whether its stem goes up, and that of the next note down
    pub(super) turns_after: bool,
}

impl BeamRole {
    /// How much farther away the next note is because of their stems, in staff spaces
    pub(super) fn room_after(&self) -> f32 {
        if self.turns_after {
            ROOM_WHERE_STEMS_TURN
        } else {
            0.0
        }
    }
}

/// How long the music says that a stem is, in staff spaces from the middle of its head
#[derive(Clone, Copy)]
pub(super) struct AskedStem {
    /// For one beam, for two beams and so on
    lengths: [f32; MOST_BEAMS],
    beams: u32,
}

impl AskedStem {
    pub(super) fn of(event: &Event, beams: u32) -> Option<AskedStem> {
        let mut lengths = [0.0; MOST_BEAMS];
        for (index, length) in lengths.iter_mut().enumerate() {
            *length = event.beam_stem(index as u32 + 1)? as f32 / 100.0;
        }
        Some(AskedStem { lengths, beams })
    }

    /// Up to the outer edge of the first beam, with enough room for all beams
    fn length(self) -> f32 {
        let inner_beams = self.beams.saturating_sub(1) as usize;
        let least = match FREE_STEMS.get(inner_beams) {
            Some(free) => free + BEAM_THICKNESS + inner_beams as f32 * BEAM_DISTANCE,
            None => stem_length(self.beams, 0),
        };
        let asked = self.lengths[inner_beams.min(MOST_BEAMS - 1)];
        least.max(asked - STEM_FROM_HEAD)
    }
}

/// Where the stem of a beamed note or chord begins, waiting for the others of its group;
/// a rest under it has none, but the beam must not touch one in its usual place
#[derive(Clone, Copy)]
pub(super) struct BeamedNote {
    pub(super) stem_x: f32,
    /// The same for a whole group, unless its beams are between its notes
    pub(super) stem_up: bool,
    /// At the head farthest from the beam, where the stem begins
    pub(super) from_y: f32,
    pub(super) is_rest: bool,
    pub(super) is_hidden: bool,
    /// That of the beam that starts at it
    pub(super) beam_ink: Ink,
    /// A rest as high as the music says, which the beam does not stay away from
    pub(super) is_placed: bool,
    /// At the head nearest to the beam, which is the same one unless it is a chord;
    /// for a rest the end of it that is nearest to the beam
    pub(super) stem_y: f32,
    /// How many beams it has: 1 for an eighth
    pub(super) beams: u32,
    /// How many of them touch its stem, the outer ones: all but in a tremolo between two notes
    pub(super) joined_beams: u32,
    /// How far the others are from it, in staff spaces; None when that is as usual
    pub(super) beam_gap: Option<f32>,
    /// Not so for a rest or a whole note
    pub(super) has_stem: bool,
    /// It would have one, and the beam is where that would end
    pub(super) omits_stem: bool,
    /// When it hides the stem, its flag is not drawn either
    pub(super) stem_ink: Ink,
    /// A half note on a staff for strings has two stems, as its number does not say how long it is
    pub(super) is_double: bool,
    pub(super) tremolo_lines: u32,
    /// How many times as long as usual its stem is
    pub(super) stem_scale: f32,
    /// None when its stem is as long as usual
    pub(super) asked_stem: Option<AskedStem>,
    pub(super) place: BeamPlace,
    /// The index of its box in the part, which reaches the end of the stem once the beam is drawn
    pub(super) event_box: usize,
}

impl BeamedNote {
    /// How far the beam would be from it, if it were the first one, in staff spaces
    fn usual_length(&self) -> f32 {
        if self.has_stem && self.asked_stem.is_some() {
            self.least_length()
        } else if self.has_stem || self.is_rest {
            self.stem_scale * STEM_LENGTH
        } else {
            self.least_length()
        }
    }

    /// From `stem_y` to the outer edge of the beam, in staff spaces
    fn least_length(&self) -> f32 {
        if self.is_rest {
            let inner_beams = self.beams.saturating_sub(1) as f32;
            REST_CLEARANCE + BEAM_THICKNESS + inner_beams * BEAM_DISTANCE
        } else if !self.has_stem {
            BEAM_FROM_WHOLE_NOTE + self.beams as f32 * BEAM_DISTANCE
        } else {
            let inner_beams = self.beams.saturating_sub(1) as f32;
            let beams = BEAM_THICKNESS + inner_beams * BEAM_DISTANCE;
            let usual = stem_length(self.beams, self.tremolo_lines);
            let length = match self.asked_stem {
                Some(asked) if self.tremolo_lines == 0 => asked.length(),
                Some(asked) => asked.length().max(usual),
                None => usual,
            };
            (self.stem_scale * length).max(BEAM_FROM_HEAD + beams)
        }
    }
}
